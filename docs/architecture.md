---
title: Arquitectura del sistema
slug: architecture
description: Diseño técnico de Batazo, capas de la solución .NET 10, SPA en React, modelo de datos en PostgreSQL 18, pipeline de seguridad e integraciones externas.
---

# Arquitectura del sistema

Batazo es un monolito modular compuesto por una API REST en **.NET 10** (`ASP.NET Core Web API` con controladores) y una aplicación de página única (**SPA**) en **React 19 + TypeScript + Vite**. En producción, un único contenedor Docker sirve tanto los activos estáticos del frontend (en `wwwroot`) como los endpoints `/api/*` y `/health`.

## Diagrama de arquitectura

```text
+-----------------------------------------------------------------------+
|                        Navegador del usuario                          |
|  React 19 + TypeScript + React Router v8 + TanStack Query + CSS Mod.  |
+-----------------------------------+-----------------------------------+
                                    | HTTPS (cookie HttpOnly + X-CSRF-TOKEN)
                                    v
+-----------------------------------------------------------------------+
|                    Contenedor Docker (Render / local)                 |
|  +-----------------------------------------------------------------+  |
|  |                     ASP.NET Core (.NET 10)                      |  |
|  |  ForwardedHeaders -> HSTS/HTTPS -> SecurityHeaders -> Static    |  |
|  |  -> Auth Cookie -> Authorization -> RateLimiter -> Controllers  |  |
|  |  -> Global Filters: ValidateAntiforgeryFilter, PoolAccessFilter |  |
|  +--------------------------------+--------------------------------+  |
|                                   |                                   |
|  +--------------------------------v--------------------------------+  |
|  |                         Batazo.Domain                           |  |
|  |  Result/DomainError · Competitions · Pools · Predictions · Users|  |
|  +--------------------------------+--------------------------------+  |
|                                   |                                   |
|  +--------------------------------v--------------------------------+  |
|  |                      Batazo.Infrastructure                      |  |
|  |  EF Core + Npgsql · Identity · DataProtection · MailKit (SMTP)  |  |
|  +----------------+-------------------------------+----------------+  |
+-------------------|-------------------------------|-------------------+
                    | TLS (SSL Mode=VerifyFull)     | SMTP + STARTTLS
                    v                               v
         +---------------------+         +---------------------+
         |   PostgreSQL 18     |         |   Servidor SMTP     |
         | (Neon / Docker db)  |         | (Producción /       |
         |                     |         |  Mailpit local)     |
         +---------------------+         +---------------------+
```

## Estructura de proyectos y capas

