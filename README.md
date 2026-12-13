# Batazo

[![CI](https://github.com/albertone448/batazo/actions/workflows/ci.yml/badge.svg)](https://github.com/albertone448/batazo/actions/workflows/ci.yml)

[Español](#espanol) · [English](#english)

<a id="espanol"></a>

## Español

Batazo es una aplicación web de quinielas de fútbol privadas para grupos de amigos. Reúne en un solo lugar ligas internacionales, la Primera División de Costa Rica y quinielas libres armadas por el propio grupo, enfocada únicamente en puntos (sin dinero ni apuestas).

El nombre viene de la expresión costarricense *batear*: dar algo por hecho sin saberlo.

### Estado actual

Desplegada en [batazo.onrender.com](https://batazo.onrender.com). Están implementadas las cuatro etapas de la fase 1 (lista para la jornada piloto):

- **Cuentas y seguridad:** registro, inicio/cierre de sesión con cookies `HttpOnly` y Data Protection en PostgreSQL, CSRF global (`X-CSRF-TOKEN`), perfil, rol de administrador global, restablecimiento de contraseña por correo SMTP, rate limiting por IP (`429`) y encabezados de seguridad (HSTS, CSP).
- **Equipos, competiciones y partidos:** catálogo global de equipos, competiciones con inscripción de equipos, jornadas numeradas y especiales, CRUD de partidos con concurrencia optimista (`xmin`) y vista de administración por jornada.
- **Quinielas y predicciones:** creación de quinielas con reglas fijas (5-3-1 por defecto) y código CSPRNG de 8 dígitos, unión por código o enlace (`/unirse/:code`), autorización global fail-closed por quiniela (`PoolAccessFilter`), gestión de miembros con bitácora, pronósticos en lote por jornada con cierre validado en el servidor y visibilidad de pronósticos ajenos solo en partidos finalizados.
- **Resultados, puntaje y tabla:** carga y corrección de resultados oficiales con bitácora (`match_audit_logs`), transiciones de estado y reprogramación en una transacción, motor de puntaje determinista (5-3-1 o personalizado) con recálculo idempotente, tabla general y por jornada con desempates (`1, 1, 3`) en una sola consulta proyectada, y checklist de lanzamiento.
- **Calidad y funcionalidades de Fase 2:** suite completa de pruebas de integración PostgreSQL (Testcontainers) cubriendo cuentas, concurrencia, autorización, cierre exacto y puntaje; CI con caché de NuGet y build multi-etapa Docker; despliegue continuo con migraciones SQL idempotentes (`DT-38`); importación atómica de partidos por CSV; escudos de equipos con validación de magic bytes y caché `ETag`; quinielas libres con equipos globales o propios y resultados por su administrador; y cierre/reapertura de quinielas con tabla final congelada.

### Stack tecnológico

- **Backend:** .NET 10 (`10.0.112`), ASP.NET Core Web API (controladores), Entity Framework Core 10, Npgsql, PostgreSQL 18, ASP.NET Core Identity y MailKit.
- **Frontend:** React 19, TypeScript 6, Vite 8, React Router v8, TanStack Query v5 y CSS Modules.
- **Pruebas:** xUnit, `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql` (`postgres:18`) y `FakeTimeProvider`.
- **Infraestructura y CI/CD:** Docker (multi-stage), Docker Compose (PostgreSQL 18 + Mailpit), GitHub Actions, Render y Neon.

### Arquitectura

```text
Navegador (React 19 + Vite SPA)
        │  HTTPS · Cookie HttpOnly + X-CSRF-TOKEN
        ▼
Contenedor Docker (ASP.NET Core .NET 10 + SPA en wwwroot)
  ├─ SecurityHeaders · RateLimiting · ValidateAntiforgeryFilter · PoolAccessFilter
  ├─ Batazo.Domain (Result/DomainError · Competitions · Pools · Predictions)
  └─ Batazo.Infrastructure (EF Core · Identity · DataProtection · MailKit SMTP)
        │                                  │
        ▼                                  ▼
  PostgreSQL 18 (Neon / Docker)     SMTP (Producción / Mailpit local)
```

### Inicio rápido

Requisitos previos: .NET 10 SDK, `dotnet-ef`, Node.js 24 LTS, Docker Engine con Compose y Git. Ver instalación paso a paso en [Entorno de desarrollo](./docs/entorno-de-desarrollo.md).

```bash
# 1. Clonar el repositorio
gh repo clone albertone448/batazo
cd batazo

# 2. Crear .env y levantar PostgreSQL 18 + Mailpit
cp .env.example .env
docker compose up -d

# 3. Configurar la cadena de conexión en user-secrets (usando la contraseña de tu .env)
dotnet user-secrets set "ConnectionStrings:Batazo" \
  "Host=localhost;Port=5432;Database=batazo;Username=batazo;Password=cambia-esta-contrasena" \
  --project src/Batazo.Api

# 4. Arrancar la API (http://localhost:5224, aplica migraciones al iniciar)
dotnet run --project src/Batazo.Api

# 5. En otra terminal, arrancar el frontend (http://localhost:5173)
cd web && npm ci && npm run dev
```

Alternativa con Docker completo (`http://localhost:8080`): `docker compose --profile app up --build -d`.

### Variables de entorno

Ningún secreto real se guarda en el repositorio. Consulta [`.env.example`](./.env.example).

| Variable | Dónde se define | Propósito | Ejemplo ficticio |
| --- | --- | --- | --- |
| `POSTGRES_DB` | `.env` | Nombre de la base local en Compose | `batazo` |
| `POSTGRES_USER` | `.env` | Usuario de la base local en Compose | `batazo` |
| `POSTGRES_PASSWORD` | `.env` | Contraseña local obligatoria en Compose | `cambia-esta-contrasena` |
| `POSTGRES_PORT` | `.env` | Puerto local de PostgreSQL (opcional) | `5432` |
| `ConnectionStrings:Batazo` / `ConnectionStrings__Batazo` | `user-secrets` (local) / Env (prod) | Cadena de conexión PostgreSQL obligatoria para la API | `Host=localhost;Port=5432;Database=batazo;Username=batazo;Password=ejemplo` |
| `Database__ApplyMigrationsOnStartup` | Env (prod, opcional) | Aplica migraciones EF Core al arrancar (`true` por defecto; `false` al activar migraciones en CI) | `false` |
| `ASPNETCORE_ENVIRONMENT` | Variable de entorno | Entorno de ASP.NET Core | `Production` |
| `PORT` | Render / contenedor | Puerto HTTP del contenedor (por defecto `8080`) | `8080` |
| `App__PublicBaseUrl` | Env (prod) / `appsettings.Development.json` | URL base pública para construir enlaces en correos | `https://batazo.onrender.com` |
| `SeedAdmin__Email` | `user-secrets` / Env (opcional) | Correo del administrador global inicial | `admin@ejemplo.com` |
| `SeedAdmin__Username` | `user-secrets` / Env (opcional) | Nombre de usuario del administrador global inicial | `admin` |
| `SeedAdmin__Password` | `user-secrets` / Env (opcional) | Contraseña del administrador global inicial | `Cambia-Esta-Contrasena!` |
| `Email__Host` | Env (prod) / `appsettings.Development.json` | Servidor SMTP (en local: `localhost` / Mailpit) | `smtp.ejemplo.com` |
| `Email__Port` | Env (prod) / `appsettings.Development.json` | Puerto SMTP (en local: `1025`) | `587` |
| `Email__UseStartTls` | Env (prod) / `appsettings.Development.json` | Habilita STARTTLS en SMTP | `true` |
| `Email__Username` | Env (prod) | Usuario SMTP | `no-reply@ejemplo.com` |
| `Email__Password` | Env (prod) | Contraseña o clave de aplicación SMTP | `clave-smtp-ejemplo` |
| `Email__FromAddress` | Env (prod) / `appsettings.Development.json` | Dirección remitente de correos | `no-reply@ejemplo.com` |
| `Email__FromName` | Env (prod) / `appsettings.Development.json` | Nombre visible del remitente | `Batazo` |

### CI/CD y despliegue

Cada Pull Request y cada push a `main` ejecuta en GitHub Actions ([`.github/workflows/ci.yml`](./.github/workflows/ci.yml)):

```bash
dotnet build && dotnet test && dotnet format --verify-no-changes
cd web && npm run lint && npm run format:check && npm run build
python3 scripts/validate-docs.py
```

Cuando la CI en `main` pasa en verde, Render construye el [`Dockerfile`](./Dockerfile) multi-etapa y despliega automáticamente sobre Neon PostgreSQL 18.

### Documentación

- [Arquitectura del sistema](./docs/architecture.md)
- [Desarrollo local](./docs/local-development.md)
- [Entorno de desarrollo (prerequisitos en Ubuntu 24.04)](./docs/entorno-de-desarrollo.md)
- [CI/CD y despliegue](./docs/ci-cd-and-deployment.md)
- [Registro de decisiones técnicas (DT-01 a DT-39)](./docs/decisiones-tecnicas.md)
- [Runbook y solución de problemas](./docs/runbook-and-troubleshooting.md)
- [Checklist de lanzamiento y operación inicial](./docs/launch-checklist.md)

### Autor

Alberto Núñez Trejos

[Volver arriba](#batazo)

---

<a id="english"></a>

## English

Batazo is a web app for private football prediction pools among groups of friends. It brings international leagues, Costa Rica's Primera División and custom group pools together in one place, focused strictly on points (no money or betting).

The name comes from the Costa Rican expression *batear*: stating something as fact without actually knowing it.

### Current status

Deployed at [batazo.onrender.com](https://batazo.onrender.com). All four stages of Phase 1 are live (ready for the pilot matchday):

- **Accounts & security:** registration, sign-in/out with `HttpOnly` cookies and PostgreSQL-backed Data Protection keys, global CSRF (`X-CSRF-TOKEN`), profile management, global admin role, SMTP password reset links, per-IP rate limiting (`429`) and HTTP security headers (HSTS, CSP).
- **Teams, competitions & matches:** global team catalog, competitions with team enrollment, numbered and special matchdays, match CRUD with PostgreSQL `xmin` optimistic concurrency and matchday admin view.
- **Pools & predictions:** private pools with fixed scoring rules (5-3-1 default) and CSPRNG 8-digit invite codes, joining by code or link (`/unirse/:code`), fail-closed global per-pool authorization (`PoolAccessFilter`), member management with audit logs, batch matchday predictions with server-enforced kickoff locks and others' predictions visible only on finished matches.
- **Results, scoring & standings:** official result entry and corrections with audit log (`match_audit_logs`), transactional status transitions and rescheduling, pure deterministic scoring engine (5-3-1 or custom) with idempotent recalculation, overall and per-matchday standings with `1, 1, 3` tie-breaking in a single projected query, and launch readiness checklist.
- **Phase 2 quality & features:** full PostgreSQL integration test suite (Testcontainers) covering accounts, concurrency, authorization, exact kickoff locks and scoring; CI with NuGet cache and multi-stage Docker build; continuous deployment with idempotent SQL migrations (`TD-38`); atomic CSV match import; team crests with magic-byte validation and `ETag` caching; free custom pools mixing global and private teams with pool-admin results; and pool finalization/reopening with frozen standings snapshots.

### Tech stack

- **Backend:** .NET 10 (`10.0.112`), ASP.NET Core Web API (controllers), Entity Framework Core 10, Npgsql, PostgreSQL 18, ASP.NET Core Identity and MailKit.
- **Frontend:** React 19, TypeScript 6, Vite 8, React Router v8, TanStack Query v5 and CSS Modules.
- **Testing:** xUnit, `WebApplicationFactory<Program>`, `Testcontainers.PostgreSql` (`postgres:18`) and `FakeTimeProvider`.
- **Infrastructure & CI/CD:** Multi-stage Docker, Docker Compose (PostgreSQL 18 + Mailpit), GitHub Actions, Render and Neon.

### Quick start

Prerequisites: .NET 10 SDK, `dotnet-ef`, Node.js 24 LTS, Docker Engine with Compose and Git.

```bash
gh repo clone albertone448/batazo && cd batazo
cp .env.example .env
docker compose up -d
dotnet user-secrets set "ConnectionStrings:Batazo" \
  "Host=localhost;Port=5432;Database=batazo;Username=batazo;Password=cambia-esta-contrasena" \
  --project src/Batazo.Api
dotnet run --project src/Batazo.Api
# In a second terminal:
cd web && npm ci && npm run dev
```

Full Docker alternative (`http://localhost:8080`): `docker compose --profile app up --build -d`.

### Documentation

- [System architecture](./docs/architecture.md) (Spanish)
- [Local development](./docs/local-development.md) (Spanish)
- [Development environment setup](./docs/entorno-de-desarrollo.md) (Spanish)
- [CI/CD and deployment](./docs/ci-cd-and-deployment.md) (Spanish)
- [Technical Decision Records (TD-01 to TD-39)](./docs/decisiones-tecnicas.md#english)
- [Runbook and troubleshooting](./docs/runbook-and-troubleshooting.md) (Spanish)
- [Launch checklist and initial operations](./docs/launch-checklist.md) (Spanish)

### Author

Alberto Núñez Trejos

[Back to top](#batazo)
