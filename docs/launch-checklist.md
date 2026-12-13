---
title: Checklist de lanzamiento y operación inicial
slug: launch-checklist
description: Revisión de seguridad previa al lanzamiento, restauración de PostgreSQL en Neon, carga de la jornada real y mensaje para el grupo.
---

# Checklist de lanzamiento y operación inicial

Esta guía reúne los controles previos a abrir [batazo.onrender.com](https://batazo.onrender.com) al primer grupo de amigos (Fase 1).

## 1. Revisión de seguridad (OWASP y controles verificados)

| Área | Control implementado en Batazo | Verificación previa al lanzamiento |
| --- | --- | --- |
| Autorización por recurso (BOLA/IDOR) | `PoolAccessFilter` (filtro MVC global, fail-closed) valida membresía y rol de administrador de quiniela en toda ruta con `{poolId}` y responde `404` a no miembros. Las rutas `/api/admin/**` exigen el rol global `Admin` (`403` para usuarios normales). | Confirmar que las pruebas de integración de `Pools`, `PoolPredictions`, `PoolStandings` y `Admin` están en verde en CI. |
| Antiforgery (CSRF) | `ValidateAntiforgeryFilter` global exige `X-CSRF-TOKEN` en todo `POST`, `PUT`, `PATCH` y `DELETE` (incluido registro y login), con token provisto por `GET /api/auth/csrf`. | Comprobar en el navegador que ninguna petición de escritura pasa sin token CSRF. |
| Cookies y sesión | Cookie de ASP.NET Core Identity `HttpOnly`, `SameSite=Lax`, `SecurePolicy=Always` fuera de desarrollo, expiración deslizante de 14 días y claves de Data Protection persistidas en PostgreSQL (`data_protection_keys`). | Verificar en producción que la cookie lleva los atributos `HttpOnly`, `Secure` y `SameSite=Lax`, y que un reinicio de Render mantiene sesiones activas. |
| Límites de solicitudes (Rate Limiting) | `RateLimitPolicies` nativo por IP en login, registro, recuperación de contraseña y unión a quinielas (`429 Too Many Requests` en `ProblemDetails`). | Confirmar que las respuestas `429` incluyen `Retry-After` y no filtran detalles internos. |
| Encabezados HTTP | `SecurityHeadersMiddleware` agrega `X-Content-Type-Options: nosniff`, `Referrer-Policy`, `X-Frame-Options: DENY`, `Content-Security-Policy` y `HSTS` en producción. | Inspeccionar cabeceras de `https://batazo.onrender.com/health` con `curl -I`. |
| Secretos y configuración | Ningún secreto en el repositorio; `ConnectionStrings__Batazo`, `SeedAdmin__*` y `Email__*` viven en variables de entorno de Render y `user-secrets` locales. | Confirmar en Render que `SeedAdmin__Password` y `Email__Password` no son valores de prueba y que `.env` no está versionado. |
| Errores y logs | Todas las fallas devuelven `ProblemDetails` con `traceId` y `code` sin trazas de pila ni SQL. Logs estructurados JSON en producción sin contraseñas, cookies ni tokens. | Revisar logs recientes en Render tras el despliegue y confirmar que no aparecen credenciales ni tokens de recuperación. |

## 2. Cómo restaurar la base de datos en Neon

Neon mantiene historial continuo de cambios (Point-in-Time Restore, PITR) dentro de la ventana del plan activo y permite crear ramas instantáneas sin sobrescribir producción antes de verificar.

### Procedimiento recomendado (sin riesgo sobre producción)

1. Inicia sesión en la consola de Neon y abre el proyecto de Batazo.
2. En **Branches**, selecciona la rama principal (`main` o `production`) y elige **Restore** o **Create branch from past state**.
3. Indica la fecha y hora UTC exacta anterior al incidente (por ejemplo, justo antes de un borrado accidental o una migración defectuosa).
4. **Opción segura (recomendada):** crea primero una rama de recuperación (`recovery-YYYYMMDD`), apunta temporalmente tu conexión local o una consulta `psql` de solo lectura hacia esa rama y verifica que las tablas `pools`, `predictions`, `matches` y `match_audit_logs` contienen los datos esperados.
5. Para restaurar en producción, usa **Restore branch** en Neon sobre la rama principal eligiendo el mismo instante (Neon conserva una rama de respaldo automática con el estado anterior).
6. Si necesitas un respaldo lógico portátil antes de un cambio importante, ejecuta desde una máquina autorizada:

```bash
pg_dump "$NEON_DATABASE_URL" --format=custom --no-owner --no-privileges -f batazo-backup.dump
# Restauración sobre una base o rama vacía:
pg_restore --dbname="$TARGET_DATABASE_URL" --no-owner --no-privileges batazo-backup.dump
```

Nunca guardes archivos `.dump` ni cadenas de conexión dentro del repositorio.

## 3. Carga de competición, equipos y jornada real en producción

Antes de invitar al grupo, entra con la cuenta de administrador global en `https://batazo.onrender.com/admin`:

1. Crea los equipos reales de la competición con nombre, siglas (3 letras) y color principal.
2. Crea la competición real en modo manual e inscribe los equipos participantes.
3. Crea la primera jornada y agrega los partidos con su fecha y hora exacta de inicio (la interfaz muestra tu zona horaria local y guarda en UTC).
4. Crea la quiniela del grupo desde la pantalla principal, elige las reglas de puntaje (5-3-1 por defecto; son fijas tras crearla) y copia el código o enlace `/unirse/<código>`.
5. Comprueba `/health` y haz un pronóstico de prueba con tu cuenta para validar el flujo completo.

## 4. Mensaje para el grupo (incluye aviso de arranque en frío)

Plantilla lista para compartir por WhatsApp o chat del grupo:

> ¡Hola! Ya está lista la quiniela en Batazo: https://batazo.onrender.com
>
> **Cómo entrar:**
> 1. Abre el enlace de invitación: `https://batazo.onrender.com/unirse/XXXXXXXX` (o crea tu cuenta y entra con el código `XXXXXXXX`).
> 2. En la pestaña **Pronósticos**, guarda tus marcadores antes de la hora de inicio de cada partido. Cuando empieza un partido, se cierra automáticamente.
>
> **Reglas de puntos:**
> - Marcador exacto: **5 puntos**
> - Acierto de diferencia de goles (incluye empates no exactos, por ejemplo 1-1 vs 0-0): **3 puntos**
> - Acierto de resultado (ganador): **1 punto**
> - Solo es por puntos y diversión, sin dinero ni apuestas.
>
> **Aviso importante:** la app corre en un servidor gratuito que se duerme cuando nadie la usa. Si eres la primera persona en abrirla después de un rato, **puede tardar entre 30 y 60 segundos en cargar la primera pantalla**; dale un momento y después funciona normal.

## Referencias

- [Arquitectura del sistema](./architecture.md)
- [CI/CD y despliegue](./ci-cd-and-deployment.md)
- [Runbook y solución de problemas](./runbook-and-troubleshooting.md)
