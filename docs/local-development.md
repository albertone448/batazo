---
title: Desarrollo local
slug: local-development
description: Guía reproducible para levantar Batazo en local con Docker Compose, PostgreSQL 18, Mailpit, user-secrets, migraciones EF Core y comandos de verificación.
---

# Desarrollo local

Esta guía cubre el levantamiento diario de Batazo en local, la configuración de variables, las migraciones de base de datos y la ejecución de todas las comprobaciones de calidad. Si aún no instalaste las herramientas base (.NET 10, `dotnet-ef`, Node.js 24, Docker Engine y `gh`), sigue primero [Entorno de desarrollo](./entorno-de-desarrollo.md).

## 1. Preparar variables locales y contenedores

Crea tu archivo `.env` a partir de la plantilla [`.env.example`](../.env.example) y cambia `POSTGRES_PASSWORD`:

```bash
cp .env.example .env
docker compose up -d
```

[`compose.yaml`](../compose.yaml) levanta dos servicios en `127.0.0.1`:

- **`db` (`postgres:18`):** PostgreSQL local en el puerto `5432` (o el definido en `POSTGRES_PORT`).
- **`mailpit` (`axllent/mailpit`):** servidor SMTP local en `localhost:1025` e interfaz web en `http://localhost:8025` para inspeccionar correos de restablecimiento sin salir a internet.

## 2. Configurar `user-secrets` del backend

Configura la cadena de conexión con los mismos valores que pusiste en `.env`:

```bash
dotnet user-secrets set "ConnectionStrings:Batazo" \
  "Host=localhost;Port=5432;Database=batazo;Username=batazo;Password=cambia-esta-contrasena" \
  --project src/Batazo.Api
```

Opcionalmente, para sembrar un usuario administrador global al arrancar en local:

```bash
dotnet user-secrets set "SeedAdmin:Email" "admin@batazo.local" --project src/Batazo.Api
dotnet user-secrets set "SeedAdmin:Username" "admin_local" --project src/Batazo.Api
dotnet user-secrets set "SeedAdmin:Password" "Cambia-Esta-Contrasena!" --project src/Batazo.Api
```

En `Development`, `src/Batazo.Api/appsettings.Development.json` ya apunta `App:PublicBaseUrl` a `http://localhost:5173` y `Email:Host` / `Email:Port` a Mailpit (`localhost:1025`, `UseStartTls: false`).

## 3. Arrancar la API y el frontend

En la primera terminal, arranca la API:

```bash
dotnet run --project src/Batazo.Api
```

Al iniciar, aplica automáticamente las migraciones pendientes de EF Core y siembra el administrador global si `SeedAdmin` está configurado. Queda escuchando en `http://localhost:5224`; verifica `http://localhost:5224/health` (debe responder `Healthy`).

En una segunda terminal, instala dependencias y arranca Vite:

```bash
cd web
npm ci
npm run dev
```

Abre `http://localhost:5173`. Vite reenvía las llamadas a `/api` hacia `http://localhost:5224`.

## 4. Alternativa: ejecutar la imagen Docker completa

Para probar la misma imagen de producción junto a PostgreSQL y Mailpit:

```bash
docker compose --profile app up --build -d
```

La aplicación queda disponible en `http://localhost:8080`. Para detener solo la app sin apagar la base ni Mailpit:

```bash
docker compose stop app
```

## 5. Migraciones de Entity Framework Core

Crear una nueva migración después de cambiar entidades o configuraciones en `src/Batazo.Infrastructure/Persistence/`:

```bash
dotnet ef migrations add NombreDeLaMigracion \
  --project src/Batazo.Infrastructure \
  --startup-project src/Batazo.Api \
  --output-dir Persistence/Migrations
```

Revisar el SQL generado antes de abrir un Pull Request:

```bash
dotnet ef migrations script <MigracionAnterior> \
  --project src/Batazo.Infrastructure \
  --startup-project src/Batazo.Api
```

## 6. Comandos de pruebas, linters y compilación

Las pruebas de integración (`tests/Batazo.Api.Tests`) levantan un contenedor PostgreSQL 18 temporal mediante Testcontainers, por lo que requieren el demonio de Docker activo.

```bash
# Backend: compilación, pruebas unitarias + integración y formato
dotnet build && dotnet test && dotnet format --verify-no-changes

# Frontend: formato, lint, chequeo de formato y build de producción (tsc + vite)
cd web && npm run lint && npm run format:check && npm run build

# Documentación: frontmatter YAML, encabezados y enlaces relativos
python3 scripts/validate-docs.py
```

Comandos útiles durante el desarrollo:

- `dotnet format`: corrige automáticamente el formato C# según [`.editorconfig`](../.editorconfig).
- `cd web && npm run format`: aplica Prettier a `web/`.
- `cd web && npm run tokens`: regenera `web/src/styles/tokens.css` a partir de `web/src/styles/tokens.json`.
- `dotnet publish src/Batazo.Api/Batazo.Api.csproj -c Release`: compila backend y frontend en `wwwroot` (agrega `-p:BuildFrontend=false` para publicar solo backend).

## Referencias relacionadas

- [Entorno de desarrollo](./entorno-de-desarrollo.md)
- [Arquitectura del sistema](./architecture.md)
- [CI/CD y despliegue](./ci-cd-and-deployment.md)
- [Runbook y solución de problemas](./runbook-and-troubleshooting.md)