La solución [`Batazo.slnx`](../Batazo.slnx) mantiene tres proyectos de producción y dos de pruebas, sin capa `Application` artificial ([DT-05](./decisiones-tecnicas.md#dt-05)):

| Proyecto | Responsabilidad | Dependencias clave |
| --- | --- | --- |
| `src/Batazo.Domain` | Entidades, invariantes de negocio, patrón `Result`/`DomainError` y reglas puras (`MatchdaySelector`, `PredictionRules`, `ScoringRules`). Sin dependencias de ASP.NET Core ni EF Core. | Ningún paquete externo de infraestructura |
| `src/Batazo.Infrastructure` | `BatazoDbContext`, configuraciones EF Core (`IEntityTypeConfiguration<T>`), migraciones, `ApplicationUser` / semilla de administrador global (`AdminSeedOptions`), `PostgresErrorHelper` y envío de correos (`SmtpEmailSender`). | `Npgsql.EntityFrameworkCore.PostgreSQL`, `EFCore.NamingConventions`, `Microsoft.AspNetCore.Identity.EntityFrameworkCore`, `Microsoft.AspNetCore.DataProtection.EntityFrameworkCore`, `MailKit` |
| `src/Batazo.Api` | Controladores delgados, contratos DTO (`record` con `init` y `DataAnnotations`), filtros globales de seguridad, limitación de solicitudes, traducción única de `DomainError` a `ProblemDetails` y servicio de la SPA compilada. | Referencia `Domain` e `Infrastructure` |
| `tests/Batazo.Domain.Tests` | Pruebas unitarias puras sin base de datos ni red (reglas de equipos, competiciones, jornadas, partidos, quinielas y cierre de predicciones en el límite exacto). | `xUnit` |
| `tests/Batazo.Api.Tests` | Pruebas de integración contra la API completa y PostgreSQL 18 real en contenedor, con reloj controlado (`FakeTimeProvider`) y correo falso (`FakeEmailSender`). | `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql`, `Microsoft.Extensions.TimeProvider.Testing` |
| `web/` | SPA en React 19, TypeScript estricto, React Router v8, TanStack Query v5 y CSS Modules sobre tokens semánticos (`src/styles/tokens.css`). | `vite`, `eslint`, `prettier` |

## Modelo de datos en PostgreSQL 18

Todas las tablas y columnas usan `snake_case` (incluidas las tablas de ASP.NET Core Identity) e instantes en `timestamptz` UTC ([DT-06](./decisiones-tecnicas.md#dt-06), [DT-34](./decisiones-tecnicas.md#dt-34), [DT-35](./decisiones-tecnicas.md#dt-35)):

- **Identidad y seguridad:** `asp_net_users`, `asp_net_roles`, `asp_net_user_roles` y `data_protection_keys` (anillo de claves compartido para que cookies y tokens antiforgery sobrevivan a reinicios de contenedor, [DT-25](./decisiones-tecnicas.md#dt-25)).
- **Competiciones y calendario:**
  - `teams`: catálogo global (y equipos privados con `owner_competition_id` para quinielas libres) con `code` (2 a 5 alfanuméricos en mayúsculas), `color` (`#RRGGBB`), `crest_etag`, `is_archived` e índice único parcial `(external_provider, external_id)`.
  - `team_crests`: escudos binarios (`bytea` <= 200 KB, PNG/JPG/WebP validados por magic bytes) separados de `teams` para evitar lecturas binarias en listados, servidos con `ETag` y `304 Not Modified` ([DT-39](./decisiones-tecnicas.md#dt-39)).
  - `competitions`: competiciones manuales, automáticas o privadas (`is_custom = true` para quinielas libres) con `is_archived` e índice único parcial externo.
  - `competition_teams`: tabla puente con PK `(competition_id, team_id)` e índice único `(competition_id, team_code)` para impedir códigos repetidos dentro de la misma competición.
  - `matchdays`: secuencia única ordenada `(competition_id, "order")` que soporta jornadas numeradas y jornadas especiales con nombre libre.
  - `matches`: partidos con `kickoff_at` UTC, `status`, bandera irreversible `has_started`, `home_score`/`away_score`, `is_manual_override`, restricciones `CHECK` (`home_team_id <> away_team_id` y marcadores no negativos) y concurrencia optimista mediante la columna de sistema `xmin` (`Match.Version`).
  - `match_audit_logs`: bitácora inmutable de cambios de marcador, estado y horario de partidos (`previous_*` / `new_*`, origen `Manual` o `Sync`, responsable y fecha UTC), escrita en la misma transacción que cada cambio.
- **Quinielas y predicciones:**
  - `pools`: quiniela asociada a una competición y a un único `admin_user_id`, con `invite_code` único de 8 dígitos (CSPRNG), `finalized_at` para modo solo lectura y reglas de puntaje (`exact_points`, `difference_points`, `outcome_points`) protegidas por `CHECK (outcome_points >= 0 AND difference_points >= outcome_points AND exact_points >= difference_points)`.
  - `pool_final_standings`: copia congelada de la tabla final `(pool_id, user_id)` creada al finalizar la quiniela y eliminada si se reabre ([DT-39](./decisiones-tecnicas.md#dt-39)).
  - `pool_members`: PK compuesta `(pool_id, user_id)` y `joined_at`.
  - `pool_membership_audits`: registro de salidas (`Left`) y expulsiones (`Removed`) con actor y fecha UTC.
  - `predictions`: índice único `(user_id, pool_id, match_id)`, `CHECK` de goles entre `0` y `20`, `points`/`hit_type` preparados para el recálculo de puntaje, `created_at` y `updated_at`.

## Flujo de peticiones y fronteras de seguridad

1. **Encabezados y transporte:** `UseForwardedHeaders()` resuelve `X-Forwarded-For` y `X-Forwarded-Proto` detrás del proxy de Render; fuera de desarrollo se aplica HSTS (365 días) y redirección HTTPS (excluyendo `/health`), seguido de `UseSecurityHeaders()` (CSP estricta, `X-Frame-Options: DENY`, `X-Content-Type-Options: nosniff`, `Referrer-Policy`) ([DT-32](./decisiones-tecnicas.md#dt-32)).
2. **Sesión sin redirecciones HTML:** cookie `HttpOnly`, `SameSite=Lax`, `Secure` fuera de desarrollo, vigencia de 14 días deslizante. La API responde `401`/`403` y nunca redirige a `/Account/Login` ([DT-25](./decisiones-tecnicas.md#dt-25)). `SecurityStampValidatorOptions.ValidationInterval` está en `TimeSpan.Zero` para invalidar otras sesiones al cambiar o restablecer contraseña.
3. **Antiforgery global (`ValidateAntiforgeryFilter`):** toda mutación (`POST`/`PUT`/`PATCH`/`DELETE`) exige encabezado `X-CSRF-TOKEN` obtenido desde `GET /api/auth/csrf`; si falta o es inválido responde `400` con `code: "auth.invalid-csrf"` ([DT-27](./decisiones-tecnicas.md#dt-27)).
4. **Limitación por IP (`RateLimitPolicies`):** políticas de ventana fija en login (`auth-login`), registro (`auth-register`), restablecimiento (`auth-password-reset`) y unión a quinielas (`pool-join`), respondiendo `429` con `application/problem+json` y `Retry-After` ([DT-31](./decisiones-tecnicas.md#dt-31)).
5. **Autorización global por quiniela (`PoolAccessFilter`):** cualquier ruta con `{poolId}` comprueba membresía del usuario actual en una sola consulta antes de llegar al controlador. Los no miembros (incluso administradores globales) reciben `404 pool.not-found` para evitar enumeración (BOLA/IDOR); las acciones con `[RequirePoolAdmin]` devuelven `403 pool.not-admin` a miembros regulares ([DT-36](./decisiones-tecnicas.md#dt-36)).
6. **Errores uniformes (`ProblemDetails`):** las reglas de dominio devuelven `Result`/`DomainError` y `DomainErrorExtensions.ToProblemResult` los traduce una sola vez a `application/problem+json` con `code` (`module.reason`) y `traceId` ([DT-16](./decisiones-tecnicas.md#dt-16), [DT-33](./decisiones-tecnicas.md#dt-33)).

## Integraciones externas activas

- **PostgreSQL 18 (Neon en producción / Docker Compose en local):** persistencia principal, migraciones aplicadas al arrancar y anillo de claves de Data Protection.
- **SMTP vía MailKit (Mailpit en local):** envío de enlaces de restablecimiento de contraseña de un solo uso con vigencia de 30 minutos ([DT-29](./decisiones-tecnicas.md#dt-29), [DT-30](./decisiones-tecnicas.md#dt-30)).

## Referencias relacionadas

- [Registro de decisiones técnicas](./decisiones-tecnicas.md)
- [Desarrollo local](./local-development.md)
- [CI/CD y despliegue](./ci-cd-and-deployment.md)
- [Runbook y solución de problemas](./runbook-and-troubleshooting.md)
