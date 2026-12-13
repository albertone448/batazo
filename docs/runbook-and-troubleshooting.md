---
title: Runbook y solución de problemas
slug: runbook-and-troubleshooting
description: Guía operativa para diagnosticar y resolver fallos de arranque, variables de entorno, PostgreSQL, Testcontainers, SMTP, códigos HTTP de negocio y despliegue en Render.
---

# Runbook y solución de problemas

Guía operativa para diagnosticar los fallos más frecuentes en desarrollo local, CI y producción (`https://batazo.onrender.com`).

## 1. Comprobación rápida de salud

```bash
# Local
curl -sS -i http://localhost:5224/health

# Producción
curl -sS -i https://batazo.onrender.com/health
```

- **`200 Healthy`:** la API está arriba y la consulta de verificación a PostgreSQL respondió correctamente.
- **`503 Unhealthy`:** la API arrancó pero no puede conectarse a PostgreSQL (revisa cadena de conexión, estado de Docker o suspensión/límites de Neon).

## 2. Fallos de arranque y configuración

### La API falla al iniciar por `ConnectionStrings:Batazo` faltante

- **Síntoma:** excepción al arrancar `Batazo.Api` indicando que falta la cadena de conexión `Batazo` (validada al inicio).
- **Diagnóstico y solución:**
  - En local: verifica `dotnet user-secrets list --project src/Batazo.Api` y configura `ConnectionStrings:Batazo` según [Desarrollo local](./local-development.md).
  - En Render / Docker: confirma que existe `ConnectionStrings__Batazo` (con doble guion bajo).

### `docker compose up -d` falla con `Falta POSTGRES_PASSWORD en .env`

- **Causa:** no existe `.env` en la raíz o `POSTGRES_PASSWORD` está vacío.
- **Solución:** copia [`.env.example`](../.env.example) a `.env` y define una contraseña local.

### `dotnet test` falla al levantar Testcontainers

- **Síntoma:** `Docker is either not running or misconfigured` en `tests/Batazo.Api.Tests`.
- **Solución:** verifica `docker info`. Si el servicio está detenido en Linux, ejecuta `sudo systemctl start docker` y confirma que tu usuario pertenece al grupo `docker`.

## 3. Fallos de compilación, formato y analizadores

### Error de compilación por `DateTime.UtcNow` o `DateTimeOffset.Now`

- **Causa:** `BannedApiAnalyzers` ([`BannedSymbols.txt`](../BannedSymbols.txt)) y `TreatWarningsAsErrors` ([`Directory.Build.props`](../Directory.Build.props)) prohíben leer el reloj estático directamente ([DT-19](./decisiones-tecnicas.md#dt-19)).
- **Solución:** inyecta `TimeProvider` y usa `timeProvider.GetUtcNow()` (o recibe `DateTimeOffset now` como parámetro en el dominio).

### `dotnet format --verify-no-changes` falla en CI

- **Causa:** orden de `using`, espacios o estilo fuera de [`.editorconfig`](../.editorconfig).
- **Solución:** ejecuta `dotnet format` en la raíz, revisa el diff y vuelve a hacer `git add`.

### `python3 scripts/validate-docs.py` falla en CI

- **Causa:** falta frontmatter YAML (`title`, `slug`, `description`), hay más de un encabezado `# ` o existe un enlace relativo roto en `README.md` o `docs/`.
- **Solución:** ejecuta `python3 scripts/validate-docs.py` en local; el script imprime archivo, línea o enlace exacto a corregir.

## 4. Diagnóstico por código HTTP y `code` en `ProblemDetails`

Toda respuesta de error de la API usa `application/problem+json` con `code` y `traceId` ([DT-16](./decisiones-tecnicas.md#dt-16)). Usa `traceId` para correlacionar la entrada exacta en los logs JSON de producción.

| HTTP | `code` típico | Causa real | Acción |
| --- | --- | --- | --- |
| `400` | `auth.invalid-csrf` | Falta `X-CSRF-TOKEN` o el token pertenece a una sesión anterior (antes de login/logout). | Obtener nuevo token desde `GET /api/auth/csrf` con las cookies actuales y reenviar en `X-CSRF-TOKEN`. |
| `401` | — | Cookie ausente, expirada o invalidada por cambio/restablecimiento de contraseña (`SecurityStampValidator`). | Iniciar sesión nuevamente. Si ocurre tras un despliegue en producción, revisar persistencia de `data_protection_keys` en Neon. |
| `403` | `pool.not-admin` | El usuario es miembro de la quiniela pero no es su administrador. | Acción reservada a `Pool.AdminUserId` (regenerar código, expulsar miembros). |
| `404` | `pool.not-found` | La quiniela no existe o el usuario (aunque sea `Roles.Admin`) no es miembro. | Comportamiento intencional de `PoolAccessFilter` contra enumeración ([DT-36](./decisiones-tecnicas.md#dt-36)). Verificar membresía en `pool_members`. |
| `409` | `match.concurrency-conflict` | Otro cambio modificó el partido antes (`xmin` desactualizado). | Recargar el partido para obtener el `version` actual y reintentar. |
| `409` | `match.already-started` / `prediction.closed` | El partido ya inició o `now >= KickoffAt`. | Bloqueo definitivo en el servidor; comprobar hora UTC del partido. |
| `409` | `prediction.not-visible-yet` | Se solicitaron pronósticos ajenos antes de que el partido esté en estado `Finished`. | Esperar a que el partido pase a `Finished`. |
| `429` | `rate-limit.exceeded` | Se superó el límite por IP en login, registro, restablecimiento o `/api/pools/join`. | Respetar el encabezado `Retry-After` y reintentar cuando venza la ventana. |

## 5. Correo electrónico (SMTP y Mailpit)

- **En local:** abre `http://localhost:8025` para ver los correos capturados por Mailpit. Si no llegan, confirma que el contenedor `mailpit` esté corriendo (`docker compose ps`) y que `Email:Host=localhost`, `Email:Port=1025`.
- **En producción:** revisa los logs de Render filtrando por fallos de `SmtpEmailSender`. Verifica `Email__Host`, `Email__Port`, `Email__UseStartTls`, `Email__Username`, `Email__Password`, `Email__FromAddress` y `App__PublicBaseUrl` en el panel de Render. Los errores SMTP nunca se devuelven al cliente para no filtrar credenciales ni enumerar cuentas.

## 6. Sesiones que caducan o despliegue fallido en Render

- **Despliegue lento o arranque frío:** Render en plan gratuito puede tardar varios segundos en levantar el contenedor y aplicar migraciones; reintenta `GET /health` tras 20–30 segundos.
- **Migración fallida al arrancar:** inspecciona los logs de arranque de Render. Nunca apliques cambios destructivos sin respaldo en Neon (consulta la política de migraciones en [CI/CD y despliegue](./ci-cd-and-deployment.md)).

## Referencias relacionadas

- [Arquitectura del sistema](./architecture.md)
- [Desarrollo local](./local-development.md)
- [CI/CD y despliegue](./ci-cd-and-deployment.md)
- [Registro de decisiones técnicas](./decisiones-tecnicas.md)
- [Checklist de lanzamiento y operación inicial](./launch-checklist.md)
