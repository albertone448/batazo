---
title: CI/CD y despliegue
slug: ci-cd-and-deployment
description: Estrategia de ramas y Pull Requests, pipeline de GitHub Actions (Backend, Frontend y Docs), construcción de la imagen Docker y despliegue continuo en Render con Neon.
---

# CI/CD y despliegue

Batazo aplica integración continua en **GitHub Actions** y despliegue continuo en **Render** conectado a **PostgreSQL 18 en Neon**.

## Estrategia de ramas y Pull Requests

- La rama `main` está protegida mediante el ruleset `proteger-main` ([DT-04](./decisiones-tecnicas.md#dt-04)): no se hacen commits ni `push --force` directos a `main`.
- Cada cambio se desarrolla en una rama propia (por ejemplo `KAN-XX-descripcion-corta` o `docs/descripcion`), se integra mediante Pull Request siguiendo [`.github/pull_request_template.md`](../.github/pull_request_template.md) y se une con **merge normal** (`--merge`, nunca squash ni rebase) una vez que todas las comprobaciones están en verde.
- Los mensajes de commit siguen **Conventional Commits** en inglés (`feat:`, `fix:`, `docs:`, `build:`, `ci:`, `chore:`, `test:`, `refactor:`).

## Pipeline de CI (`.github/workflows/ci.yml`)

El workflow [`.github/workflows/ci.yml`](../.github/workflows/ci.yml) corre automáticamente en cada `pull_request` y en cada `push` a `main`, con permisos mínimos (`contents: read`) y cuatro jobs en paralelo sobre `ubuntu-latest`:

| Job | Qué valida | Comandos ejecutados |
| --- | --- | --- |
| **Backend** | SDK fijado en [`global.json`](../global.json), caché de paquetes NuGet, compilación con advertencias como errores (`Directory.Build.props`) y `BannedApiAnalyzers`, pruebas unitarias + pruebas de integración con Testcontainers PostgreSQL 18 y formato C#. | `dotnet restore`, `dotnet build --no-restore -c Release`, `dotnet test --no-build -c Release`, `dotnet format --verify-no-changes --no-restore` |
| **Frontend** | Node.js 24 LTS, caché de npm, instalación determinista, reglas ESLint, formato Prettier, chequeo estricto de TypeScript (`tsc -b`) y bundle de producción con Vite. | `npm ci`, `npm run lint`, `npm run format:check`, `npm run build` |
| **Docs** | Estándar Documentation-as-Code: frontmatter YAML (`title`, `slug`, `description`), único encabezado `# ` y existencia en disco de todos los enlaces relativos en `README.md` y `docs/`. | `python3 scripts/validate-docs.py` |
| **Docker** | Construcción completa de la imagen multi-etapa del [`Dockerfile`](../Dockerfile) con caché de capas en GitHub Actions (`push: false`). | `docker/build-push-action@v6` |

## Construcción de la imagen Docker

[`Dockerfile`](../Dockerfile) usa una construcción multi-etapa para producir una imagen final ligera sin SDK ni Node.js ([DT-12](./decisiones-tecnicas.md#dt-12)):

1. **Etapa `frontend` (`node:24-slim`):** instala dependencias con `npm ci` y genera `web/dist` con `npm run build`.
2. **Etapa `backend` (`mcr.microsoft.com/dotnet/sdk:10.0`):** restaura y publica `src/Batazo.Api` en `Release` con `-p:BuildFrontend=false` (ya compilado en la etapa 1).
3. **Etapa `final` (`mcr.microsoft.com/dotnet/aspnet:10.0`):** copia `/app/publish` y `web/dist` a `./wwwroot`, corre como usuario sin privilegios (`USER $APP_UID`) y arranca `dotnet Batazo.Api.dll` escuchando en `ASPNETCORE_HTTP_PORTS=${PORT:-8080}`.

## Despliegue a producción (Render + Neon)

- **Plataforma de aplicación:** Render construye y despliega el [`Dockerfile`](../Dockerfile) automáticamente cuando un cambio llega a `main` y la CI pasa en verde ([DT-15](./decisiones-tecnicas.md#dt-15)).
- **Base de datos:** PostgreSQL 18 administrado en Neon ([DT-14](./decisiones-tecnicas.md#dt-14)), conectado por TLS (`SSL Mode=VerifyFull`).
- **Migraciones:** actualmente las migraciones pendientes se aplican al arrancar la API (`Program.cs`).
- **Verificación post-despliegue:**
  - `GET https://batazo.onrender.com/health` debe responder `HTTP/2 200` con cuerpo `Healthy` (confirma arranque del proceso y conectividad con Neon).
  - `curl -I https://batazo.onrender.com` debe incluir `strict-transport-security`, `content-security-policy`, `x-frame-options: DENY`, `x-content-type-options: nosniff` y `referrer-policy`.

## Referencias relacionadas

- [Arquitectura del sistema](./architecture.md)
- [Desarrollo local](./local-development.md)
- [Runbook y solución de problemas](./runbook-and-troubleshooting.md)
- [Registro de decisiones técnicas](./decisiones-tecnicas.md)
