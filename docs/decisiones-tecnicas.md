---
title: Registro de decisiones técnicas (ADR)
slug: decisiones-tecnicas
description: Decisiones técnicas vigentes de Batazo (DT-01 a DT-36) en español e inglés con contexto, decisión, motivo y consecuencias.
---

# Registro de decisiones técnicas

[Español](#espanol) · [English](#english)

<a id="espanol"></a>

## Español

Este documento recoge las decisiones técnicas de Batazo que ya se tomaron y se aplicaron, con su motivo. Sirve para entender por qué el proyecto está construido así y para revisar una decisión si las condiciones cambian.

Solo entran decisiones vigentes. Lo que todavía es un plan se agrega cuando se implementa. Si una decisión cambia, se actualiza su entrada y se indica qué la reemplazó.

Cada entrada tiene el mismo formato: contexto, decisión, por qué y consecuencias.

| ID | Decisión | Fecha |
| --- | --- | --- |
| [DT-01](#dt-01) | Stack principal | 16 oct 2026 |
| [DT-02](#dt-02) | Entorno de desarrollo | 16 oct 2026 |
| [DT-03](#dt-03) | Gestión del trabajo con Jira Kanban | 16 oct 2026 |
| [DT-04](#dt-04) | Flujo de Git y protección de `main` | 17 oct 2026 |
| [DT-05](#dt-05) | Estructura de la solución .NET | 17 oct 2026 |
| [DT-06](#dt-06) | Persistencia con EF Core y PostgreSQL | 18 oct 2026 |
| [DT-07](#dt-07) | Configuración y secretos | 18 oct 2026 |
| [DT-08](#dt-08) | Compilación y calidad del backend | 17 oct 2026 |
| [DT-09](#dt-09) | Convenciones de la API | 18 oct 2026 |
| [DT-10](#dt-10) | Herramientas del frontend | 18 oct 2026 |
| [DT-11](#dt-11) | Servir el frontend desde ASP.NET Core | 19 oct 2026 |
| [DT-12](#dt-12) | Imagen Docker de la aplicación | 19 oct 2026 |
| [DT-13](#dt-13) | Integración continua con GitHub Actions | 19 oct 2026 |
| [DT-14](#dt-14) | Base de datos de producción en Neon | 19 oct 2026 |
| [DT-15](#dt-15) | Despliegue en Render | 19 oct 2026 |
| [DT-16](#dt-16) | Contrato de errores de la API | 21 oct 2026 |
| [DT-17](#dt-17) | Validación de entrada | 21 oct 2026 |
| [DT-18](#dt-18) | Logging y configuración tipada | 21 oct 2026 |
| [DT-19](#dt-19) | Reloj inyectable | 21 oct 2026 |
| [DT-20](#dt-20) | Base del frontend | 24 oct 2026 |
| [DT-21](#dt-21) | Identidad visual: tokens, fuentes y recursos de marca | 5 nov 2026 |
| [DT-22](#dt-22) | Componentes base de la interfaz | 6 nov 2026 |
| [DT-23](#dt-23) | Configuración de ASP.NET Core Identity | 6 nov 2026 |
| [DT-24](#dt-24) | Registro de usuario y convención de formularios | 15 nov 2026 |
| [DT-25](#dt-25) | Inicio, cierre de sesión y claves de Data Protection | 5 dic 2026 |
| [DT-26](#dt-26) | Infraestructura de pruebas de integración | 5 dic 2026 |
| [DT-27](#dt-27) | Protección CSRF con Antiforgery y encabezado | 5 dic 2026 |
| [DT-28](#dt-28) | Rol de administrador global y política Admin | 5 dic 2026 |
| [DT-29](#dt-29) | Envío de correos con MailKit y Mailpit | 5 dic 2026 |
| [DT-30](#dt-30) | Restablecimiento de contraseña por enlace | 5 dic 2026 |
| [DT-31](#dt-31) | Limitación de solicitudes por IP | 5 dic 2026 |
| [DT-32](#dt-32) | Encabezados de seguridad HTTP, HSTS y CSP | 5 dic 2026 |
| [DT-33](#dt-33) | Patrón Result/DomainError y modelo de competiciones | 5 dic 2026 |
| [DT-34](#dt-34) | Esquema de competiciones, concurrencia con xmin y retiro de pings | 5 dic 2026 |
| [DT-35](#dt-35) | Modelo de quinielas, códigos CSPRNG y detección de violaciones únicas | 6 dic 2026 |
| [DT-36](#dt-36) | Autorización global por recurso en quinielas (`PoolAccessFilter`) | 6 dic 2026 |
| [DT-37](#dt-37) | Bitácora transaccional de partidos y recálculo idempotente de puntos | 13 dic 2026 |
| [DT-38](#dt-38) | Migraciones idempotentes en CI y despliegue controlado por Deploy Hook | 13 dic 2026 |
| [DT-39](#dt-39) | Escudos en tabla separada, equipos híbridos en quinielas libres y tabla final congelada | 13 dic 2026 |

<a id="dt-01"></a>

### DT-01 · Stack principal

**Contexto.** Batazo es una app de quinielas para un grupo de amigos y, a la vez, una pieza de portafolio de backend. El stack tenía que tener demanda en el mercado costarricense, aprovechar experiencia previa y funcionar con infraestructura gratuita.

**Decisión.**

- Backend en **.NET 10** (versión LTS) con **ASP.NET Core Web API** basado en controladores.
- Persistencia con **Entity Framework Core** y **PostgreSQL** (proveedor Npgsql).
- Frontend en **React con TypeScript**, construido con **Vite**.
- Un **monolito en capas**: la API sirve también el build de React, así que todo se despliega como una sola aplicación.

**Por qué.**

- .NET 10 tiene soporte hasta noviembre de 2028; .NET 8 y 9 lo pierden en noviembre de 2026.
- Los controladores son el estilo más común en proyectos empresariales y en entrevistas.
- PostgreSQL tiene planes gratuitos permanentes y lo aprendido con EF Core y SQL se traslada a SQL Server.
- Servir el frontend desde la misma aplicación evita configurar CORS y permite cookies seguras en el mismo dominio.

**Consecuencias.** Un solo servicio que desplegar y mantener. Se descartan a propósito microservicios, CQRS y MediatR, porque en un proyecto de este tamaño agregan capas sin un beneficio real.

<a id="dt-02"></a>

### DT-02 · Entorno de desarrollo

**Contexto.** El entorno tiene que ser reproducible para que cualquiera pueda clonar el repositorio y ejecutarlo siguiendo una guía.

**Decisión.**

- Desarrollo en **Ubuntu 24.04** con **VS Code** y un conjunto fijo de extensiones.
- **SDK de .NET 10** desde el repositorio oficial de Ubuntu, más la herramienta `dotnet-ef`.
- **Node.js 24 LTS** instalado con **nvm**, no con el gestor de paquetes del sistema.
- **PostgreSQL local dentro de Docker**, nunca instalado en el sistema.
- **Postman** para probar la API.

El detalle de instalación está en [`entorno-de-desarrollo.md`](entorno-de-desarrollo.md).

**Por qué.**

- Microsoft ya no publica paquetes de .NET para Ubuntu 24.04 en su propio repositorio; el de Ubuntu es el camino recomendado.
- nvm instala Node dentro del usuario, sin `sudo`, y permite cambiar de versión con un comando.
- PostgreSQL en Docker deja la base local con la misma versión mayor que la de producción y se puede borrar y recrear sin tocar el sistema.

**Consecuencias.** Hace falta Docker Engine y que el usuario pertenezca al grupo `docker`, que en la práctica equivale a permisos de administrador. Es aceptable en un equipo personal.

<a id="dt-03"></a>

### DT-03 · Gestión del trabajo con Jira Kanban

**Contexto.** Es un proyecto personal, sin fechas fijas, que se avanza cuando hay tiempo disponible. Aun así se quiere trabajar como en un equipo profesional.

**Decisión.**

- Jira con un tablero **Kanban**, sin sprints. Estados: Por hacer, En curso, En revisión y Finalizado.
- **Épicas** para cada módulo o área técnica; **historias** para lo que el usuario puede hacer o ver; **tareas** para trabajo técnico.
- Cada elemento tiene criterios de aceptación y se termina en una o dos sesiones de trabajo.
- Las fases del proyecto se marcan con **etiquetas** (`fase-0`, `fase-1`...).

**Por qué.**

- Scrum supone sprints con fechas y un equipo; aquí solo agregaría ceremonias sin valor.
- Elementos pequeños con criterios claros obligan a terminar cosas completas y verificables.
- Jira permite asignar fases como versiones, pero esa función no está activa en el espacio; las etiquetas cumplen el mismo propósito de filtrar.

**Consecuencias.** El backlog completo vive en un documento aparte y en Jira se cargan las fases a medida que se acercan.

<a id="dt-04"></a>

### DT-04 · Flujo de Git y protección de `main`

**Contexto.** Se quiere un historial claro, revisable y conectado con Jira, y evitar cambios directos a la rama principal.

**Decisión.**

- **Una rama por historia o tarea**, con la clave de Jira y una descripción corta: `KAN-19-plantilla-pr`.
- Commits con **Conventional Commits** y la clave al final: `chore: add pull request template (KAN-19)`.
- **Pull request** al terminar cada elemento, con una plantilla que pide contexto, cambios, criterios de aceptación y cómo se probó.
- **Merge normal** (merge commit), no squash ni rebase.
- **`main` protegida con un ruleset de GitHub**: solo cambia por pull request, no se puede borrar ni reescribir con force push. Las aprobaciones requeridas están en cero.
- **GitHub for Atlassian** conectado con acceso solo al repositorio `batazo`, para que Jira muestre ramas, commits y pull requests de cada elemento.

**Por qué.**

- La clave de Jira en ramas y commits es lo que permite a la integración enlazarlos automáticamente.
- El merge normal conserva todos los commits del elemento y el punto exacto en que se integró.
- Las aprobaciones están en cero porque GitHub no permite aprobar un pull request propio, y el proyecto tiene un solo desarrollador.
- Dar acceso solo al repositorio necesario sigue el principio de mínimo privilegio.

**Consecuencias.** Cada mensaje de commit tiene que entenderse por sí solo, porque todos quedan en `main`. Desde KAN-30, el ruleset también exige que la CI pase antes del merge (ver [DT-13](#dt-13)).

<a id="dt-05"></a>

### DT-05 · Estructura de la solución .NET

**Contexto.** Las reglas del negocio (puntaje, cierre de predicciones) tienen que poder probarse sin base de datos ni servicios externos, y separadas de la exposición HTTP y de la persistencia.

**Decisión.** Tres proyectos de código y uno de pruebas. Todas las referencias apuntan hacia el dominio:

```
src/
  Batazo.Domain           (no referencia a ningún proyecto)
  Batazo.Infrastructure   -> Domain
  Batazo.Api              -> Domain, Infrastructure
tests/
  Batazo.Domain.Tests     -> Domain
web/                      (React, fuera de la solución .NET)
```

- **Domain:** entidades, value objects y reglas de negocio, más las interfaces de lo que el sistema necesita del exterior, como `IMatchResultProvider`. No referencia EF Core, ASP.NET Core ni paquetes externos.
- **Infrastructure:** `DbContext`, configuraciones de EF Core, migraciones, envío de correos y las implementaciones de las interfaces del dominio.
- **Api:** controladores, autenticación, autorización, DTO, validación de entrada y servicios que coordinan cada caso de uso. Es el punto donde se registra la inyección de dependencias.
- **Domain.Tests:** pruebas unitarias del dominio con xUnit.

**Por qué.**

- Un dominio sin dependencias se prueba en milisegundos y no cambia si cambia la base de datos o el proveedor de resultados.
- Las interfaces viven en el dominio porque quien usa un contrato no debe depender de quien lo implementa.
- Se descartó un cuarto proyecto **Application** para los casos de uso. Necesitaría el `DbContext`, así que dependería de EF Core o de interfaces sobre él que no aportan valor a este tamaño. Si la coordinación crece demasiado dentro de la API, extraerla a un proyecto nuevo es un refactor razonable.
- El proyecto de pruebas de integración se crea en la fase 2, cuando se necesite.

**Consecuencias.** Hay que vigilar que la lógica de negocio no se pase a los controladores o servicios de la API. Regla: si es una decisión del negocio, va en el dominio; la API solo coordina.

<a id="dt-06"></a>

### DT-06 · Persistencia con EF Core y PostgreSQL

**Contexto.** DT-01 eligió EF Core y PostgreSQL. Faltaba definir la versión, las convenciones del esquema y cómo se registra la persistencia sin que la API dependa de sus detalles.

**Decisión.**

- **PostgreSQL 18** en todos los entornos: imagen `postgres:18` en local y la misma versión mayor en producción.
- **EF Core 10 con Npgsql** y nombres en **`snake_case`** mediante `UseSnakeCaseNamingConvention` (paquete `EFCore.NamingConventions`). Las clases siguen en PascalCase en C#.
- La configuración de cada entidad va en su propia clase con **`IEntityTypeConfiguration<T>`**, no dentro del `DbContext`.
- Infrastructure expone un método **`AddInfrastructure`** que recibe la configuración y registra sus opciones, el `DbContext` y su health check. La API solo lo llama.

**Por qué.**

- Usar la misma versión mayor en local y en producción evita diferencias de comportamiento entre entornos.
- PostgreSQL convierte a minúsculas los identificadores sin comillas. Con `snake_case`, las tablas y columnas se consultan en SQL sin comillas (`ping_records.created_at`), que es la convención habitual en PostgreSQL.
- Separar la configuración por entidad mantiene el `DbContext` pequeño a medida que crece el modelo.
- Con `AddInfrastructure`, los detalles de EF Core quedan dentro de Infrastructure y `Program.cs` no necesita conocerlos.

**Consecuencias.** Las migraciones generan nombres en `snake_case`, incluida la tabla de historial (`__EFMigrationsHistory` con columnas `migration_id` y `product_version`). Cambiar de convención más adelante obligaría a renombrar todo el esquema.

<a id="dt-07"></a>

### DT-07 · Configuración y secretos

**Contexto.** El repositorio es público. La cadena de conexión y las contraseñas no pueden quedar versionadas, pero cada entorno las necesita.

**Decisión.**

- **Desarrollo:** la cadena de conexión `ConnectionStrings:Batazo` vive en **user-secrets**, fuera de la carpeta del proyecto.
- **Docker Compose local:** las credenciales de PostgreSQL vienen de un **`.env` sin versionar**. En el repositorio solo está **`.env.example`**, con valores de ejemplo. Compose falla si falta `POSTGRES_PASSWORD`, y el puerto de la base solo se publica en `127.0.0.1`.
- **Producción:** variables de entorno del servicio, como `ConnectionStrings__Batazo` y `ASPNETCORE_ENVIRONMENT`.
- La API **no arranca** si falta la cadena de conexión: se valida al arrancar con el patrón Options (ver [DT-18](#dt-18)), con un mensaje claro, en vez de fallar más tarde.

**Por qué.**

- User-secrets y `.env` mantienen los secretos fuera del repositorio sin cambiar el código: ASP.NET Core lee la misma clave desde cualquier fuente de configuración.
- Las variables de entorno son la forma estándar de configurar contenedores y servicios en la nube. El doble guion bajo (`__`) es como .NET representa las secciones (`:`) en variables de entorno.
- Fallar al arrancar hace evidente un error de configuración en el primer despliegue, no en la primera petición.

**Consecuencias.** Quien clone el repositorio tiene que crear su `.env` a partir de `.env.example` y configurar los user-secrets, como explica la guía del entorno. User-secrets no cifra nada: es un archivo JSON en la carpeta del usuario, pensado solo para desarrollo.

<a id="dt-08"></a>

### DT-08 · Compilación y calidad del backend

**Contexto.** El proyecto se compila en la máquina de desarrollo, en la CI y dentro de Docker. Las tres compilaciones tienen que dar el mismo resultado y los problemas deben detectarse pronto.

**Decisión.**

- **`global.json`** fija el SDK `10.0.112` con `rollForward: latestFeature`.
- **`Directory.Build.props`** activa para todos los proyectos los tipos de referencia anulables y **`TreatWarningsAsErrors`**.
- **Central Package Management** (`Directory.Packages.props`): las versiones de los paquetes NuGet se declaran en un solo lugar.
- **`.editorconfig`** define el estilo: UTF-8, saltos de línea LF, sangría y convenciones de C#. `dotnet format --verify-no-changes` lo comprueba.
- La carpeta de **migraciones se marca como código generado** (`generated_code = true`), porque EF Core las crea con su propio estilo y en UTF-8 con BOM.

**Por qué.**

- `latestFeature` acepta parches y bandas posteriores del SDK 10.0, pero nunca uno anterior al fijado. La CI lee el mismo `global.json`.
- Una advertencia suele ser un error real. Tratarla como error impide que se acumulen.
- Con las versiones centralizadas, todos los proyectos usan la misma versión de cada paquete y actualizar es cambiar una línea.
- Las migraciones no las escribe una persona, así que aplicarles reglas de estilo solo genera ruido.

**Consecuencias.** Cualquier advertencia rompe el build. Por ejemplo, usar en .NET 10 la API obsoleta `KnownNetworks` en vez de `KnownIPNetworks` impide compilar. Las migraciones siguen revisándose en cada PR, porque cambian la base; solo se excluyen del chequeo de estilo.

<a id="dt-09"></a>

### DT-09 · Convenciones de la API

**Contexto.** Antes de construir funcionalidades reales hacía falta fijar cómo recibe y responde la API, cómo informa errores y cómo maneja el tiempo, para que todos los endpoints sigan el mismo patrón.

**Decisión.**

- Controladores con **`[ApiController]`** y **DTO explícitos** para solicitudes y respuestas. Las entidades de EF Core nunca salen de la API.
- **Validación de formato con atributos** en los DTO (`[Required]`, `[MaxLength]`). `[ApiController]` responde 400 automáticamente si no se cumplen. El detalle está en [DT-17](#dt-17).
- **ProblemDetails** como formato de todos los errores HTTP.
- **`TimeProvider`** registrado como singleton para obtener la hora actual, siempre en UTC. El detalle está en [DT-19](#dt-19).
- **OpenAPI** solo se publica en desarrollo.
- **`/health`** con un health check que comprueba la conexión a la base: responde 200 si está bien y 503 si no.
- El endpoint **`api/pings`** y su tabla son **temporales**: sirvieron para probar la cadena completa en la fase 0 y se eliminan en la fase 1.

**Por qué.**

- Los DTO separan el contrato HTTP del modelo de datos. Un cambio en la base no rompe a los clientes, y nunca se exponen campos internos por accidente.
- ProblemDetails es un estándar (RFC 9457) y ASP.NET Core lo genera sin código adicional.
- Pedir la hora a `TimeProvider` en vez de usar `DateTime.UtcNow` directamente permite controlar el tiempo en las pruebas. Es clave para probar el cierre exacto de las predicciones. Además, Npgsql solo acepta instantes con desfase cero en columnas `timestamptz`.
- No publicar OpenAPI en producción reduce la información que se expone sobre la API.
- Un health check que no mira la base diría que todo está bien con la base caída.

**Consecuencias.** Hay que mapear cada entidad a su DTO. PostgreSQL guarda los instantes con precisión de microsegundos y .NET con 100 nanosegundos, así que un valor leído de la base puede diferir en el último dígito del que se tenía en memoria; las pruebas que comparen instantes deben tenerlo en cuenta. El formato común de todos los errores se define en [DT-16](#dt-16).

<a id="dt-10"></a>

### DT-10 · Herramientas del frontend

**Contexto.** DT-01 eligió React con TypeScript y Vite. Faltaba definir la calidad del código del frontend y cómo se comunica con la API durante el desarrollo.

**Decisión.**

- Proyecto en **`web/`** creado con la plantilla oficial de Vite para React con TypeScript, con **TypeScript en modo estricto**.
- **ESLint** con la configuración de la plantilla (reglas de TypeScript y de hooks de React), en lugar de Oxlint.
- **Prettier** para el formato, con `eslint-config-prettier` para que ESLint no aplique reglas de formato que choquen con él. Scripts `format` y `format:check`.
- **Proxy de Vite** en desarrollo: las peticiones a `/api` se reenvían a la API local en el puerto 5224.

**Por qué.**

- El modo estricto atrapa en compilación errores que de otro modo aparecerían en el navegador.
- ESLint es la herramienta más madura, tiene el ecosistema de plugins que usa la plantilla (`typescript-eslint` y las reglas de hooks de React) y viene configurado. Oxlint es más rápido, pero en un proyecto de este tamaño la velocidad no es un problema.
- Separar formato (Prettier) de calidad (ESLint) evita que dos herramientas se contradigan.
- Con el proxy, el navegador ve el frontend y la API en el mismo origen, igual que en producción. Así no hace falta CORS y las cookies de la fase 1 funcionarán igual en desarrollo.

**Consecuencias.** En desarrollo hay que levantar dos procesos, la API y el servidor de Vite. La CI ejecuta lint, el chequeo de formato y el build, que incluye la revisión de tipos.

<a id="dt-11"></a>

### DT-11 · Servir el frontend desde ASP.NET Core

**Contexto.** DT-01 definió que la API sirve el build de React. Había que resolver cómo llega ese build a la aplicación publicada y cómo conviven las rutas del cliente con las de la API.

**Decisión.**

- **`UseStaticFiles`** sirve los archivos de `wwwroot`, en lugar de `MapStaticAssets`.
- Una ruta **`/api/{**path}`** responde **404 con ProblemDetails** para cualquier ruta de API que no exista.
- **`MapFallbackToFile("index.html")`** devuelve el frontend para las rutas del cliente, como `/quinielas/5`.
- Un target de MSBuild, **`PublishFrontend`**, ejecuta `npm ci` y `npm run build` al publicar y agrega `web/dist` a la salida bajo `wwwroot`. Se desactiva con `-p:BuildFrontend=false`. El build nunca se copia a la carpeta `wwwroot` del código fuente.

**Por qué.**

- `MapStaticAssets` trabaja con los archivos que conoce al compilar el proyecto .NET. El build de Vite se agrega después, al publicar o dentro de Docker, así que `UseStaticFiles`, que sirve lo que haya en disco, encaja mejor.
- Sin el fallback de `/api`, una ruta de API inexistente devolvería el HTML de React con un 200, y el cliente no podría distinguir el error.
- El fallback a `index.html` permite que React Router resuelva las rutas en el navegador. No captura rutas con extensión, así que un archivo inexistente devuelve 404.
- Con el target, `dotnet publish` produce la aplicación completa con un solo comando, y el repositorio no contiene archivos generados.

**Consecuencias.** `dotnet publish` necesita Node instalado, salvo con `BuildFrontend=false`. Por el fallback, un método no soportado en una ruta existente, como `GET /api/pings`, responde 404 en vez de 405.

<a id="dt-12"></a>

### DT-12 · Imagen Docker de la aplicación

**Contexto.** La aplicación se despliega como contenedor. La imagen tenía que ser pequeña, segura y funcionar igual en local y en Render.

**Decisión.**

- **Dockerfile multietapa**:
  - `frontend` (`node:24-slim`) construye React.
  - `backend` (`sdk:10.0`) restaura en su propia capa y publica con `-p:BuildFrontend=false`.
  - `final` (`aspnet:10.0`) solo lleva la salida publicada y el build de React en `wwwroot`.
- La imagen final corre con el **usuario sin privilegios** de la imagen base (`USER $APP_UID`).
- El **`ENTRYPOINT`** traduce la variable `PORT` a `ASPNETCORE_HTTP_PORTS`, con 8080 por defecto, y usa `exec` para que `dotnet` sea el proceso principal.
- **`.dockerignore`** excluye `.env`, `bin`, `obj`, `node_modules`, `web/dist`, `.git`, `tests` y `docs`.
- **Compose** incluye un servicio `app` con el perfil `app`, conectado a la base por la red interna (`Host=db`).

**Por qué.**

- Con varias etapas, la imagen final no lleva Node, el SDK ni el código fuente.
- Copiar primero los archivos de dependencias aprovecha la caché de capas: si solo cambia el código, no se vuelven a descargar paquetes.
- `node:24-slim` usa glibc, como el entorno donde se generó `package-lock.json`. Alpine usa musl y puede fallar con dependencias nativas.
- Sin root, una vulnerabilidad en la app tiene muy pocos permisos dentro del contenedor.
- Leer `PORT` al arrancar cumple lo que pide Render sin que la aplicación conozca a Render. Con `exec`, la app recibe la señal de apagado y termina ordenadamente.
- Excluir `.env` del contexto impide que la contraseña de la base termine dentro de una capa de la imagen.
- El servicio en Compose deja documentado y reproducible cómo correr la imagen contra una base real.

**Consecuencias.** La imagen ocupa unos 350 MB en disco. Al arrancar, Npgsql registra que no encuentra `libgssapi_krb5.so.2`, la biblioteca de Kerberos; no afecta porque la autenticación es por contraseña. Después de `docker compose up`, la app tarda unos segundos en aceptar conexiones.

<a id="dt-13"></a>

### DT-13 · Integración continua con GitHub Actions

**Contexto.** Antes de la CI, cada comprobación dependía de ejecutarla a mano. Se necesitaba una verificación automática y obligatoria antes de integrar cambios.

**Decisión.**

- Un workflow (`.github/workflows/ci.yml`) con dos jobs en paralelo:
  - **Backend:** restore, build en Release, pruebas y `dotnet format --verify-no-changes`. El SDK se instala desde `global.json`.
  - **Frontend:** Node 24 con caché de npm, `npm ci`, lint, `format:check` y build.
- Se ejecuta en **push a `main`** y en **todos los pull requests**.
- Permisos mínimos: **`contents: read`**.
- El ruleset de `main` exige los checks **`Backend`** y **`Frontend`**, sin exigir que la rama esté actualizada con `main`.

**Por qué.**

- Como `main` solo cambia por PR, cada push a la rama de un PR ya dispara la CI. Ejecutarla también en todo push duplicaría el trabajo.
- Los chequeos de formato no estaban en los criterios mínimos, pero son baratos y evitan que el estilo se degrade.
- Exigir la rama actualizada obligaría a sincronizarla cada vez que `main` avance. En un proyecto de una persona es fricción sin beneficio claro.
- El runner usa `ubuntu-latest` sin fijar versión: las herramientas se instalan con sus propias acciones y dependen poco del sistema base.

**Consecuencias.** Si GitHub Actions no puede ejecutarse, no se puede integrar nada en `main`. Ya ocurrió con un bloqueo de facturación de la cuenta, que impidió arrancar los jobs hasta resolverlo. El despliegue también espera a la CI (ver [DT-15](#dt-15)).

<a id="dt-14"></a>

### DT-14 · Base de datos de producción en Neon

**Contexto.** La aplicación necesita una base PostgreSQL siempre disponible, gratuita y cerca del servicio que la usa.

**Decisión.**

- Proyecto en **Neon**, región **AWS US East 1 (N. Virginia)**, con **PostgreSQL 18** y la rama `production`.
- Cadena de conexión con el formato de Npgsql, **`SSL Mode=VerifyFull`** y **`Channel Binding=Require`**.
- Una **sola cadena, con pooling** (host con `-pooler`), para la aplicación y para las migraciones.
- La cadena solo existe en la consola de Neon y como variable de entorno del servicio.

**Por qué.**

- Virginia es una región que ofrecen Neon y Render, y la más cercana a Costa Rica de las disponibles en ambos. Tener la app y la base en la misma región evita latencia en cada consulta.
- `VerifyFull` cifra la conexión y además comprueba que el certificado corresponde al servidor, lo que protege contra suplantación. Es el formato que recomienda Neon para .NET.
- Neon recomienda la conexión directa para migraciones porque algunas herramientas no funcionan con PgBouncer en modo transacción. Con Npgsql, el bloqueo de migraciones de EF Core es un `LOCK TABLE` dentro de la transacción, que sí funciona a través del pooler. Así basta con un secreto.

**Consecuencias.** La región no se puede cambiar sin migrar los datos. El plan gratuito apaga el cómputo cuando no hay actividad: la primera consulta después tarda más (en la prueba, cerca de 5,6 segundos contando el arranque de la app). Hay que vigilar el consumo de cómputo, porque el health check periódico consulta la base. Cuando las migraciones pasen al pipeline (F2-06), se podrá usar la conexión directa para ellas.

<a id="dt-15"></a>

### DT-15 · Despliegue en Render

**Contexto.** La fase 0 termina con la aplicación pública leyendo y escribiendo en la base de producción.

**Decisión.**

- **Web service con Docker** en Render, desde la rama `main`, región **Virginia (US East)** y plan gratuito.
- **Auto-deploy "After CI Checks Pass"**: Render despliega un commit de `main` solo después de que su CI pasa.
- **`/health`** como health check del servicio.
- Variables de entorno: **`ConnectionStrings__Batazo`** y **`ASPNETCORE_ENVIRONMENT=Production`**.
- **Migraciones al arrancar**: `ApplyMigrationsAsync`, en Infrastructure, las aplica antes de atender peticiones. Si fallan, la aplicación no arranca.
- **Encabezados reenviados** (`X-Forwarded-For` y `X-Forwarded-Proto`) como primer middleware, aceptándolos de cualquier origen (`KnownIPNetworks` y `KnownProxies` vacíos).

**Por qué.**

- Render construye la imagen desde el Dockerfile del repositorio, así que no hace falta un registro de imágenes aparte.
- Esperar a la CI garantiza que nunca llega a producción un commit que no pasó las comprobaciones.
- Con el health check, una versión nueva que no responde no reemplaza a la que funciona.
- Aplicar las migraciones al arrancar es la opción del plan gratuito, donde el comando previo al despliegue (*pre-deploy*) es de pago. Es temporal: en F2-06 pasan al pipeline.
- Render termina el HTTPS en su balanceador y reenvía la petición por HTTP. Sin los encabezados reenviados, la app vería el esquema y la IP del proxy, y construiría URL con `http://`. Las IP del proxy no son fijas y el contenedor solo es accesible a través de él, así que se aceptan de cualquier origen.

**Consecuencias.** El plan gratuito duerme el servicio tras 15 minutos sin tráfico, y la primera visita después tarda en responder. El health check de Render llega directo al contenedor, sin encabezados reenviados, y genera el aviso "Failed to determine the https port"; se resuelve en F1-18. Si la versión nueva no pasa el health check, por ejemplo porque falló una migración, Render cancela el deploy y mantiene la anterior, según su documentación. No se ha probado en el plan gratuito. Si la migración se aplica pero la app falla después, la versión anterior queda corriendo con el esquema nuevo.

<a id="dt-16"></a>

### DT-16 · Contrato de errores de la API

**Contexto.** Los errores de los controladores ya eran ProblemDetails, pero una excepción no controlada no tenía un manejador propio, las respuestas de error sin cuerpo (como un 404 de un archivo inexistente) llegaban vacías y no estaba definido qué significa cada código HTTP en Batazo.

**Decisión.**

- **Todo error de la API responde con ProblemDetails** (RFC 9457) e incluye `traceId`. `AddProblemDetails` registra el servicio común que usan los controladores, `Results.Problem` y los middleware de errores.
- **Excepciones no controladas:** fuera de desarrollo, `UseExceptionHandler` responde un 500 genérico y el detalle queda en los logs. En desarrollo se usa la página de excepciones para desarrolladores.
- **Errores sin cuerpo:** `UseStatusCodePages` los convierte en ProblemDetails.
- **Significado de cada código:**

| Código | Cuándo se usa | Quién lo produce |
| --- | --- | --- |
| 400 Bad Request | La solicitud no tiene el formato correcto (campo obligatorio vacío, valor fuera de rango) o incumple una regla de negocio sobre los datos enviados | Validación del DTO, con `errors` por campo; o el dominio, con `code` |
| 401 Unauthorized | No hay sesión iniciada o expiró | Autenticación |
| 403 Forbidden | Hay sesión, pero el usuario no tiene permiso para esa acción sobre un recurso que sí puede ver (por ejemplo, un miembro que no administra la quiniela intenta expulsar a otro) | Autorización |
| 404 Not Found | El recurso no existe, **o el usuario no es miembro de la quiniela** a la que pertenece | Controladores y autorización |
| 409 Conflict | La operación choca con el estado actual: un dato único repetido (nombre de usuario), una predicción sobre un partido ya cerrado, unirse a una quiniela de la que ya es miembro | El dominio, con `code` |
| 429 Too Many Requests | Se superó el límite de solicitudes | Limitador de solicitudes |
| 500 Internal Server Error | Un fallo inesperado: la base no responde, un error de programación | Manejador global |

- **Errores de negocio con código propio:** además del código HTTP, llevan un campo `code` estable, en inglés porque es un identificador, con el formato `module.reason`, en minúsculas y con guiones (`prediction.closed`, `user.username-taken`). El catálogo crece con cada historia; el mecanismo con el que el dominio informa estos errores se decide con la primera regla de negocio.
- **Excepción consciente:** `/health` responde texto plano (`Healthy` o `Unhealthy`), porque lo consume la plataforma de despliegue, no los clientes de la API.

**Por qué.**

- Un solo formato permite que el frontend interprete cualquier error con el mismo código.
- El `traceId` en cada respuesta permite relacionar un error que ve un usuario con su registro en los logs.
- En producción nunca se exponen trazas, mensajes internos ni SQL: revelan cómo está construido el sistema y el cliente no puede hacer nada con ellos.
- Responder 404 a quien no es miembro evita confirmar que una quiniela existe.
- El código HTTP indica el tipo de problema, pero no cuál. El campo `code` permite que el frontend y las pruebas distingan errores concretos sin depender del texto del mensaje.

**Consecuencias.**

- Un archivo estático inexistente también responde ProblemDetails en JSON.
- Los logs de producción incluyen el `traceId` de cada petición, así que un error reportado por un usuario se encuentra a partir de él; ver [DT-18](#dt-18).
- Los mensajes de validación se escriben en español en cada DTO; ver [DT-17](#dt-17).

<a id="dt-17"></a>

### DT-17 · Validación de entrada

**Contexto.** La validación con atributos ya funcionaba, pero los mensajes salían en inglés, las claves de `errors` usaban el nombre de la propiedad de C# (`Message`) en vez del nombre del JSON (`message`), y un JSON mal formado devolvía mensajes con nombres de clases internas, posiciones del texto y el nombre del parámetro del controlador.

**Decisión.**

- **Formato en los DTO, reglas de negocio en el dominio.** Las anotaciones nativas de `System.ComponentModel.DataAnnotations` comprueban la forma de los datos (obligatorio, longitud, rango, formato). Lo que depende del estado del sistema, como si una predicción sigue abierta, va en el dominio. Sin FluentValidation.
- **Cada anotación lleva su `ErrorMessage` en español**, porque el frontend muestra ese texto tal cual junto al campo. En los mensajes se usan los marcadores del atributo en vez de repetir valores (`{1}` para la longitud en `MaxLength`).
- **Los DTO de entrada son records con propiedades `init`**, con los atributos sobre cada propiedad. Los DTO de salida, que no se validan, pueden ser records posicionales.
- **Las claves de `errors` usan el nombre del JSON**, gracias a `SystemTextJsonValidationMetadataProvider`.
- **Sin `[Required]` implícito** (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`): todo campo obligatorio lleva su `[Required]` explícito.
- **Los errores al leer el JSON no exponen detalles** (`AllowInputFormatterExceptionMessages = false`), y el cuerpo vacío tiene un mensaje en español.
- **Idioma:** los identificadores (claves de `errors`, `code` de los errores de negocio, nombres en el código) van en inglés; los textos para el usuario, en español.

**Por qué.**

- La aplicación es solo en español, así que es más simple que la API mande el texto final que mantener un diccionario aparte en el frontend.
- Con un record posicional, los atributos quedan en el parámetro del constructor y no en la propiedad, y `SystemTextJsonValidationMetadataProvider` no los renombra. Con propiedades, el nombre de la clave coincide con el JSON y el frontend puede marcar el campo correcto.
- El `[Required]` implícito de los tipos no anulables genera mensajes en inglés y errores sobre el parámetro del controlador. Hacerlo explícito deja cada regla visible en el DTO.
- Los mensajes de System.Text.Json revelan cómo está construida la API sin ayudar al cliente.

**Consecuencias.**

- Las propiedades de texto obligatorias se declaran con `= string.Empty` para cumplir la nulabilidad; `[Required]` sigue rechazando el texto vacío. No se usa el modificador `required` de C#, porque System.Text.Json lo aplica al leer el JSON y el error llegaría como un error de formato, sin el mensaje en español.
- Un JSON mal formado o con un tipo incorrecto responde con el texto genérico `The input was not valid.`, en inglés. No es configurable sin reemplazar la fábrica de respuestas de validación, y el frontend nunca lo provoca, así que se acepta.

<a id="dt-18"></a>

### DT-18 · Logging y configuración tipada

**Contexto.** Los logs salían en el formato de texto por defecto, sin el `traceId` de la petición, cada consulta exitosa quedaba registrada y una sola excepción de base de datos generaba tres entradas de error. La configuración se leía con textos sueltos (`GetConnectionString("Batazo")`) y una comprobación a mano.

**Decisión.**

- **`ILogger` nativo, sin Serilog.** En producción, salida en **JSON** (`appsettings.Production.json`) con los *scopes* de cada petición (`TraceId`, `SpanId`, `RequestPath`, `ActionName`) y la hora en UTC con formato ISO 8601. En desarrollo se mantiene el formato de texto, más cómodo de leer en la terminal.
- **Niveles en producción:** se hereda `Default: Information` y `Microsoft.AspNetCore: Warning`; además, `Microsoft.EntityFrameworkCore.Database.Command: Warning` (solo los comandos que fallan, con su SQL) y `Microsoft.EntityFrameworkCore.Query: None` (repetía la misma traza que el manejador global). En desarrollo se registra todo el SQL.
- **Datos sensibles:** nunca se registran contraseñas, tokens, cookies ni cadenas de conexión. En concreto:
  - `EnableSensitiveDataLogging` nunca se activa, así que los parámetros de SQL aparecen como `?`.
  - No se usa `UseHttpLogging` con cuerpos ni encabezados.
  - No se pasan a un log los DTO de autenticación ni secciones completas de la configuración.
  - La página de excepciones para desarrolladores, que muestra encabezados y cookies, solo existe en `Development`.
- **Configuración con el patrón Options:** cada grupo de ajustes es una clase enlazada a su sección con `Bind`, validada con atributos (`ValidateDataAnnotations`) y comprobada al arrancar (`ValidateOnStart`). Cada proyecto registra sus propias opciones. La primera es `ConnectionStringsOptions`, en Infrastructure. Los mensajes de estas validaciones van en inglés, porque los lee quien despliega la aplicación, no el usuario.

**Por qué.**

- En JSON, cada entrada es un objeto con campos que una herramienta puede filtrar, por ejemplo todos los errores de un `traceId`.
- Con el `TraceId` en los logs, el que devuelve cada respuesta de error lleva directo a su traza.
- Registrar cada consulta exitosa genera volumen sin valor. Con los niveles nuevos, una excepción de base de datos deja dos entradas: el SQL que falló y la traza completa.
- Con Options, la configuración tiene tipos, se valida con los mismos atributos que los DTO y una configuración incompleta impide arrancar, en vez de fallar con la primera petición.

**Consecuencias.**

- Infrastructure depende de `Microsoft.Extensions.Options.ConfigurationExtensions` y `Microsoft.Extensions.Options.DataAnnotations`.
- Las advertencias de diseño de consultas de EF Core (categoría `Query`) no se ven en producción; se ven en desarrollo, donde se escriben las consultas.
- Se comprobó que la contraseña de la base no aparece en los logs. La regla de datos sensibles se vuelve a revisar al agregar Identity (F1-08) y el envío de correos (F1-15).
- Mientras las migraciones se apliquen al arrancar, la primera en pedir la cadena es la migración, así que el error de una configuración inválida aparece desde ahí.

<a id="dt-19"></a>

### DT-19 · Reloj inyectable

**Contexto.** La regla más delicada del dominio es el cierre de predicciones: se cierran exactamente a la hora de inicio del partido, y esa comparación debe probarse en el límite exacto. Si el código lee la hora del sistema, una prueba no puede fijar el instante.

**Decisión.**

- **`TimeProvider` de .NET**, registrado como `TimeProvider.System`. El código que necesita la hora actual la pide con `GetUtcNow()`. No se crea una abstracción propia como `IClock`.
- **La hora del sistema está prohibida por el compilador.** `Microsoft.CodeAnalysis.BannedApiAnalyzers`, aplicado a todos los proyectos con `GlobalPackageReference`, lee `BannedSymbols.txt` y marca como error (RS0030) cualquier uso de `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` y `DateTimeOffset.UtcNow`, también en las pruebas.
- **El dominio recibe el instante como parámetro** (`DateTimeOffset now`), no el `TimeProvider`. La capa que coordina el caso de uso pide la hora y se la pasa.
- **Pruebas:** las del dominio usan instantes fijos (`kickoff`, `kickoff.AddTicks(-1)`). Las de integración (fase 2) reemplazarán el `TimeProvider` registrado por `FakeTimeProvider` cuando haga falta.

**Por qué.**

- `TimeProvider` es parte de .NET desde la versión 8 y está pensado para sustituirse en pruebas, así que una interfaz propia no aportaría nada.
- Revisar a mano que nadie use la hora del sistema depende de acordarse; con el analizador, el build falla en el editor, en la CI y en Docker.
- Con el instante como parámetro, cada regla con fechas es una función pura: el mismo instante da siempre el mismo resultado, y la firma muestra que depende del momento.

**Consecuencias.**

- El `Dockerfile` copia `BannedSymbols.txt` junto con los demás archivos de configuración de la raíz, porque la compilación dentro de Docker también lo necesita.
- El analizador es una dependencia solo de compilación; no forma parte de la aplicación publicada.
- Las pruebas tampoco pueden usar la hora del sistema: cada prueba con fechas declara su instante.
- La primera regla que aplica esta convención es el cierre de predicciones (F1-31).

<a id="dt-20"></a>

### DT-20 · Base del frontend

**Contexto.** El frontend era la plantilla de Vite con una página temporal que llamaba a la API con `fetch` directo y mostraba el código HTTP cuando algo fallaba. Todas las pantallas de la fase 1 necesitan lo mismo: llamar a la API, interpretar los errores de DT-16 y DT-17, separar rutas públicas de protegidas y mostrar los estados de carga, error y vacío de la misma forma.

**Decisión.**

- **Un solo cliente HTTP** (`web/src/api/client.ts`), con `fetch` nativo y sin librería. `apiFetch<T>` es la única puerta a la API: agrega `Content-Type: application/json` cuando hay cuerpo y lanza `ApiError` ante cualquier respuesta fuera de 2xx. `ApiError` lleva el status del protocolo (`response.status`) y el ProblemDetails, que solo se lee si el `Content-Type` es `application/problem+json`. Un fallo de red sube como el error original de `fetch`.
- **Tipo `ProblemDetails` con todos los campos opcionales** y `errors` como `Record<string, string[]>`. Antes de usar el cuerpo se comprueba que sea un objeto. La respuesta de éxito se convierte a `T` sin validarla.
- **TanStack Query v5** para el estado del servidor, con un único `QueryClient`. No reintenta los errores 4xx; los 5xx y los fallos de red se reintentan hasta 3 veces. El resto de los valores por defecto no cambia.
- **React Router v8 en modo de datos** (`createBrowserRouter`), sin `loader`: los datos los pide TanStack Query. Una ruta raíz con `errorElement` muestra `RouteErrorPage` si una página falla al renderizarse.
- **Rutas protegidas con un guardián** (`ProtectedRoute`) que depende de `useSessionStatus`, con tres estados: `checking`, `authenticated` y `anonymous`. Hasta F1-12 el hook devuelve siempre `anonymous`. Sin sesión, el guardián redirige a `/login` con `replace`.
- **Componentes de estado:** `LoadingState` (`role="status"`), `ErrorState` (`role="alert"`, con reintento opcional) y `EmptyState` (título, frase y como mucho una acción). `getErrorMessage` traduce cada error a un título y una descripción para personas. Nunca se muestran códigos HTTP, trazas ni el `title` que genera ASP.NET Core, y lo que no es un `ApiError` recibe un mensaje genérico. Los 400 y 409 no pasan por aquí: los formularios muestran los textos en español que manda el backend.
- **Sin estilos propios por ahora.** Se quitaron los estilos de la plantilla de Vite; los de la marca llegan con F1-06.

**Por qué.**

- Con una sola puerta, todos los errores llegan con la misma forma, y lo que falta (el encabezado antifalsificación de F1-12) se agrega en un solo lugar. Para esto `fetch` alcanza.
- El status del protocolo siempre existe; el cuerpo no. Un 502 del proxy de Vite o de Render no trae ProblemDetails.
- Validar cada respuesta de éxito exigiría una librería o un guard por tipo. La API es propia y vive en el mismo repositorio, y el riesgo queda concentrado en una sola línea.
- Repetir un 4xx no cambia el resultado, y con los valores por defecto retrasaría el error unos 7 segundos.
- El modo de datos da una pantalla de error controlada por ruta y deja las rutas en una lista fácil de leer. No se usan `loader` para no tener dos lugares que piden datos.
- Un hook con un valor fijo evita inventar el contrato de un endpoint que todavía no existe y evita guardar la sesión en `localStorage`. F1-12 solo cambia el cuerpo del hook. Los tres estados evitan mandar a `/login` a alguien con sesión mientras se confirma.
- El guardián es comodidad para el usuario, no seguridad: la autorización la decide siempre el servidor.
- Los mensajes siguen la regla del sistema de diseño de no mostrar detalles técnicos. El 404 no dice "no existe" porque DT-16 lo usa también para quien no es miembro. Un `TypeError` puede ser un fallo de red o un error de programación, así que no se presenta como "sin conexión".

**Consecuencias.**

- `react-router-dom` no se usa, porque la v8 lo eliminó: se importa de `react-router` y de `react-router/dom`.
- `apiFetch` falla con respuestas sin cuerpo (204). Se contempla con el primer endpoint que las devuelva.
- No hay pruebas automatizadas del frontend, como decidió el backlog; el guardián y los mensajes se prueban a mano.
- Las mutaciones conservan los reintentos por defecto de TanStack Query; se revisan con la primera.
- Con la API local apagada, el proxy de Vite responde 502, así que en desarrollo ese caso llega como `ApiError` y no como fallo de red.
- Hasta F1-06 la aplicación se ve con los estilos por defecto del navegador. El favicon SVG de la marca ya está en `web/public`.

<a id="dt-21"></a>

### DT-21 · Identidad visual: tokens, fuentes y recursos de marca

**Contexto.** El sistema de diseño de Batazo define los colores, la tipografía, el espaciado y los recursos de marca. Publica `tokens.json`, pero no un `tokens.css`, y pide que el CSS del repositorio sea una copia generada, nunca editada a mano, sin colores en hexadecimal dentro de los CSS Modules. Hasta ahora la aplicación usaba los estilos por defecto del navegador.

**Decisión.**

- **Tokens generados por un script propio.** `web/src/styles/tokens.json` es una copia del archivo del sistema de diseño. `npm run tokens` ejecuta `web/scripts/build-tokens.js`, que genera `web/src/styles/tokens.css`, y después Prettier le da formato. Un valor simple va en `:root`; un valor con `light` y `dark` va en `:root` y en `@media (prefers-color-scheme: dark)`. Las duraciones pasan a `0ms` con `prefers-reduced-motion: reduce`. La tipografía se convierte en `--font-sans`, `--font-display` y una variable `--text-<estilo>` por cada estilo de la escala, pensada para la propiedad `font`. Sin Style Dictionary ni otra librería.
- **Modo oscuro según el sistema operativo**, sin selector manual de tema por ahora.
- **`global.css` mínimo:** `box-sizing`, fondo, texto y tipografía del `body`, la escala en `h1` a `h3`, enlaces subrayados y el anillo de foco de la marca en `:focus-visible`.
- **Fuentes alojadas en el repositorio:** Inter variable y Montserrat 800, en `.woff2` con el subconjunto latin, sacados de los paquetes de Fontsource 5.3.0 con `npm pack`, sin instalarlos. Cada una va con su licencia (`Inter-OFL.txt` y `Montserrat-OFL.txt`) y se declara en `fonts.css` con `font-display: swap`.
- **Recursos de marca del kit oficial:** logos y símbolos en `web/src/assets/brand/`, y favicons, ícono de iOS e imagen para compartir en `web/public/`, con sus etiquetas en `index.html`.
- **Componentes con CSS Modules y solo tokens semánticos** (`--color-*`), nunca primitivas ni hexadecimales. `ErrorState` sigue el componente Alert del sistema de diseño, `EmptyState` pinta el símbolo mono con una máscara CSS y `LoadingState` muestra un círculo giratorio que se detiene con movimiento reducido.

**Por qué.**

- El script hace que "cambio el JSON y regenero" no dependa de nadie, y con unas 80 líneas se entiende entero; para un JSON de este tamaño una librería no aporta.
- El sistema de diseño indica seguir `prefers-color-scheme` por defecto, y el selector manual no está en los criterios de F1-06.
- Con los tokens semánticos, cada componente pasa a modo oscuro sin código propio y mantiene los contrastes que el sistema de diseño ya calculó.
- Alojar las fuentes evita depender de Google en producción, como pide el manual de marca. El subconjunto latin cubre todo el español y deja a Inter en 48 KB. `npm pack` entrega los `.woff2` con una versión fija sin agregar una dependencia.
- La máscara CSS permite que el símbolo tome el color del tema sin meter el SVG en línea, lo que exigiría un plugin nuevo.

**Consecuencias.**

- Para cambiar un valor de marca, se copia el `tokens.json` nuevo del sistema de diseño y se ejecuta `npm run tokens`. `tokens.css` no se edita a mano.
- `font-variant-numeric: tabular-nums` se declara en el CSS Module después de `font: var(--text-…)`, porque la propiedad `font` lo reinicia.
- Un carácter fuera del subconjunto latin se muestra con la fuente del sistema. Actualizar las fuentes es manual: otro `npm pack` con la versión nueva.
- Diferencias con las vistas previas del sistema de diseño: el título del error usa `--text-label` (14 px) en lugar de 15 px, el relleno del botón usa `--space-2` en lugar de 10 px, el símbolo del estado vacío lleva `aria-hidden` en lugar de `role="img"`, y hay dos archivos de licencia en lugar de un `OFL.txt`. El indicador de `LoadingState` no está definido en el sistema de diseño.
- El botón de reintento de `ErrorState` tiene estilo propio hasta que exista el componente `Button`.
- `og:image` apunta a `https://batazo.onrender.com`; si cambia el dominio, hay que actualizarlo.
- Los íconos de 192 y 512 px (PWA, fase 4) están en el repositorio, pero no entran en el build porque nadie los importa.
- Los SVG de marca son una reconstrucción. El arte final los reemplaza con los mismos nombres de archivo.
- Las páginas todavía no tienen márgenes laterales; llegan con la estructura general de la interfaz.

<a id="dt-22"></a>

### DT-22 · Componentes base de la interfaz

**Contexto.** F1-06 pide un conjunto de componentes reutilizables con la identidad de la marca: botón con estado de carga, campo con error, tarjeta, tabla, alerta, diálogo de confirmación y distintivo de equipo. El sistema de diseño tiene vistas previas para algunos (botón, alerta, tabla de posiciones, tarjeta de partido) y para otros solo tokens.

**Decisión.**

- **Componentes propios en `web/src/components/`, sin librería**, cada uno con su CSS Module y solo tokens semánticos.
- **`Button` y `TextField` aceptan todas las props del elemento nativo** (`<button>` e `<input>`) y suman las suyas: `variant` e `isLoading` en el botón; `label` y `error` en el campo. El botón es `type="button"` por defecto y queda deshabilitado mientras carga. El campo genera su `id` con `useId`, conecta la etiqueta con `htmlFor` y el error con `aria-describedby`, y marca `aria-invalid`.
- **`Alert`** con cuatro tonos (éxito, error, advertencia e información), ícono y `role="alert"` solo para error. `ErrorState` pasa a usar `Alert` y `Button`.
- **`Card`** es un contenedor con borde y sin sombra, que puede renderizarse como `div`, `section`, `article` o `li`.
- **`Table`** envuelve una `<table>` real con `<caption>`. Las filas las escribe quien la usa; las celdas numéricas se marcan con `data-numeric`. El contenedor se desplaza en horizontal en móvil y se puede recorrer con el teclado.
- **`ConfirmDialog`** usa el elemento nativo `<dialog>` con `showModal()`.
- **`TeamBadge`** pinta un círculo con el color del equipo y su código, y elige texto claro u oscuro según el contraste calculado con la fórmula de WCAG (`web/src/lib/color.ts`). Si el color no es un hexadecimal válido, usa los colores neutros.

**Por qué.**

- Aceptar las props nativas evita reinventar la API de un botón o un input, y el resto del código los usa igual que a los elementos de HTML.
- `<dialog>` con `showModal()` ya resuelve lo difícil de un modal accesible: deja inerte el resto de la página, cierra con Escape, pone el foco en el primer control y lo devuelve al cerrar. Escribirlo a mano o con una librería es más código y más riesgo.
- El color de un equipo es un dato, no un estilo de la marca, así que no puede ser un token. Calcular el color del texto garantiza que el código se lea con cualquier color.
- Una sola `Alert` evita que cada pantalla arme su propio mensaje con colores sueltos.

**Consecuencias.**

- El foco inicial del diálogo cae en "Cancelar", el primer botón: en una acción destructiva, la opción segura queda a mano.
- El fondo del diálogo (`::backdrop`) usa un negro translúcido escrito directo en el CSS, porque no hay token para eso.
- El color de cada equipo se espera como `#RRGGBB`. Cuando se diseñe el modelo de equipos (F1-19) hay que validar ese formato también en el servidor.
- `TeamBadge` es decorativo (`aria-hidden`): el nombre del equipo tiene que estar en el texto de al lado.
- Los mensajes de error de un campo no se anuncian solos al aparecer. Cómo avisar de los errores de un formulario completo se decide con el primer formulario real (F1-09).
- La tarjeta de partido, la tabla de posiciones con la fila propia y el encabezado se construyen sobre estos componentes en sus propias tareas.

<a id="dt-23"></a>

### DT-23 · Configuración de ASP.NET Core Identity

**Contexto.** F1-08 pide guardar usuarios con ASP.NET Core Identity: correo único, nombre de usuario único sin distinguir mayúsculas y de 3 a 20 caracteres (letras, números y guion bajo), contraseña de al menos 8 caracteres con mayúscula, minúscula y símbolo, y bloqueo de 15 minutos tras 5 intentos fallidos. El registro, el inicio de sesión y la cookie llegan en tareas posteriores.

**Decisión.**

- **`ApplicationUser` hereda de `IdentityUser<Guid>` y vive en Infrastructure.** El dominio no depende de Identity; cuando necesite un usuario, lo referencia por su `Guid`.
- **`BatazoDbContext` hereda de `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.** Las tablas de Identity entran por migración, con la misma convención snake_case que el resto.
- **`AddIdentityCore` en lugar de `AddIdentity`.** Registra usuarios, roles, contraseñas y bloqueo, pero no la autenticación por cookie. La cookie se configuró después, en F1-09 con el registro (ver [DT-24](#dt-24)).
- **La regla del nombre de usuario está en el dominio** (`UsernameRules`), con pruebas unitarias. Un validador de Identity (`UsernameValidator`) la aplica al crear o editar un usuario, porque Identity no tiene opciones de longitud. Los caracteres permitidos son letras ASCII, números y guion bajo.
- **Correo único en dos capas:** `RequireUniqueEmail` en Identity y un índice único sobre el correo normalizado en la base de datos. La unicidad del nombre de usuario sin distinguir mayúsculas ya la da Identity: compara el nombre normalizado, que tiene índice único.
- **Contraseña y bloqueo** con las opciones de Identity: 8 caracteres, mayúscula, minúscula y símbolo, sin exigir número; 5 intentos y 15 minutos, también para usuarios nuevos.
- **La tabla de roles se crea ya**, aunque el rol de administrador global llega en F1-14.

**Por qué.**

- `Guid` evita identificadores secuenciales que se puedan adivinar o recorrer en una URL.
- Con `AddIdentityCore` no queda configurado un esquema de autenticación sin terminar: sin la cookie no hay nada que pueda autenticar ni redirigir por accidente.
- Poner la regla del nombre de usuario en el dominio permite probarla sin base de datos ni Identity, y deja un solo lugar que la define.
- La validación de Identity consulta antes de insertar; dos registros simultáneos con el mismo correo pasarían los dos. El índice único hace que la base de datos rechace el segundo.
- Crear la tabla de roles ahora evita una migración más adelante solo para agregarla.

**Consecuencias.**

- Las tablas se llaman `asp_net_users`, `asp_net_roles` y similares. Renombrarlas no aporta nada por ahora.
- Las columnas del nombre de usuario quedan con un máximo de 20 caracteres.
- Los mensajes de error de Identity vienen en inglés (por ejemplo, "Username 'x' is already taken."). Se tradujeron en F1-09, con el registro (ver [DT-24](#dt-24)).
- "Letras" significa letras sin tilde ni ñ. Si se quieren permitir, hay que cambiar `UsernameRules` y su prueba.
- El bloqueo solo actúa cuando exista el inicio de sesión (F1-10), que es el que cuenta los intentos fallidos.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-24"></a>

### DT-24 · Registro de usuario y convención de formularios

**Contexto.** F1-09 pide un registro abierto con correo, nombre de usuario, contraseña y confirmación, con errores por campo validados también en el servidor (incluido el nombre de usuario ya tomado), y que al registrarse la sesión quede iniciada. Es el primer endpoint real y el primer formulario, así que fija el patrón de los siguientes.

**Decisión.**

- **Contrato.** `POST /api/auth/register` en un `AuthController`, donde F1-10 agregará el inicio y el cierre de sesión. La entrada es `RegisterRequest` (`email`, `username`, `password`, `confirmPassword`). Si sale bien responde **204 sin cuerpo**: la cookie es el resultado. Si falla responde **400 con `errors` por campo**, incluidos el correo y el nombre ya tomados (no 409, porque el criterio pide el error en su campo).
- **El DTO valida la forma** (obligatorios, formato de correo, máximos de 256 y 128 caracteres, contraseñas iguales). La política de contraseña y la regla del nombre de usuario las aplica Identity, para no repetirlas en el backend.
- **Errores de Identity por código.** `UserManager.CreateAsync` devuelve `IdentityError` con un `Code`. El controlador asigna cada código a su campo con `nameof(IdentityErrorDescriber.X)`. Un código desconocido va a la clave vacía, que el formulario muestra como error general.
- **Mensajes de Identity en español** con `SpanishIdentityErrorDescriber`, que hereda de `IdentityErrorDescriber` y conserva los códigos. Se traduce cada código que el controlador asigna a un campo; los demás se traducen en la historia que los use. Los mensajes no repiten lo que escribió el usuario.
- **Una sola validación del nombre de usuario.** `AllowedUserNameCharacters` queda vacío, así Identity se salta su propia revisión de caracteres y solo `UsernameValidator` (que aplica `UsernameRules`) valida el formato. Se borró `UsernameRules.AllowedCharacters`, que quedó sin uso.
- **La cookie se configura en Api, no en Infrastructure:** `AddSignInManager` sobre un `IdentityBuilder` creado en `Program.cs`, `AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies()` y `UseAuthentication` antes de `UseAuthorization`.
- **Atributos de la cookie explícitos:** HttpOnly, SameSite Lax, 14 días que se renuevan con el uso, y `Secure` siempre fuera de desarrollo (`SameAsRequest` en desarrollo). Al registrarse, `SignInAsync(user, isPersistent: true)`.
- **Frontend.** `apiFetchNoContent` para respuestas 204 y `getFieldErrors` para convertir los `errors` de un 400 en un texto por campo. Las mutaciones de TanStack Query no reintentan (`retry ?? 0` por defecto), y así se deja. La página `/registro` sigue el brand book: tarjeta de 400 px como máximo, logotipo horizontal de 40 px con `space-12` de aire y titular `display`. Al terminar muestra "Tu cuenta está lista" en vez de redirigir, de forma provisional hasta F1-12.
- **Convención para todos los formularios** (`useFormValidation`, en `web/src/lib`):
  - Un campo muestra su error del navegador cuando el usuario lo deja con algo escrito, o al enviar.
  - Desde entonces se valida en cada tecla: el error desaparece apenas se corrige y vuelve si se rompe.
  - Un error del servidor queda hasta que se edita ese campo.
  - Al enviar con errores, el foco va al primer campo inválido. Los errores generales (clave vacía, 429, 5xx) van en un `Alert` de peligro.
  - El navegador usa una copia de las reglas de formato de la API (`web/src/auth/accountRules.ts`) con un comentario que apunta al origen. El servidor sigue siendo la autoridad. Sin biblioteca de formularios.

**Por qué.**

- Con 204 el cliente no recibe datos que todavía no necesita; los del usuario actual llegan con su propio endpoint en F1-10, sin adelantar su forma.
- Asignar los errores por código, y no por texto, sigue funcionando aunque cambie la redacción. Con `nameof`, un código mal escrito no compila.
- El describer es el punto de extensión que Identity prevé para los mensajes: quedan en un solo lugar y fuera del controlador.
- Infrastructure no referencia ASP.NET Core, y la cookie es HTTP. `AddSignInManager` además registra `ISecurityStampValidator`, que la cookie de Identity usa en cada petición autenticada; registrar `SignInManager` a mano lo dejaría afuera.
- Los atributos coinciden con los valores por defecto, pero escritos quedan visibles y no dependen de una versión. Con `Secure` siempre en producción, la cookie sale protegida aunque falle la lectura de `X-Forwarded-Proto` detrás de Render. Se comprobó con la imagen de producción en Docker.
- Validar desde la primera tecla interrumpe mientras se escribe; esperar al envío obliga a adivinar qué falló. Al salir del campo es el punto medio.
- Con `aria-describedby`, el lector de pantalla lee la etiqueta y el error del campo enfocado; con cuatro campos no hace falta un resumen de errores.

**Consecuencias.**

- **Orden de validación de Identity.** `CreateAsync` valida la contraseña primero y, si falla, no valida el usuario. Un nombre tomado con una contraseña débil se informa en el segundo intento. Se acepta; la validación en el navegador hace que casi no pase.
- **Enumeración de correos.** "Ese correo ya está registrado" confirma que un correo tiene cuenta. Se acepta para una app privada entre amigos: evitarlo del todo exige confirmar el correo por email. La limitación de solicitudes lo reducirá cuando llegue.
- **Registros simultáneos.** Si dos personas registran el mismo nombre o correo al mismo tiempo, el índice único rechaza el segundo, pero la respuesta es 500 en vez de 400. Queda pendiente; es poco probable.
- **Claves de Data Protection.** Hasta F1-10 viven dentro del contenedor, así que cada despliegue en Render invalida las cookies. Se acepta porque todavía no hay usuarios reales.
- **Reglas en dos lugares.** Cambiar el formato del correo, del nombre o la política de contraseña obliga a cambiar la API y `accountRules.ts`.
- **CSRF.** El POST de registro no tiene token antifalsificación hasta F1-11. Con SameSite Lax, el riesgo mientras tanto es bajo.
- `UsernameValidator` pasó a ser público para que la API conozca su código de error.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-25"></a>

### DT-25 · Inicio, cierre de sesión y claves de Data Protection

**Contexto.** F1-09 dejó configurada la cookie de Identity, pero todavía faltaba iniciar y cerrar sesión, consultar el usuario actual, evitar que la cookie redirija a `/Account/Login` en una API y guardar las claves de Data Protection fuera del contenedor efímero de Render para que las sesiones, los tokens antiforgery y los enlaces de restablecimiento sobrevivan a reinicios y despliegues.

**Decisión.**

- **Claves de Data Protection en PostgreSQL.** `BatazoDbContext` implementa `IDataProtectionKeyContext` (`data_protection_keys`, migración `AddDataProtectionKeys`). En `AddInfrastructure` se registra `AddDataProtection().SetApplicationName("Batazo").PersistKeysToDbContext<BatazoDbContext>()`.
- **Respuestas 401 y 403 en lugar de redirección.** En `ConfigureApplicationCookie`, se modifican `options.Events.OnRedirectToLogin` (401) y `options.Events.OnRedirectToAccessDenied` (403) sin reemplazar `options.Events`, para conservar `OnValidatePrincipal` de Identity.
- **Endpoints en `AuthController`:**
  - `POST /api/auth/login` (`LoginRequest { email, password }`): busca por correo y usa `PasswordSignInAsync(..., isPersistent: true, lockoutOnFailure: true)`. Si tiene éxito devuelve **204**; si la cuenta está bloqueada devuelve **429** en ProblemDetails; si el correo no existe o la contraseña no coincide devuelve **400** con un único mensaje genérico bajo la clave vacía (`"Correo o contraseña incorrectos."`).
  - `POST /api/auth/logout`: sin `[Authorize]`, llama a `SignOutAsync()` y devuelve **204**.
  - `GET /api/auth/me`: con `[Authorize]`, devuelve `CurrentUserResponse(id, username, email)`, o **401** si la cookie corresponde a un usuario eliminado.
- **Pantalla `/login`:** reutiliza `useFormValidation`, `accountRules.ts` y los componentes base. Muestra un aviso provisional al iniciar sesión hasta F1-12, cuando la sesión real del frontend redirija a la ruta original o a `/`.

**Por qué.**

- El disco de un contenedor en Render es efímero. Guardar las claves en PostgreSQL con `SetApplicationName("Batazo")` evita que cada despliegue invalide todas las sesiones activas y los tokens emitidos.
- En una SPA, una redirección 302 hacia `/Account/Login` devolvería HTML con 200 al seguir el redirect en `fetch`. Responder 401 y 403 cumple [DT-16](#dt-16) y permite al frontend decidir la navegación.
- Devolver el mismo mensaje genérico ante correo inexistente o contraseña incorrecta evita enumerar cuentas en el inicio de sesión.
- Dejar `logout` sin `[Authorize]` hace idempotente cerrar sesión: si la cookie ya expiró, el estado final es el deseado y no se muestra un error falso de "tu sesión terminó".

**Consecuencias.**

- Las claves en `data_protection_keys` se almacenan en XML sin cifrado adicional en reposo (PostgreSQL en Neon ya cifra el almacenamiento y el transporte con `SSL Mode=VerifyFull`).
- `POST /api/auth/login` y `POST /api/auth/logout` quedan sin protección CSRF hasta F1-11 (`KAN-44`).
- `CurrentUserResponse` se ampliará con `isAdmin` cuando llegue el rol de administrador global en F1-14 (`KAN-47`).

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-26"></a>

### DT-26 · Infraestructura de pruebas de integración

**Contexto.** Las reglas de negocio puras se prueban en `Batazo.Domain.Tests`, pero las piezas de seguridad y persistencia de la fase 1 (cookies 401/403, CSRF, política Admin, vencimiento de tokens de restablecimiento, límite de solicitudes y restricciones de PostgreSQL) solo pueden verificarse de verdad ejecutando la aplicación completa contra PostgreSQL real. Se decidió adelantar `F2-01` (`KAN-77`) antes del resto de la etapa 1 para que estas comprobaciones corran automáticamente en cada PR.

**Decisión.**

- **Proyecto `tests/Batazo.Api.Tests`** en `Batazo.slnx`, con `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`), `Testcontainers.PostgreSql` con la imagen `postgres:18` (la misma versión mayor que desarrollo y producción) y `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`).
- **Un contenedor por colección (`ApiTestCollection`).** Se levanta PostgreSQL una vez y se aplican las migraciones al arrancar el host. Antes de cada prueba, `ResetDatabaseAsync` trunca con `RESTART IDENTITY CASCADE` todas las tablas del esquema `public` excepto `__EFMigrationsHistory` y `data_protection_keys`, y reinicia `FakeTimeProvider`.
- **`Program.cs` declara `public partial class Program;`** para exponer el punto de entrada a `WebApplicationFactory<Program>`.
- **Utilidades de autenticación (`AuthTestHelpers`)** para registrar, iniciar sesión y conservar cookies entre peticiones con `AllowAutoRedirect = false`.

**Por qué.**

- Probar contra PostgreSQL real detecta diferencias que SQLite o un proveedor en memoria ocultan (índices únicos, `timestamptz`, migraciones de Npgsql, `snake_case`).
- Compartir el contenedor por colección y truncar tablas entre pruebas mantiene el aislamiento en milisegundos sin pagar el costo de crear un contenedor por cada prueba ni agregar una librería externa de limpieza.
- Conservar `data_protection_keys` evita desincronizar el anillo de claves que Data Protection mantiene en memoria durante la vida del host de pruebas.
- Al entrar en `Batazo.slnx`, la CI existente (`dotnet test`) ejecuta las pruebas de integración automáticamente en GitHub Actions, donde Docker ya viene disponible.

**Consecuencias.**

- Correr `dotnet test` localmente requiere que el demonio de Docker esté encendido.
- Las pruebas de la colección `Api` corren de forma secuencial entre sí porque comparten el mismo contenedor PostgreSQL.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-27"></a>

### DT-27 · Protección CSRF con Antiforgery y encabezado

**Contexto.** La autenticación usa cookies enviadas automáticamente por el navegador (`SameSite=Lax`). F1-11 exige protección antifalsificación en todas las peticiones que modifican datos (incluido `POST /api/auth/register`) enviando el token en un encabezado HTTP.

**Decisión.**

- **ASP.NET Core Antiforgery en el servidor.** `AddAntiforgery` configura el encabezado `X-CSRF-TOKEN` y la cookie interna `HttpOnly`, `SameSite=Lax`, `Secure` siempre fuera de desarrollo.
- **Validación global por defecto.** Se registra `ValidateAntiforgeryFilter` como filtro global en `AddControllers` (en lugar de `AutoValidateAntiforgeryTokenAttribute`, que depende de servicios de MVC Views que `AddControllers` no registra). Cualquier método distinto de `GET`, `HEAD`, `OPTIONS` o `TRACE` requiere un token válido; si falta o es inválido, responde `400` en ProblemDetails con `code: "auth.invalid-csrf"` y `traceId`. Respeta `[IgnoreAntiforgeryToken]` para endpoints internos futuros.
- **Entrega del token por endpoint.** `GET /api/auth/csrf` (con `Cache-Control: no-store`) llama a `IAntiforgery.GetAndStoreTokens(HttpContext)` y devuelve `{ "token": "..." }`. No se usa una cookie legible desde JavaScript (`XSRF-TOKEN`).
- **Cliente HTTP en el frontend.** `web/src/api/csrf.ts` guarda el token en memoria (fusionando solicitudes simultáneas) y `apiFetch` / `apiFetchNoContent` lo inyectan automáticamente en `X-CSRF-TOKEN` en toda petición que modifica datos. Al iniciar sesión, registrarse o cerrar sesión se llama a `clearCsrfToken()` para renovar el token, porque ASP.NET Core vincula cada token antiforgery a la identidad actual del usuario.

**Por qué.**

- El filtro global evita olvidar `[ValidateAntiForgeryToken]` en controladores nuevos.
- Entregar el token mediante `GET /api/auth/csrf` y guardarlo en memoria mantiene `HttpOnly` en la cookie de antiforgery y evita leer `document.cookie`.
- Renovar el token al cambiar de identidad evita rechazos 400 tras el registro o el inicio de sesión cuando el cliente envía su primera mutación autenticada.

**Consecuencias.**

- Las herramientas externas (`curl`, pruebas de integración) deben pedir primero `GET /api/auth/csrf` con cookie jar y enviar el encabezado `X-CSRF-TOKEN` en cada `POST`/`PUT`/`PATCH`/`DELETE`.
- Las claves de Data Protection en PostgreSQL ([DT-25](#dt-25)) garantizan que los tokens antiforgery sigan siendo válidos tras un reinicio o despliegue.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-28"></a>

### DT-28 · Rol de administrador global y política Admin

**Contexto.** Batazo distingue entre el administrador global (quien gestiona equipos, competiciones, partidos públicos y resultados) y el administrador de cada quiniela. F1-14 exige crear el rol `Admin` en Identity, sembrar el primer administrador desde variables de entorno al arrancar y proteger los endpoints de administración con la política `"Admin"`.

**Decisión.**

- **Rol `Admin` (`Roles.Admin`) y política `"Admin"`.** En `Program.cs` se registra la política `"Admin"` mediante `RequireRole(Roles.Admin)`. Todos los controladores de administración global (empezando por `AdminController`) llevan `[Authorize(Policy = Roles.Admin)]`.
- **Siembra idempotente al arrancar (`AdminSeeder.SeedAdminAsync`).** Lee `AdminSeedOptions` (`SeedAdmin:Email`, `SeedAdmin:Username`, `SeedAdmin:Password`). Siempre asegura que exista el rol `Admin`. Si `SeedAdmin:Email` está configurado:
  - Si el usuario ya existe, conserva su nombre y contraseña y solo le asigna el rol `Admin` si aún no lo tiene.
  - Si no existe, exige `Username` y `Password`, crea la cuenta y le asigna el rol `Admin`.
- **Exposición al frontend.** `GET /api/auth/me` añade `isAdmin` calculado con `User.IsInRole(Roles.Admin)` (coincidiendo exactamente con los claims de la cookie que evalúa `[Authorize(Policy = "Admin")]`). `useIsGlobalAdmin` deja de ser provisional y lee `isAdmin` desde `useCurrentUser`.

**Por qué.**

- Permitir promover un correo existente evita obligar a crear una cuenta duplicada cuando el administrador ya se registró.
- Usar `User.IsInRole(Roles.Admin)` en `/me` garantiza que el enlace "Administración" solo aparezca cuando la cookie actual ya tiene el claim del rol, evitando desajustes entre UI y 403.

**Consecuencias.**

- Si un usuario ya tenía sesión iniciada cuando se le asignó el rol `Admin`, debe cerrar sesión y volver a entrar una vez para que su cookie incorpore el claim del rol.
- Las variables `SeedAdmin__*` pueden retirarse después de la siembra inicial sin impedir el arranque.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-29"></a>

### DT-29 · Envío de correos con MailKit y Mailpit

**Contexto.** El restablecimiento de contraseña por enlace (F1-16) necesita enviar correos desde el backend sin acoplar el código a un proveedor concreto, con un entorno local fácil de inspeccionar y sin exponer credenciales ni contenido sensible en logs ([DT-18](#dt-18)).

**Decisión.**

- **Abstracción en el dominio.** `IEmailSender` y `EmailMessage(To, Subject, HtmlBody, TextBody)` viven en `Batazo.Domain/Notifications/`, siguiendo [DT-05](#dt-05).
- **Implementación SMTP con MailKit.** `SmtpEmailSender` en `Batazo.Infrastructure/Email/` usa `MailKit` y `EmailOptions` (`ValidateDataAnnotations` y `ValidateOnStart`). En producción usa `SecureSocketOptions.StartTls` (puerto 587); en desarrollo `None` para Mailpit local.
- **Proveedor en producción configurable por entorno.** Los valores no secretos (`Host`, `Port`, `UseStartTls`, `FromName`) viven en `appsettings.Production.json` apuntando a Gmail SMTP (`smtp.gmail.com:587`), mientras que `Email__Username`, `Email__Password` (Contraseña de aplicación) y `Email__FromAddress` viven únicamente como variables de entorno en Render. Cambiar a Brevo u otro SMTP transaccional solo requiere cambiar esas variables sin modificar código.
- **Desarrollo local con Mailpit.** `compose.yaml` incluye el servicio `axllent/mailpit` (`127.0.0.1:1025` SMTP y `127.0.0.1:8025` interfaz web) y `appsettings.Development.json` apunta a él por defecto.
- **Datos sensibles en logs (actualización a [DT-18](#dt-18)).** Ante un error de envío, `SmtpEmailSender` solo registra el host, el puerto, el asunto y la excepción; nunca registra credenciales, cuerpos de correo (que contienen enlaces con tokens) ni direcciones completas de destinatarios.

**Por qué.**

- `MailKit` es la librería SMTP recomendada por Microsoft en .NET (en lugar del obsoleto `SmtpClient` del BCL).
- Se eligió Gmail SMTP con Contraseña de aplicación sobre Brevo para el despliegue inicial porque es un proyecto de portafolio con demos esporádicas y una cuenta gratuita de Brevo puede pausarse por inactividad prolongada; al mantener `IEmailSender` y SMTP estándar, migrar a Brevo o Resend sigue siendo un cambio de configuración.
- Mailpit permite probar correos completos en local sin enviar nada a internet.

**Consecuencias.**

- Las pruebas de integración sustituyen `IEmailSender` por `FakeEmailSender` en memoria para no depender de un servidor SMTP real.
- Si el servidor SMTP falla, `SmtpEmailSender` registra el error y relanza la excepción para que cada caso de uso decida cómo responder al cliente sin filtrar detalles internos.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-30"></a>

### DT-30 · Restablecimiento de contraseña por enlace

**Contexto.** F1-16 permite restablecer la contraseña mediante un enlace enviado por correo con un token de Identity que vence en 30 minutos y sirve una sola vez, respondiendo igual exista o no el correo, manteniendo válida la contraseña actual hasta completar el cambio y cerrando las demás sesiones al completarlo.

**Decisión.**

- **Token de Identity de 30 minutos.** Se registra `AddDefaultTokenProviders()` y `DataProtectionTokenProviderOptions.TokenLifespan = TimeSpan.FromMinutes(30)`. El token se codifica con `WebEncoders.Base64UrlEncode` para viajar seguro en la URL.
- **URL base desde configuración (`AppOptions.PublicBaseUrl`).** El enlace se construye con `App:PublicBaseUrl` (`ValidateOnStart`), nunca a partir del encabezado `Host` de la petición.
- **Endpoints en `AuthController`:**
  - `POST /api/auth/forgot-password`: siempre responde `204` exista o no la cuenta (y también si el envío SMTP falla, tras registrar el error sin datos sensibles).
  - `POST /api/auth/reset-password`: valida el token y aplica `UserManager.ResetPasswordAsync`. Al completarlo, Identity rota el `SecurityStamp`, lo que invalida el token (un solo uso) y las cookies de otras sesiones.
- **Validación inmediata de `SecurityStamp`.** `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero` para que las sesiones activas en otros dispositivos reciban `401` en su siguiente petición tras un restablecimiento.
- **Frontend:** pantallas `/olvide-contrasena` y `/restablecer-contrasena`, enlazadas desde `/login`.

**Por qué.**

- Usar `App:PublicBaseUrl` impide ataques de *Host Header Injection* que podrían redirigir enlaces de restablecimiento a un dominio controlado por un atacante.
- Por defecto, ASP.NET Core Identity solo revalida el `SecurityStamp` cada 30 minutos; bajar `ValidationInterval` a `TimeSpan.Zero` garantiza que el cierre de sesiones sea inmediato.

**Consecuencias.**

- Con `ValidationInterval = TimeSpan.Zero`, cada petición autenticada hace una consulta ligera a `asp_net_users` para verificar el `SecurityStamp`. En una app privada entre amigos este costo es despreciable frente a la garantía de seguridad inmediata.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-31"></a>

### DT-31 · Limitación de solicitudes por IP

**Contexto.** Los endpoints públicos de autenticación (login, registro, restablecimiento) y la futura unión a quinielas por código (`KAN-60`) son los puntos expuestos a fuerza bruta, abuso de correos o adivinación de códigos. F1-17 exige limitación nativa por IP respondiendo `429` con un mensaje claro.

**Decisión.**

- **Rate limiter nativo de ASP.NET Core** (`RateLimitPolicies.AddBatazoRateLimiting` y `UseRateLimiter()` después de `UseForwardedHeaders()`).
- **Particionado por IP remota** (`HttpContext.Connection.RemoteIpAddress`), que refleja la IP real del cliente detrás de Render gracias a `UseForwardedHeaders()` ([DT-15](#dt-15)).
- **Políticas de ventana fija (`QueueLimit = 0`):**
  - `auth-login`: 10 solicitudes / 1 minuto por IP (`POST /api/auth/login`).
  - `auth-register`: 5 solicitudes / 15 minutos por IP (`POST /api/auth/register`).
  - `auth-password-reset`: 5 solicitudes / 15 minutos por IP (`POST /api/auth/forgot-password` y `POST /api/auth/reset-password`).
  - `pool-join`: 10 solicitudes / 15 minutos por IP (lista para `KAN-60` en etapa 3).
- **Respuesta `429` uniforme.** `OnRejected` devuelve `application/problem+json` con `status: 429`, `code: "rate-limit.exceeded"`, `detail` en español, `traceId` y encabezado `Retry-After`.

**Por qué.**

- El middleware nativo no agrega dependencias externas ni requiere Redis para una sola instancia en Render.
- Usar ventanas fijas en memoria con límites por IP reduce fuerza bruta y envío masivo de correos sin entorpecer el uso normal de un grupo de amigos.

**Consecuencias.**

- Los contadores viven en memoria del proceso: se reinician en cada despliegue y solo aplican a una instancia única (suficiente para Render free tier).
- Si varios amigos comparten la misma red Wi-Fi (misma IP pública), comparten el cupo de esa IP; los límites elegidos (10 login/min, 5 registros/15 min) son holgados para un grupo pequeño.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-32"></a>

### DT-32 · Encabezados de seguridad HTTP, HSTS y CSP

**Contexto.** F1-18 exige endurecer las respuestas HTTP con HSTS, redirección a HTTPS, `X-Content-Type-Options`, `Referrer-Policy` y una `Content-Security-Policy` compatible con el build de Vite y las fuentes alojadas, además de corregir el aviso `"Failed to determine the https port"` que generaba el health check interno de Render.

**Decisión.**

- **HTTPS y HSTS fuera de desarrollo.** Se configura `AddHsts(MaxAge = 365 días)` y `AddHttpsRedirection(HttpsPort = 443)` fuera de `Development`. `UseHsts()` se ejecuta tras `UseForwardedHeaders()`, y `UseHttpsRedirection()` se envuelve en `UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/health"), ...)` para que el health check interno por HTTP de Render no redirija ni registre avisos.
- **Middleware `UseSecurityHeaders()`** (antes de `UseStaticFiles()`, para cubrir tanto archivos estáticos/HTML como la API):
  - `X-Content-Type-Options: nosniff`
  - `Referrer-Policy: strict-origin-when-cross-origin`
  - `X-Frame-Options: DENY`
  - `Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; style-src-attr 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'`

**Por qué.**

- Fijar `HttpsPort = 443` y excluir `/health` resuelve el aviso de puerto HTTPS sin desactivar la redirección para tráfico externo.
- El build de Vite y las fuentes locales (`Inter` y `Montserrat`) se sirven desde `'self'`, así que no hace falta abrir `script-src` ni dominios externos.
- `style-src-attr 'unsafe-inline'` permite atributos `style="..."` puntuales como el color dinámico del equipo en `TeamBadge` sin permitir bloques `<style>` ni scripts inline.

**Consecuencias.**

- Si en el futuro se agrega un recurso externo (por ejemplo escudos desde un CDN), habrá que ampliar explícitamente la directiva correspondiente en `SecurityHeadersMiddleware`.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-33"></a>

### DT-33 · Patrón Result/DomainError y modelo de competiciones

**Contexto.** F1-19 introduce las primeras reglas de negocio ricas del proyecto (equipos, competiciones, jornadas ordenadas, invariantes y transiciones de partidos). Hacía falta definir cómo informa el dominio sus errores de negocio sin usar excepciones como flujo normal ni añadir librerías externas, y cómo se traducen una sola vez a ProblemDetails ([DT-16](#dt-16)).

**Decisión.**

- **Patrón `Result` / `Result<T>` y `DomainError` propios en `Batazo.Domain/Common/`.** Cada error lleva `Code` estable en inglés (`module.reason`), `Message` en español y `DomainErrorType` (`Validation` -> 400, `Forbidden` -> 403, `NotFound` -> 404, `Conflict` -> 409). Sin FluentResults ni ErrorOr.
- **Catálogo por módulo.** `CompetitionErrors` centraliza los códigos y mensajes del módulo de competiciones.
- **Conversión única a ProblemDetails.** `DomainErrorExtensions.ToProblemResult(HttpContext)` en `Batazo.Api/Errors/` construye la respuesta `application/problem+json` con `status`, `detail`, `code` y `traceId`.
- **Modelo de dominio puro (`Batazo.Domain/Competitions/`):**
  - `Team`: código de 2 a 5 caracteres alfanuméricos ASCII en mayúsculas y color `#RRGGBB`.
  - `Competition`: secuencia única de `Matchday` (numeradas o especiales), colección `CompetitionTeam` con `TeamCode` denormalizado para que PostgreSQL garantice unicidad por competición.
  - `Match`: bandera inmutable `HasStarted` (un partido que ya inició nunca reabre edición de equipos ni borrado aunque se reprograme), transiciones explícitas y `uint Version` para concurrencia optimista.
  - `MatchdaySelector`: función pura reutilizable en administración (etapa 2) y quinielas (etapa 3).

**Por qué.**

- Un `Result` propio de ~50 líneas evita dependencias externas, hace explícitos los fallos en las firmas de los métodos y evita lanzar excepciones para casos esperados.
- Centralizar `ToProblemResult` garantiza que todos los controladores cumplan [DT-16](#dt-16) de la misma forma.

**Consecuencias.**

- Las reglas de validación de formato de entrada siguen en los DTO ([DT-17](#dt-17)); las invariantes y transiciones de estado viven en el dominio y se prueban sin base de datos en `Batazo.Domain.Tests`.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-34"></a>

### DT-34 · Esquema de competiciones, concurrencia con `xmin` y retiro de `pings`

**Contexto.** F1-20 persiste el modelo de equipos, competiciones, jornadas y partidos en PostgreSQL con integridad garantizada por la base de datos, concurrencia optimista en partidos y eliminación del ejemplo temporal `pings` de la fase 0.

**Decisión.**

- **Configuraciones separadas (`IEntityTypeConfiguration<T>`):** `TeamConfiguration`, `CompetitionConfiguration`, `CompetitionTeamConfiguration`, `MatchdayConfiguration` y `MatchConfiguration` en `Batazo.Infrastructure/Persistence/Configurations/`.
- **Integridad en PostgreSQL:**
  - `competition_teams`: clave compuesta `(competition_id, team_id)` e índice único `(competition_id, team_code)` para garantizar códigos únicos por competición a nivel de base.
  - `matchdays`: índice único `(competition_id, "order")`.
  - `matches`: índice `(competition_id, kickoff_at)`, restricciones `CHECK` (`home_team_id <> away_team_id` y goles no negativos) y `DeleteBehavior.Restrict` para evitar borrados en cascada accidentales de equipos o competiciones con partidos.
  - Índices únicos parciales `(external_provider, external_id) WHERE external_provider IS NOT NULL AND external_id IS NOT NULL` en `teams`, `competitions` y `matches`.
- **Concurrencia optimista con `xmin`:** `Match.Version` (`uint`) se configura con `IsRowVersion()`, que Npgsql mapea a la columna de sistema `xmin` de PostgreSQL sin agregar columnas adicionales ni lógica manual de incremento.
- **Eliminación del ejemplo de fase 0:** se eliminan `PingRecord`, `PingRecordConfiguration`, `PingsController`, sus DTO y la tabla `ping_records` mediante la migración `AddCompetitionsAndRemovePingRecords`.

**Por qué.**

- `xmin` lo mantiene PostgreSQL automáticamente en cada `UPDATE` y permite detectar ediciones concurrentes con `DbUpdateConcurrencyException`.
- Los índices únicos parciales permiten múltiples entidades manuales con `external_id = NULL` sin perder unicidad para las importadas desde proveedores externos en fase 3.

**Consecuencias.**

- Al editar `Team.Code` en el catálogo global (`KAN-54`), la aplicación debe sincronizar `competition_teams.team_code` en la misma transacción; si genera conflicto en alguna competición, PostgreSQL lo impide.
- La migración `AddCompetitionsAndRemovePingRecords` ejecuta `DROP TABLE ping_records` al arrancar en Neon.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-35"></a>

### DT-35 · Modelo de quinielas, códigos CSPRNG y detección de violaciones únicas

**Contexto.** F1-25 modela las quinielas privadas, sus reglas de puntaje fijas, sus miembros y la bitácora de salidas/expulsiones. Además, tanto la generación de códigos de invitación como las uniones y predicciones concurrentes requieren detectar conflictos de unicidad de PostgreSQL (`23505`) sin devolver `500`.

**Decisión.**

- **Entidades en `Batazo.Domain/Pools/`:** `Pool` (con `ScoringRules` como objeto de valor propio, por defecto 5-3-1 e inmutable tras crear la quiniela), `PoolMember` (clave compuesta `(pool_id, user_id)`), `PoolMembershipAudit` (registra `Left` o `Removed`, quién ejecutó la acción y cuándo) e `InviteCodeGenerator` (8 dígitos aleatorios generados con `RandomNumberGenerator.GetInt32`).
- **Persistencia en PostgreSQL (`AddPoolsAndMemberships`):** tablas `pools` (con restricción `CHECK` para `exact_points >= difference_points >= outcome_points >= 0` e índice único sobre `invite_code`), `pool_members` y `pool_membership_audits`.
- **Utilidad común `PostgresErrorHelper.IsUniqueViolation`:** inspecciona `DbUpdateException.InnerException` buscando `PostgresException` con `SqlState == "23505"` (y nombre de restricción opcional) para reintentar códigos de invitación o responder de forma idempotente/controlada ante envíos simultáneos.

**Por qué.**

- `RandomNumberGenerator` evita códigos predecibles y el índice único en `invite_code` garantiza ausencia de colisiones.
- Centralizar la detección de `23505` en `PostgresErrorHelper` resuelve de forma uniforme las condiciones de carrera en creación de quinielas, uniones simultáneas y envío concurrente de predicciones.

**Consecuencias.**

- Al expulsar o salir de una quiniela, la aplicación borra `PoolMember` (y las predicciones del usuario en esa quiniela) y registra la fila de auditoría en la misma transacción.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-36"></a>

### DT-36 · Autorización global por recurso en quinielas (`PoolAccessFilter`)

**Contexto.** F1-28 es la frontera de seguridad principal contra IDOR/BOLA: ningún endpoint de quiniela debe poder olvidar comprobar que el usuario autenticado es miembro de la quiniela concreta, un no miembro debe recibir `404` sin filtrar si la quiniela existe, y ser administrador global (`Roles.Admin`) no implica acceso a quinielas ajenas.

**Decisión.**

- **Filtro global fail-closed (`PoolAccessFilter : IAsyncActionFilter`):** registrado globalmente en `AddControllers` junto a `ValidateAntiforgeryFilter`.
- **Detección automática por parámetro de ruta `{poolId}`:** en cualquier acción cuya ruta incluya `{poolId}`, el filtro ejecuta una única consulta proyectada verificando existencia de la quiniela y membresía del usuario actual.
  - Si no existe o el usuario no es miembro (incluso si tiene `Roles.Admin`), corta la petición con `404 Not Found` (`code: "pool.not-found"`).
  - Si la acción o controlador lleva `[RequirePoolAdmin]` y `pool.AdminUserId != currentUserId`, responde `403 Forbidden` (`code: "pool.not-admin"`).
  - Si pasa, adjunta `PoolAccessContext` (`PoolId`, `CompetitionId`, `AdminUserId`, `CurrentUserId`, `IsPoolAdmin`) en `HttpContext.Items` accesible vía `HttpContext.GetPoolAccess()`.

**Por qué.**

- Al ser un filtro global activado por `{poolId}`, un desarrollador no puede olvidar proteger un endpoint nuevo de quiniela.
- Devolver `404` indistinguible para quinielas inexistentes y quinielas donde el usuario no es miembro evita enumeración de recursos (OWASP API1:2023 BOLA).
- Separar completamente `Roles.Admin` de `Pool.AdminUserId` garantiza el principio de mínimo privilegio.

**Consecuencias.**

- Todos los endpoints ligados a una quiniela concreta deben nombrar su parámetro de ruta `{poolId:guid}`.

[Volver arriba](#registro-de-decisiones-técnicas)

<a id="dt-37"></a>

### DT-37 · Bitácora transaccional de partidos y recálculo idempotente de puntos

**Contexto.** F1-35 a F1-39 requieren registrar cada cambio de marcador, estado o fecha de un partido junto con su origen (`Manual` o `Sync`) y responsable, y recalcular los puntos de todas las quinielas afectadas sin dejar estados intermedios inconsistentes.

**Decisión.**

- **Tabla `match_audit_logs` (`MatchAuditLog`):** almacena instantáneas `previous_*` y `new_*` (estado, marcadores y `kickoff_at`), `source` (`Manual` / `Sync`), `performed_by_user_id` (nulo en sincronización automática) y `occurred_at` UTC, con índice `(match_id, occurred_at)`.
- **Misma transacción:** cualquier cambio oficial de resultado, corrección de marcador o transición de estado actualiza el `Match` (con concurrencia optimista `xmin`), inserta la fila en `match_audit_logs` y recalcula desde cero las predicciones del partido en todas las quinielas dentro de la misma transacción de PostgreSQL.
- **Recálculo idempotente desde cero:** `ScoringCalculator` (función pura) evalúa cada predicción contra las `ScoringRules` de su quiniela; si el partido está `Finished`, guarda `Points` y `HitType`; en cualquier otro estado (`Suspended`, `Cancelled`, `Scheduled`, `InPlay`) los limpia a `null`.

**Por qué.**

- Recalcular desde cero en la misma transacción elimina deltas acumulativos frágiles y garantiza que corregir un resultado dos veces o re-ejecutar el recálculo produzca exactamente los mismos puntos.
- Guardar instantáneas antes/después en `match_audit_logs` da trazabilidad completa ante reclamos en una quiniela.

**Consecuencias.**

- Ningún cambio de marcador o estado puede ejecutarse fuera de una transacción que incluya auditoría y recálculo.

[Volver arriba](#registro-de-decisiones-técnicas)

---

<a id="dt-38"></a>

### DT-38 · Migraciones idempotentes en CI y despliegue controlado por Deploy Hook

**Contexto.** En la fase 1 las migraciones se ejecutaban al arrancar el contenedor en Render y Render desplegaba automáticamente tras cada push a `main`. En fase 2 (F2-06) buscamos garantizar que producción solo se actualice cuando toda la CI (`Backend`, `Frontend`, `Docs`, `Docker`) esté en verde y que las migraciones corran antes del arranque contra la conexión directa de Neon (sin `-pooler`).

**Decisión.**

- **Job `deploy` en `.github/workflows/ci.yml`:** se ejecuta solo en `push` a `main` tras pasar los 4 jobs de CI. Genera `migrations.sql` con `dotnet ef migrations script --idempotent` y lo aplica con `psql` usando el secreto `NEON_DIRECT_CONNECTION_STRING` (conexión directa sin pooler), luego dispara `RENDER_DEPLOY_HOOK_URL`.
- **Bandera `Database:ApplyMigrationsOnStartup`:** por defecto `true` (para desarrollo local, Testcontainers y transición sin caída); se configura en `false` en Render una vez activos los secretos de GitHub.

**Por qué.**

- Evita condiciones de carrera si escalan múltiples instancias y desacopla el arranque del contenedor de operaciones DDL sobre Neon.
- Al exigir el paso de las pruebas de integración y del build Docker antes de llamar al deploy hook, ningún cambio roto llega a producción.

**Consecuencias.**

- Requiere configurar `NEON_DIRECT_CONNECTION_STRING` y `RENDER_DEPLOY_HOOK_URL` en GitHub Secrets, desactivar Auto-Deploy en Render y establecer `Database__ApplyMigrationsOnStartup=false` en Render.

[Volver arriba](#registro-de-decisiones-técnicas)

---

<a id="dt-39"></a>

### DT-39 · Escudos en tabla separada, equipos híbridos en quinielas libres y tabla final congelada

**Contexto.** La fase 2 introdujo escudos de equipos (F2-08), quinielas libres con partidos propios (F2-09 y F2-10) y cierre/reapertura de quinielas (F2-12).

**Decisión.**

- **Escudos en `team_crests` + `teams.crest_etag`:** el binario (`bytea` <= 200 KB, validado por magic bytes PNG/JPEG/WebP) vive en una tabla 1:1 separada (`team_crests`) mientras `teams.crest_etag` guarda el hash SHA-256 corto para construir URLs con cache-busting (`/api/teams/{id}/crest?v=<etag>`) y soportar `304 Not Modified`.
- **Quinielas libres con equipos híbridos:** `Competition.IsCustom` aísla las competiciones privadas de las listas globales y `Team.OwnerCompetitionId` permite que el administrador de una quiniela libre reutilice equipos del catálogo global o cree equipos privados visibles únicamente en su quiniela.
- **Tabla final congelada (`pool_final_standings`):** al finalizar una quiniela, se persiste una instantánea ordenada de la tabla en una transacción junto con `Pool.FinalizedAt`; las correcciones posteriores de partidos no alteran el podio congelado y reabrirla borra la instantánea para volver al cálculo en vivo.

**Por qué.**

- Separar `bytea` evita cargar cientos de kilobytes por fila en cada listado de equipos o partidos.
- Permitir equipos globales y propios da autonomía total al administrador de la quiniela libre sin contaminar el catálogo global.
- Congelar la tabla en `pool_final_standings` garantiza resultados inmutables al cerrar un torneo y permite deshacer el cierre sin pérdida de datos.

**Consecuencias.**

- Las consultas globales de equipos y competiciones deben filtrar siempre `OwnerCompetitionId == null` y `!IsCustom`.
- Todo endpoint de escritura sobre una quiniela rechaza peticiones con `409 pool.finalized` mientras `FinalizedAt != null`.

[Volver arriba](#registro-de-decisiones-técnicas)

---

<a id="english"></a>

## English

This document records the technical decisions in Batazo that have already been made and applied, along with the reasons behind them. It explains why the project is built this way and makes it easier to revisit a decision if circumstances change.

Only current decisions are included. Anything still in planning is added once it is implemented. When a decision changes, its entry is updated and notes what replaced it.

Every entry follows the same format: context, decision, rationale and consequences.

| ID | Decision | Date |
| --- | --- | --- |
| [TD-01](#td-01) | Core stack | Oct 16, 2026 |
| [TD-02](#td-02) | Development environment | Oct 16, 2026 |
| [TD-03](#td-03) | Work management with Jira Kanban | Oct 16, 2026 |
| [TD-04](#td-04) | Git workflow and `main` protection | Oct 17, 2026 |
| [TD-05](#td-05) | .NET solution structure | Oct 17, 2026 |
| [TD-06](#td-06) | Persistence with EF Core and PostgreSQL | Oct 18, 2026 |
| [TD-07](#td-07) | Configuration and secrets | Oct 18, 2026 |
| [TD-08](#td-08) | Backend build and code quality | Oct 17, 2026 |
| [TD-09](#td-09) | API conventions | Oct 18, 2026 |
| [TD-10](#td-10) | Frontend tooling | Oct 18, 2026 |
| [TD-11](#td-11) | Serving the frontend from ASP.NET Core | Oct 19, 2026 |
| [TD-12](#td-12) | Application Docker image | Oct 19, 2026 |
| [TD-13](#td-13) | Continuous integration with GitHub Actions | Oct 19, 2026 |
| [TD-14](#td-14) | Production database on Neon | Oct 19, 2026 |
| [TD-15](#td-15) | Deployment on Render | Oct 19, 2026 |
| [TD-16](#td-16) | API error contract | Oct 21, 2026 |
| [TD-17](#td-17) | Input validation | Oct 21, 2026 |
| [TD-18](#td-18) | Logging and typed configuration | Oct 21, 2026 |
| [TD-19](#td-19) | Injectable clock | Oct 21, 2026 |
| [TD-20](#td-20) | Frontend foundation | Oct 24, 2026 |
| [TD-21](#td-21) | Visual identity: tokens, fonts and brand assets | Nov 5, 2026 |
| [TD-22](#td-22) | Base UI components | Nov 6, 2026 |
| [TD-23](#td-23) | ASP.NET Core Identity configuration | Nov 6, 2026 |
| [TD-24](#td-24) | User sign-up and form conventions | Nov 15, 2026 |
| [TD-25](#td-25) | Sign-in, sign-out and Data Protection keys | Dec 5, 2026 |
| [TD-26](#td-26) | Integration test infrastructure | Dec 5, 2026 |
| [TD-27](#td-27) | CSRF protection with Antiforgery and request header | Dec 5, 2026 |
| [TD-28](#td-28) | Global administrator role and Admin policy | Dec 5, 2026 |
| [TD-29](#td-29) | Email delivery with MailKit and Mailpit | Dec 5, 2026 |
| [TD-30](#td-30) | Password reset by link | Dec 5, 2026 |
| [TD-31](#td-31) | Per-IP rate limiting | Dec 5, 2026 |
| [TD-32](#td-32) | HTTP security headers, HSTS and CSP | Dec 5, 2026 |
| [TD-33](#td-33) | Result/DomainError pattern and competitions domain model | Dec 5, 2026 |
| [TD-34](#td-34) | Competitions schema, xmin optimistic concurrency and pings removal | Dec 5, 2026 |
| [TD-35](#td-35) | Pools model, CSPRNG invite codes and unique violation helper | Dec 6, 2026 |
| [TD-36](#td-36) | Global per-pool resource authorization (`PoolAccessFilter`) | Dec 6, 2026 |
| [TD-37](#td-37) | Transactional match audit log and idempotent scoring recalculation | Dec 13, 2026 |
| [TD-38](#td-38) | Idempotent pipeline migrations and Deploy Hook gated releases | Dec 13, 2026 |
| [TD-39](#td-39) | Separate crest storage, hybrid teams in free pools, and frozen final standings | Dec 13, 2026 |

<a id="td-01"></a>

### TD-01 · Core stack

**Context.** Batazo is a prediction pool app for a group of friends and also a backend portfolio project. The stack had to be in demand in the Costa Rican job market, build on previous experience and run on free infrastructure.

**Decision.**

- Backend on **.NET 10** (LTS) with a controller-based **ASP.NET Core Web API**.
- Persistence with **Entity Framework Core** and **PostgreSQL** (Npgsql provider).
- Frontend in **React with TypeScript**, built with **Vite**.
- A **layered monolith**: the API also serves the React build, so everything ships as a single application.

**Rationale.**

- .NET 10 is supported until November 2028; .NET 8 and 9 lose support in November 2026.
- Controllers are the most common style in enterprise projects and job interviews.
- PostgreSQL has permanent free hosting tiers, and what is learned with EF Core and SQL carries over to SQL Server.
- Serving the frontend from the same app avoids CORS configuration and allows secure same-domain cookies.

**Consequences.** One service to deploy and maintain. Microservices, CQRS and MediatR are deliberately left out, since at this size they add layers without real benefit.

<a id="td-02"></a>

### TD-02 · Development environment

**Context.** The environment must be reproducible so anyone can clone the repository and run it by following a guide.

**Decision.**

- Development on **Ubuntu 24.04** with **VS Code** and a fixed set of extensions.
- **.NET 10 SDK** from Ubuntu's official repository, plus the `dotnet-ef` tool.
- **Node.js 24 LTS** installed with **nvm**, not with the system package manager.
- **Local PostgreSQL inside Docker**, never installed on the host.
- **Postman** to test the API.

Installation details are in [`entorno-de-desarrollo.md`](entorno-de-desarrollo.md) (Spanish).

**Rationale.**

- Microsoft no longer publishes .NET packages for Ubuntu 24.04 in its own repository; Ubuntu's is the recommended path.
- nvm installs Node per user, without `sudo`, and switches versions with one command.
- PostgreSQL in Docker matches the production major version and can be wiped and recreated without touching the host.

**Consequences.** Docker Engine is required, and the user must belong to the `docker` group, which is effectively root-level access. That is acceptable on a personal machine.

<a id="td-03"></a>

### TD-03 · Work management with Jira Kanban

**Context.** This is a personal project with no fixed deadlines, moving forward whenever time allows. Even so, the goal is to work the way a professional team would.

**Decision.**

- Jira with a **Kanban** board and no sprints. Statuses: To do, In progress, In review and Done.
- **Epics** for each module or technical area, **stories** for things a user can do or see, **tasks** for technical work.
- Every item has acceptance criteria and fits in one or two work sessions.
- Project phases are tracked with **labels** (`fase-0`, `fase-1`...).

**Rationale.**

- Scrum assumes dated sprints and a team; here it would only add ceremony.
- Small items with clear criteria force each piece of work to be complete and verifiable.
- Jira can track phases as versions, but that feature is not enabled in the space; labels serve the same filtering purpose.

**Consequences.** The full backlog lives in a separate document, and phases are loaded into Jira as they approach.

<a id="td-04"></a>

### TD-04 · Git workflow and `main` protection

**Context.** The goal is a clear, reviewable history connected to Jira, with no direct changes to the main branch.

**Decision.**

- **One branch per story or task**, named with the Jira key and a short description: `KAN-19-plantilla-pr`.
- **Conventional Commits** with the key at the end: `chore: add pull request template (KAN-19)`.
- A **pull request** when each item is done, using a template that asks for context, changes, acceptance criteria and how it was tested.
- **Regular merge** (merge commit), not squash or rebase.
- **`main` protected by a GitHub ruleset**: it only changes through pull requests and cannot be deleted or force-pushed. Required approvals are set to zero.
- **GitHub for Atlassian** connected with access to the `batazo` repository only, so Jira shows the branches, commits and pull requests for each item.

**Rationale.**

- The Jira key in branches and commits is what lets the integration link them automatically.
- A regular merge keeps every commit of the item and the exact point where it was integrated.
- Approvals are set to zero because GitHub does not allow approving your own pull request, and the project has a single developer.
- Granting access to only the needed repository follows the principle of least privilege.

**Consequences.** Every commit message must make sense on its own, since all of them end up in `main`. Since KAN-30, the ruleset also requires CI to pass before merging (see [TD-13](#td-13)).

<a id="td-05"></a>

### TD-05 · .NET solution structure

**Context.** Business rules (scoring, prediction locking) must be testable without a database or external services, and kept separate from HTTP and persistence concerns.

**Decision.** Three code projects and one test project. Every reference points toward the domain:

```
src/
  Batazo.Domain           (references no project)
  Batazo.Infrastructure   -> Domain
  Batazo.Api              -> Domain, Infrastructure
tests/
  Batazo.Domain.Tests     -> Domain
web/                      (React, outside the .NET solution)
```

- **Domain:** entities, value objects and business rules, plus the interfaces for what the system needs from the outside world, such as `IMatchResultProvider`. It does not reference EF Core, ASP.NET Core or external packages.
- **Infrastructure:** the `DbContext`, EF Core configurations, migrations, email sending and the implementations of the domain interfaces.
- **Api:** controllers, authentication, authorization, DTOs, input validation and the services that coordinate each use case. It is where dependency injection is wired up.
- **Domain.Tests:** domain unit tests with xUnit.

**Rationale.**

- A domain with no dependencies is tested in milliseconds and does not change when the database or the results provider changes.
- Interfaces live in the domain because whoever uses a contract should not depend on whoever implements it.
- A fourth **Application** project for use cases was ruled out. It would need the `DbContext`, so it would depend on EF Core or on interfaces over it that add no value at this size. If coordination grows too large inside the API, extracting it into a new project is a reasonable refactor.
- The integration test project is created in phase 2, when it is needed.

**Consequences.** Business logic must not drift into API controllers or services. Rule of thumb: if it is a business decision, it belongs in the domain; the API only coordinates.

<a id="td-06"></a>

### TD-06 · Persistence with EF Core and PostgreSQL

**Context.** TD-01 chose EF Core and PostgreSQL. The version, the schema conventions and how persistence is registered without the API depending on its details were still open.

**Decision.**

- **PostgreSQL 18** in every environment: the `postgres:18` image locally and the same major version in production.
- **EF Core 10 with Npgsql** and **`snake_case`** names through `UseSnakeCaseNamingConvention` (the `EFCore.NamingConventions` package). Classes stay in PascalCase in C#.
- Each entity is configured in its own **`IEntityTypeConfiguration<T>`** class, not inside the `DbContext`.
- Infrastructure exposes an **`AddInfrastructure`** method that receives the configuration and registers its options, the `DbContext` and its health check. The API only calls it.

**Rationale.**

- Using the same major version locally and in production avoids behavior differences between environments.
- PostgreSQL folds unquoted identifiers to lowercase. With `snake_case`, tables and columns can be queried in SQL without quotes (`ping_records.created_at`), the usual PostgreSQL convention.
- Configuring each entity separately keeps the `DbContext` small as the model grows.
- With `AddInfrastructure`, EF Core details stay inside Infrastructure and `Program.cs` does not need to know them.

**Consequences.** Migrations produce `snake_case` names, including the history table (`__EFMigrationsHistory` with `migration_id` and `product_version` columns). Changing the convention later would mean renaming the whole schema.

<a id="td-07"></a>

### TD-07 · Configuration and secrets

**Context.** The repository is public. The connection string and passwords cannot be committed, yet every environment needs them.

**Decision.**

- **Development:** the `ConnectionStrings:Batazo` connection string lives in **user-secrets**, outside the project folder.
- **Local Docker Compose:** PostgreSQL credentials come from an **untracked `.env`**. The repository only contains **`.env.example`** with sample values. Compose fails if `POSTGRES_PASSWORD` is missing, and the database port is only published on `127.0.0.1`.
- **Production:** service environment variables such as `ConnectionStrings__Batazo` and `ASPNETCORE_ENVIRONMENT`.
- The API **refuses to start** without a connection string: it is validated at startup through the Options pattern (see [TD-18](#td-18)), with a clear message, instead of failing later.

**Rationale.**

- User-secrets and `.env` keep secrets out of the repository without code changes: ASP.NET Core reads the same key from any configuration source.
- Environment variables are the standard way to configure containers and cloud services. The double underscore (`__`) is how .NET represents configuration sections (`:`) in environment variables.
- Failing at startup makes a configuration error obvious on the first deploy, not on the first request.

**Consequences.** Anyone who clones the repository must create their `.env` from `.env.example` and set up user-secrets, as described in the environment guide. User-secrets is not encrypted: it is a JSON file in the user's profile, meant for development only.

<a id="td-08"></a>

### TD-08 · Backend build and code quality

**Context.** The project is built on the development machine, in CI and inside Docker. All three builds must produce the same result, and problems should surface early.

**Decision.**

- **`global.json`** pins SDK `10.0.112` with `rollForward: latestFeature`.
- **`Directory.Build.props`** enables nullable reference types and **`TreatWarningsAsErrors`** for every project.
- **Central Package Management** (`Directory.Packages.props`): NuGet package versions are declared in one place.
- **`.editorconfig`** defines the style: UTF-8, LF line endings, indentation and C# conventions. `dotnet format --verify-no-changes` enforces it.
- The **migrations folder is marked as generated code** (`generated_code = true`), since EF Core creates those files with its own style and as UTF-8 with BOM.

**Rationale.**

- `latestFeature` accepts later patches and feature bands of SDK 10.0, but never one older than the pinned version. CI reads the same `global.json`.
- A warning is often a real bug. Treating it as an error keeps them from piling up.
- With centralized versions, every project uses the same version of each package, and upgrading means changing one line.
- Migrations are not written by a person, so applying style rules to them only creates noise.

**Consequences.** Any warning breaks the build. For example, using the obsolete `KnownNetworks` API in .NET 10 instead of `KnownIPNetworks` prevents compilation. Migrations are still reviewed in every PR because they change the database; they are only excluded from the style check.

<a id="td-09"></a>

### TD-09 · API conventions

**Context.** Before building real features, the API needed a fixed pattern for how it receives and returns data, reports errors and handles time, so that every endpoint follows the same rules.

**Decision.**

- Controllers with **`[ApiController]`** and **explicit DTOs** for requests and responses. EF Core entities never leave the API.
- **Format validation with attributes** on the DTOs (`[Required]`, `[MaxLength]`). `[ApiController]` returns 400 automatically when they fail. Details are in [TD-17](#td-17).
- **ProblemDetails** as the format for every HTTP error.
- **`TimeProvider`** registered as a singleton to get the current time, always in UTC. Details are in [TD-19](#td-19).
- **OpenAPI** is only published in development.
- **`/health`** with a health check that tests the database connection: 200 when it works, 503 when it does not.
- The **`api/pings`** endpoint and its table are **temporary**: they proved the full chain in phase 0 and are removed in phase 1.

**Rationale.**

- DTOs separate the HTTP contract from the data model. A database change does not break clients, and internal fields are never exposed by accident.
- ProblemDetails is a standard (RFC 9457), and ASP.NET Core produces it with no extra code.
- Asking `TimeProvider` for the time instead of calling `DateTime.UtcNow` directly lets tests control time. That is key to testing the exact moment predictions lock. Npgsql also only accepts zero-offset instants in `timestamptz` columns.
- Not publishing OpenAPI in production reduces what is exposed about the API.
- A health check that ignores the database would report everything as fine while the database is down.

**Consequences.** Every entity has to be mapped to its DTO. PostgreSQL stores instants with microsecond precision and .NET with 100-nanosecond precision, so a value read back from the database can differ in the last digit from the one held in memory; tests that compare instants must account for that. The common format for every error is defined in [TD-16](#td-16).

<a id="td-10"></a>

### TD-10 · Frontend tooling

**Context.** TD-01 chose React with TypeScript and Vite. Frontend code quality and how the frontend talks to the API during development were still open.

**Decision.**

- A project in **`web/`** created from Vite's official React with TypeScript template, with **TypeScript in strict mode**.
- **ESLint** with the template's configuration (TypeScript and React hooks rules), instead of Oxlint.
- **Prettier** for formatting, with `eslint-config-prettier` so ESLint does not apply formatting rules that clash with it. `format` and `format:check` scripts.
- **Vite proxy** in development: requests to `/api` are forwarded to the local API on port 5224.

**Rationale.**

- Strict mode catches at compile time errors that would otherwise show up in the browser.
- ESLint is the most mature option, has the plugin ecosystem the template relies on (`typescript-eslint` and the React hooks rules) and comes preconfigured. Oxlint is faster, but at this project size speed is not a problem.
- Keeping formatting (Prettier) apart from code quality (ESLint) prevents two tools from contradicting each other.
- With the proxy, the browser sees the frontend and the API on the same origin, just like in production. No CORS is needed, and the phase 1 cookies will behave the same in development.

**Consequences.** Development requires two processes, the API and the Vite dev server. CI runs lint, the format check and the build, which includes type checking.

<a id="td-11"></a>

### TD-11 · Serving the frontend from ASP.NET Core

**Context.** TD-01 established that the API serves the React build. It remained to decide how that build reaches the published app and how client routes coexist with API routes.

**Decision.**

- **`UseStaticFiles`** serves the files in `wwwroot`, instead of `MapStaticAssets`.
- An **`/api/{**path}`** route returns **404 with ProblemDetails** for any API route that does not exist.
- **`MapFallbackToFile("index.html")`** returns the frontend for client routes such as `/quinielas/5`.
- An MSBuild target, **`PublishFrontend`**, runs `npm ci` and `npm run build` on publish and adds `web/dist` to the output under `wwwroot`. It is turned off with `-p:BuildFrontend=false`. The build is never copied into the source `wwwroot` folder.

**Rationale.**

- `MapStaticAssets` works with the files it knows about when the .NET project is built. The Vite build is added later, on publish or inside Docker, so `UseStaticFiles`, which serves whatever is on disk, is a better fit.
- Without the `/api` fallback, a missing API route would return the React HTML with a 200, and the client could not tell it was an error.
- The `index.html` fallback lets React Router resolve routes in the browser. It does not match paths with an extension, so a missing file returns 404.
- With the target, `dotnet publish` produces the complete app in one command, and the repository holds no generated files.

**Consequences.** `dotnet publish` requires Node, unless `BuildFrontend=false` is set. Because of the fallback, an unsupported method on an existing route, such as `GET /api/pings`, returns 404 instead of 405.

<a id="td-12"></a>

### TD-12 · Application Docker image

**Context.** The app is deployed as a container. The image had to be small, secure and behave the same locally and on Render.

**Decision.**

- A **multi-stage Dockerfile**:
  - `frontend` (`node:24-slim`) builds React.
  - `backend` (`sdk:10.0`) restores in its own layer and publishes with `-p:BuildFrontend=false`.
  - `final` (`aspnet:10.0`) only contains the published output and the React build in `wwwroot`.
- The final image runs as the base image's **non-root user** (`USER $APP_UID`).
- The **`ENTRYPOINT`** maps the `PORT` variable to `ASPNETCORE_HTTP_PORTS`, defaulting to 8080, and uses `exec` so `dotnet` is the main process.
- **`.dockerignore`** excludes `.env`, `bin`, `obj`, `node_modules`, `web/dist`, `.git`, `tests` and `docs`.
- **Compose** includes an `app` service under the `app` profile, connected to the database over the internal network (`Host=db`).

**Rationale.**

- With several stages, the final image carries no Node, SDK or source code.
- Copying dependency files first takes advantage of the layer cache: if only code changes, packages are not downloaded again.
- `node:24-slim` uses glibc, like the environment where `package-lock.json` was generated. Alpine uses musl and can break native dependencies.
- Without root, a vulnerability in the app has very few permissions inside the container.
- Reading `PORT` at startup meets Render's requirement without the app knowing about Render. With `exec`, the app receives the shutdown signal and stops gracefully.
- Excluding `.env` from the build context keeps the database password out of every image layer.
- The Compose service documents a reproducible way to run the image against a real database.

**Consequences.** The image takes about 350 MB on disk. On startup, Npgsql logs that it cannot find `libgssapi_krb5.so.2`, the Kerberos library; it has no effect because authentication uses a password. After `docker compose up`, the app takes a few seconds to accept connections.

<a id="td-13"></a>

### TD-13 · Continuous integration with GitHub Actions

**Context.** Before CI, every check depended on running it by hand. An automatic, mandatory check was needed before integrating changes.

**Decision.**

- A workflow (`.github/workflows/ci.yml`) with two parallel jobs:
  - **Backend:** restore, Release build, tests and `dotnet format --verify-no-changes`. The SDK is installed from `global.json`.
  - **Frontend:** Node 24 with npm caching, `npm ci`, lint, `format:check` and build.
- It runs on **pushes to `main`** and on **every pull request**.
- Minimal permissions: **`contents: read`**.
- The `main` ruleset requires the **`Backend`** and **`Frontend`** checks, without requiring the branch to be up to date with `main`.

**Rationale.**

- Since `main` only changes through PRs, every push to a PR branch already triggers CI. Running it on every push as well would duplicate the work.
- The format checks were not in the minimum criteria, but they are cheap and keep the style from degrading.
- Requiring an up-to-date branch would force a sync every time `main` moves. For a one-person project that is friction without a clear benefit.
- The runner uses `ubuntu-latest` without pinning a version: tools are installed by their own actions and depend little on the base system.

**Consequences.** If GitHub Actions cannot run, nothing can be merged into `main`. This already happened when a billing lock on the account kept jobs from starting until it was resolved. Deployment also waits for CI (see [TD-15](#td-15)).

<a id="td-14"></a>

### TD-14 · Production database on Neon

**Context.** The app needs a PostgreSQL database that is always available, free and close to the service that uses it.

**Decision.**

- A **Neon** project in **AWS US East 1 (N. Virginia)**, with **PostgreSQL 18** and the `production` branch.
- A connection string in Npgsql format with **`SSL Mode=VerifyFull`** and **`Channel Binding=Require`**.
- A **single pooled connection string** (host with `-pooler`) for both the app and migrations.
- The string only exists in the Neon console and as a service environment variable.

**Rationale.**

- Virginia is offered by both Neon and Render and is the closest of their shared regions to Costa Rica. Keeping the app and the database in the same region avoids latency on every query.
- `VerifyFull` encrypts the connection and also checks that the certificate matches the server, which protects against impersonation. It is the format Neon recommends for .NET.
- Neon recommends direct connections for migrations because some tools do not work with PgBouncer in transaction mode. With Npgsql, EF Core's migration lock is a `LOCK TABLE` inside the transaction, which does work through the pooler. One secret is enough.

**Consequences.** The region cannot be changed without migrating the data. The free plan suspends compute when idle: the first query afterwards is slower (about 5.6 seconds in testing, including app startup). Compute usage needs watching, since the periodic health check queries the database. Once migrations move to the pipeline (F2-06), they can use the direct connection.

<a id="td-15"></a>

### TD-15 · Deployment on Render

**Context.** Phase 0 ends with the public app reading from and writing to the production database.

**Decision.**

- A **Docker web service** on Render, from the `main` branch, in the **Virginia (US East)** region, on the free plan.
- **Auto-deploy "After CI Checks Pass"**: Render deploys a `main` commit only after its CI passes.
- **`/health`** as the service health check.
- Environment variables: **`ConnectionStrings__Batazo`** and **`ASPNETCORE_ENVIRONMENT=Production`**.
- **Migrations on startup**: `ApplyMigrationsAsync`, in Infrastructure, applies them before serving requests. If they fail, the app does not start.
- **Forwarded headers** (`X-Forwarded-For` and `X-Forwarded-Proto`) as the first middleware, accepted from any source (`KnownIPNetworks` and `KnownProxies` cleared).

**Rationale.**

- Render builds the image from the repository's Dockerfile, so no separate image registry is needed.
- Waiting for CI guarantees that no commit that failed the checks reaches production.
- With the health check, a new version that does not respond never replaces the working one.
- Applying migrations on startup is the free-plan option, since the pre-deploy command is a paid feature. It is temporary: they move to the pipeline in F2-06.
- Render terminates HTTPS at its load balancer and forwards requests over HTTP. Without forwarded headers, the app would see the proxy's scheme and IP and would build URLs with `http://`. The proxy's addresses are not fixed and the container is only reachable through it, so headers are accepted from any source.

**Consequences.** The free plan puts the service to sleep after 15 minutes without traffic, and the first visit afterwards is slow. Render's health check reaches the container directly, without forwarded headers, and triggers the "Failed to determine the https port" warning; this is addressed in F1-18. If the new version fails its health check, for example because a migration failed, Render cancels the deploy and keeps the previous one, according to its documentation. This has not been tested on the free plan. If a migration is applied but the app fails afterwards, the previous version keeps running against the new schema.

<a id="td-16"></a>

### TD-16 · API error contract

**Context.** Controller errors were already ProblemDetails, but unhandled exceptions had no dedicated handler, error responses without a body (such as a 404 for a missing file) went out empty, and the meaning of each HTTP status code in Batazo was not defined.

**Decision.**

- **Every API error responds with ProblemDetails** (RFC 9457) and includes a `traceId`. `AddProblemDetails` registers the shared service used by controllers, `Results.Problem` and the error middleware.
- **Unhandled exceptions:** outside development, `UseExceptionHandler` returns a generic 500 and the details go to the logs. Development uses the developer exception page.
- **Errors without a body:** `UseStatusCodePages` turns them into ProblemDetails.
- **Meaning of each status code:**

| Code | When it is used | Produced by |
| --- | --- | --- |
| 400 Bad Request | The request is malformed (a required field is empty, a value is out of range) or breaks a business rule about the submitted data | DTO validation, with per-field `errors`; or the domain, with a `code` |
| 401 Unauthorized | There is no session, or it expired | Authentication |
| 403 Forbidden | The user is signed in but lacks permission for that action on a resource they can see (for example, a member who does not manage the pool tries to remove someone) | Authorization |
| 404 Not Found | The resource does not exist, **or the user is not a member of the pool** it belongs to | Controllers and authorization |
| 409 Conflict | The operation clashes with the current state: a duplicate unique value (username), a prediction on a match that has already locked, joining a pool the user already belongs to | The domain, with a `code` |
| 429 Too Many Requests | The request limit was exceeded | Rate limiter |
| 500 Internal Server Error | An unexpected failure: the database is down, a programming error | Global handler |

- **Business errors with their own code:** besides the HTTP status, they carry a stable `code` field, in English since it is an identifier, formatted as `module.reason`, lowercase with hyphens (`prediction.closed`, `user.username-taken`). The catalog grows with each story; how the domain reports these errors is decided with the first business rule.
- **Deliberate exception:** `/health` responds with plain text (`Healthy` or `Unhealthy`), since it is consumed by the hosting platform, not by API clients.

**Rationale.**

- A single format lets the frontend handle any error with the same code.
- A `traceId` on every response links an error a user sees to its log entry.
- Production never exposes stack traces, internal messages or SQL: they reveal how the system is built and the client cannot act on them.
- Returning 404 to non-members avoids confirming that a pool exists.
- The HTTP status says what kind of problem occurred, not which one. The `code` field lets the frontend and tests tell specific errors apart without relying on message text.

**Consequences.**

- A missing static file also responds with JSON ProblemDetails.
- Production logs include each request's `traceId`, so an error reported by a user can be found from it; see [TD-18](#td-18).
- Validation messages are written in Spanish on each DTO; see [TD-17](#td-17).

<a id="td-17"></a>

### TD-17 · Input validation

**Context.** Attribute validation already worked, but messages came out in English, `errors` keys used the C# property name (`Message`) instead of the JSON name (`message`), and malformed JSON returned messages with internal class names, text positions and the controller parameter name.

**Decision.**

- **Format in DTOs, business rules in the domain.** Native `System.ComponentModel.DataAnnotations` attributes check the shape of the data (required, length, range, format). Anything that depends on system state, such as whether a prediction is still open, belongs in the domain. No FluentValidation.
- **Every attribute carries a Spanish `ErrorMessage`**, since the frontend shows that text as-is next to the field. Messages use the attribute's placeholders instead of repeating values (`{1}` for the length in `MaxLength`).
- **Input DTOs are records with `init` properties**, with attributes on each property. Output DTOs, which are not validated, can be positional records.
- **`errors` keys use the JSON name**, through `SystemTextJsonValidationMetadataProvider`.
- **No implicit `[Required]`** (`SuppressImplicitRequiredAttributeForNonNullableReferenceTypes`): every required field carries an explicit `[Required]`.
- **JSON read errors expose no details** (`AllowInputFormatterExceptionMessages = false`), and an empty body has a Spanish message.
- **Language:** identifiers (`errors` keys, business error `code` values, names in code) are in English; user-facing text is in Spanish.

**Rationale.**

- The app is Spanish only, so having the API send the final text is simpler than keeping a separate dictionary in the frontend.
- In a positional record, attributes land on the constructor parameter rather than the property, and `SystemTextJsonValidationMetadataProvider` does not rename them. With properties, the key matches the JSON and the frontend can highlight the right field.
- The implicit `[Required]` for non-nullable types produces English messages and errors about the controller parameter. Making it explicit keeps every rule visible in the DTO.
- System.Text.Json messages reveal how the API is built without helping the client.

**Consequences.**

- Required text properties are declared with `= string.Empty` to satisfy nullability; `[Required]` still rejects empty text. The C# `required` modifier is not used, because System.Text.Json enforces it while reading the JSON and the error would arrive as a format error, without the Spanish message.
- Malformed JSON or a wrong type responds with the generic text `The input was not valid.`, in English. It cannot be configured without replacing the validation response factory, and the frontend never triggers it, so it is accepted.

<a id="td-18"></a>

### TD-18 · Logging and typed configuration

**Context.** Logs used the default text format without the request's `traceId`, every successful query was logged, and a single database exception produced three error entries. Configuration was read through loose strings (`GetConnectionString("Batazo")`) and a manual check.

**Decision.**

- **Native `ILogger`, no Serilog.** In production, **JSON** output (`appsettings.Production.json`) with each request's scopes (`TraceId`, `SpanId`, `RequestPath`, `ActionName`) and UTC timestamps in ISO 8601 format. Development keeps the text format, which is easier to read in a terminal.
- **Production levels:** `Default: Information` and `Microsoft.AspNetCore: Warning` are inherited; on top of that, `Microsoft.EntityFrameworkCore.Database.Command: Warning` (only failing commands, with their SQL) and `Microsoft.EntityFrameworkCore.Query: None` (it repeated the same trace as the global handler). Development logs all SQL.
- **Sensitive data:** passwords, tokens, cookies and connection strings are never logged. Specifically:
  - `EnableSensitiveDataLogging` is never turned on, so SQL parameters show up as `?`.
  - `UseHttpLogging` is not used with bodies or headers.
  - Authentication DTOs and whole configuration sections are never passed to a log.
  - The developer exception page, which shows headers and cookies, only exists in `Development`.
- **Configuration through the Options pattern:** each group of settings is a class bound to its section with `Bind`, validated with attributes (`ValidateDataAnnotations`) and checked at startup (`ValidateOnStart`). Each project registers its own options. The first one is `ConnectionStringsOptions`, in Infrastructure. These validation messages are in English, since they are read by whoever deploys the app, not by users.

**Rationale.**

- In JSON, each entry is an object with fields a tool can filter, for example every error for a given `traceId`.
- With the `TraceId` in the logs, the one returned with each error response leads straight to its trace.
- Logging every successful query adds volume without value. With the new levels, a database exception leaves two entries: the failing SQL and the full trace.
- With Options, configuration is typed, validated with the same attributes as DTOs, and an incomplete configuration prevents startup instead of failing on the first request.

**Consequences.**

- Infrastructure depends on `Microsoft.Extensions.Options.ConfigurationExtensions` and `Microsoft.Extensions.Options.DataAnnotations`.
- EF Core's query design warnings (the `Query` category) are not visible in production; they show up in development, where queries are written.
- The database password was confirmed absent from the logs. The sensitive data rule is reviewed again when Identity (F1-08) and email sending (F1-15) are added.
- While migrations run on startup, the migration is the first to request the connection string, so an invalid configuration error surfaces from there.

<a id="td-19"></a>

### TD-19 · Injectable clock

**Context.** The most delicate domain rule is prediction locking: predictions lock exactly at kickoff, and that comparison must be tested at the exact boundary. If code reads the system clock, a test cannot pin the instant.

**Decision.**

- **.NET's `TimeProvider`**, registered as `TimeProvider.System`. Code that needs the current time asks for it with `GetUtcNow()`. No custom abstraction such as `IClock` is created.
- **The system clock is banned by the compiler.** `Microsoft.CodeAnalysis.BannedApiAnalyzers`, applied to every project through `GlobalPackageReference`, reads `BannedSymbols.txt` and flags as an error (RS0030) any use of `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` and `DateTimeOffset.UtcNow`, tests included.
- **The domain receives the instant as a parameter** (`DateTimeOffset now`), not the `TimeProvider`. The layer coordinating the use case asks for the time and passes it in.
- **Tests:** domain tests use fixed instants (`kickoff`, `kickoff.AddTicks(-1)`). Integration tests (phase 2) will replace the registered `TimeProvider` with `FakeTimeProvider` when needed.

**Rationale.**

- `TimeProvider` has been part of .NET since version 8 and is designed to be replaced in tests, so a custom interface would add nothing.
- Checking by hand that nobody uses the system clock relies on memory; with the analyzer, the build fails in the editor, in CI and in Docker.
- With the instant as a parameter, every date-based rule is a pure function: the same instant always gives the same result, and the signature shows it depends on time.

**Consequences.**

- The `Dockerfile` copies `BannedSymbols.txt` along with the other root configuration files, since the build inside Docker needs it too.
- The analyzer is a build-only dependency; it is not part of the published app.
- Tests cannot use the system clock either: every date-based test declares its instant.
- The first rule applying this convention is prediction locking (F1-31).

<a id="td-20"></a>

### TD-20 · Frontend foundation

**Context.** The frontend was the Vite template with a temporary page that called the API with a plain `fetch` and showed the HTTP status code when something failed. Every phase 1 screen needs the same things: call the API, understand the errors from TD-16 and TD-17, separate public and protected routes, and show loading, error and empty states consistently.

**Decision.**

- **A single HTTP client** (`web/src/api/client.ts`), built on native `fetch` with no library. `apiFetch<T>` is the only way into the API: it adds `Content-Type: application/json` when there is a body and throws `ApiError` for any response outside 2xx. `ApiError` carries the protocol status (`response.status`) and the ProblemDetails, which is only read when the `Content-Type` is `application/problem+json`. A network failure surfaces as the original `fetch` error.
- **A `ProblemDetails` type with every field optional** and `errors` as `Record<string, string[]>`. The body is checked to be an object before it is used. Successful responses are cast to `T` without validation.
- **TanStack Query v5** for server state, with a single `QueryClient`. It does not retry 4xx errors; 5xx errors and network failures are retried up to 3 times. All other defaults are unchanged.
- **React Router v8 in data mode** (`createBrowserRouter`), without `loader`: data is fetched by TanStack Query. A root route with an `errorElement` shows `RouteErrorPage` if a page fails while rendering.
- **Protected routes behind a guard** (`ProtectedRoute`) that depends on `useSessionStatus`, with three states: `checking`, `authenticated` and `anonymous`. Until F1-12 the hook always returns `anonymous`. Without a session, the guard redirects to `/login` with `replace`.
- **State components:** `LoadingState` (`role="status"`), `ErrorState` (`role="alert"`, with an optional retry) and `EmptyState` (title, sentence and at most one action). `getErrorMessage` turns each error into a human-readable title and description. HTTP status codes, stack traces and the `title` generated by ASP.NET Core are never shown, and anything that is not an `ApiError` gets a generic message. 400 and 409 responses don't go through here: forms show the Spanish messages sent by the backend.
- **No custom styles for now.** The Vite template styles were removed; brand styles come with F1-06.

**Rationale.**

- With a single entry point, every error has the same shape, and what's still missing (the anti-forgery header in F1-12) gets added in one place. Plain `fetch` is enough for this.
- The protocol status always exists; the body doesn't. A 502 from the Vite proxy or from Render carries no ProblemDetails.
- Validating every successful response would require a library or one guard per type. The API is our own and lives in the same repository, and the risk stays in a single line.
- Retrying a 4xx doesn't change the outcome, and with the defaults it would delay the error by about 7 seconds.
- Data mode gives each route a controlled error screen and keeps the routes in an easy-to-read list. Loaders aren't used, to avoid having two places that fetch data.
- A hook with a fixed value avoids inventing the contract of an endpoint that doesn't exist yet, and avoids keeping the session in `localStorage`. F1-12 only changes the hook's body. The three states keep someone with a session from being sent to `/login` while it's being confirmed.
- The guard is a convenience for the user, not security: authorization is always decided by the server.
- The messages follow the design system's rule of never showing technical details. The 404 message doesn't say "doesn't exist" because TD-16 also uses 404 for non-members. A `TypeError` can be a network failure or a programming error, so it isn't presented as "no connection".

**Consequences.**

- `react-router-dom` isn't used, since v8 removed it: imports come from `react-router` and `react-router/dom`.
- `apiFetch` fails on responses without a body (204). That gets handled with the first endpoint that returns one.
- There are no automated frontend tests, as decided in the backlog; the guard and the messages are tested by hand.
- Mutations keep TanStack Query's default retries; they get reviewed with the first one.
- With the local API stopped, the Vite proxy returns 502, so in development that case arrives as an `ApiError`, not as a network failure.
- Until F1-06 the app uses the browser's default styles. The brand's SVG favicon is already in `web/public`.

<a id="td-21"></a>

### TD-21 · Visual identity: tokens, fonts and brand assets

**Context.** Batazo's design system defines the colors, typography, spacing and brand assets. It publishes `tokens.json` but no `tokens.css`, and asks for the repository's CSS to be a generated copy, never edited by hand, with no hex colors inside CSS Modules. Until now the app used the browser's default styles.

**Decision.**

- **Tokens generated by our own script.** `web/src/styles/tokens.json` is a copy of the design system's file. `npm run tokens` runs `web/scripts/build-tokens.js`, which generates `web/src/styles/tokens.css`, and then Prettier formats it. A plain value goes in `:root`; a value with `light` and `dark` goes in `:root` and in `@media (prefers-color-scheme: dark)`. Durations drop to `0ms` under `prefers-reduced-motion: reduce`. Typography becomes `--font-sans`, `--font-display` and one `--text-<style>` variable per style in the scale, meant for the `font` property. No Style Dictionary or other library.
- **Dark mode follows the operating system**, with no manual theme switcher for now.
- **A minimal `global.css`:** `box-sizing`, the `body` background, text and typography, the scale on `h1` to `h3`, underlined links and the brand focus ring on `:focus-visible`.
- **Fonts hosted in the repository:** Inter variable and Montserrat 800, as latin-subset `.woff2` files taken from the Fontsource 5.3.0 packages with `npm pack`, without installing them. Each comes with its license (`Inter-OFL.txt` and `Montserrat-OFL.txt`) and is declared in `fonts.css` with `font-display: swap`.
- **Brand assets from the official kit:** logos and symbols in `web/src/assets/brand/`, and favicons, the iOS icon and the share image in `web/public/`, with their tags in `index.html`.
- **Components use CSS Modules and only semantic tokens** (`--color-*`), never primitives or hex values. `ErrorState` follows the design system's Alert component, `EmptyState` paints the mono symbol with a CSS mask, and `LoadingState` shows a spinning ring that stops under reduced motion.

**Rationale.**

- With the script, "change the JSON and regenerate" doesn't depend on anyone, and at around 80 lines it can be understood in full; for a JSON this size a library adds nothing.
- The design system says to follow `prefers-color-scheme` by default, and a manual switcher isn't in F1-06's criteria.
- With semantic tokens, every component switches to dark mode without code of its own and keeps the contrast ratios the design system already calculated.
- Hosting the fonts avoids depending on Google in production, as the brand guide asks. The latin subset covers all of Spanish and keeps Inter at 48 KB. `npm pack` provides the `.woff2` files at a pinned version without adding a dependency.
- The CSS mask lets the symbol take the theme color without inlining the SVG, which would require a new plugin.

**Consequences.**

- To change a brand value, copy the new `tokens.json` from the design system and run `npm run tokens`. `tokens.css` is never edited by hand.
- `font-variant-numeric: tabular-nums` must be declared in the CSS Module after `font: var(--text-…)`, because the `font` property resets it.
- A character outside the latin subset falls back to the system font. Updating the fonts is manual: another `npm pack` with the new version.
- Differences from the design system previews: the error title uses `--text-label` (14 px) instead of 15 px, the button padding uses `--space-2` instead of 10 px, the empty state symbol uses `aria-hidden` instead of `role="img"`, and there are two license files instead of a single `OFL.txt`. The `LoadingState` indicator isn't defined in the design system.
- `ErrorState`'s retry button has its own styles until the `Button` component exists.
- `og:image` points to `https://batazo.onrender.com`; if the domain changes, it has to be updated.
- The 192 and 512 px icons (PWA, phase 4) are in the repository but don't reach the build, since nothing imports them.
- The brand SVGs are a reconstruction. The final artwork replaces them under the same file names.
- Pages don't have side margins yet; those come with the overall page structure.

<a id="td-22"></a>

### TD-22 · Base UI components

**Context.** F1-06 calls for a set of reusable components with the brand identity: a button with a loading state, a field with an error, a card, a table, an alert, a confirmation dialog and a team badge. The design system has previews for some of them (button, alert, standings table, match card) and only tokens for the rest.

**Decision.**

- **Our own components in `web/src/components/`, no library**, each with its CSS Module and only semantic tokens.
- **`Button` and `TextField` accept every prop of the native element** (`<button>` and `<input>`) and add their own: `variant` and `isLoading` on the button; `label` and `error` on the field. The button defaults to `type="button"` and is disabled while loading. The field generates its `id` with `useId`, links the label with `htmlFor` and the error with `aria-describedby`, and sets `aria-invalid`.
- **`Alert`** with four tones (success, error, warning and info), an icon, and `role="alert"` only for errors. `ErrorState` now uses `Alert` and `Button`.
- **`Card`** is a container with a border and no shadow, which can render as a `div`, `section`, `article` or `li`.
- **`Table`** wraps a real `<table>` with a `<caption>`. Rows are written by the caller; numeric cells are marked with `data-numeric`. The container scrolls horizontally on mobile and can be reached with the keyboard.
- **`ConfirmDialog`** uses the native `<dialog>` element with `showModal()`.
- **`TeamBadge`** draws a circle in the team's color with its code, and picks light or dark text based on the contrast calculated with the WCAG formula (`web/src/lib/color.ts`). If the color isn't a valid hex value, it falls back to neutral colors.

**Rationale.**

- Accepting native props avoids reinventing the API of a button or an input, and the rest of the code uses them just like the HTML elements.
- `<dialog>` with `showModal()` already handles the hard parts of an accessible modal: it makes the rest of the page inert, closes on Escape, focuses the first control and restores focus on close. Writing that by hand or adding a library means more code and more risk.
- A team's color is data, not a brand style, so it can't be a token. Calculating the text color guarantees the code is readable on any color.
- A single `Alert` keeps every screen from building its own message with ad hoc colors.

**Consequences.**

- The dialog's initial focus lands on "Cancelar", the first button: for a destructive action, the safe option is closest at hand.
- The dialog's backdrop (`::backdrop`) uses a translucent black written directly in the CSS, since there's no token for it.
- Each team's color is expected as `#RRGGBB`. When the team model is designed (F1-19), that format has to be validated on the server too.
- `TeamBadge` is decorative (`aria-hidden`): the team name has to be in the text next to it.
- A field's error messages aren't announced on their own when they appear. How to announce the errors of a whole form is decided with the first real form (F1-09).
- The match card, the standings table with the user's row, and the header are built on top of these components in their own tasks.

<a id="td-23"></a>

### TD-23 · ASP.NET Core Identity configuration

**Context.** F1-08 calls for storing users with ASP.NET Core Identity: unique email, a username that is unique regardless of case and 3 to 20 characters long (letters, digits and underscore), a password of at least 8 characters with an uppercase letter, a lowercase letter and a symbol, and a 15-minute lockout after 5 failed attempts. Sign-up, sign-in and the cookie come in later tasks.

**Decision.**

- **`ApplicationUser` inherits from `IdentityUser<Guid>` and lives in Infrastructure.** The domain doesn't depend on Identity; when it needs a user, it refers to it by its `Guid`.
- **`BatazoDbContext` inherits from `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>`.** The Identity tables come in through a migration, with the same snake_case convention as everything else.
- **`AddIdentityCore` instead of `AddIdentity`.** It registers users, roles, passwords and lockout, but not cookie authentication. The cookie was configured later, in F1-09 with sign-up (see [TD-24](#td-24)).
- **The username rule lives in the domain** (`UsernameRules`), with unit tests. An Identity validator (`UsernameValidator`) applies it when a user is created or updated, since Identity has no length options. Allowed characters are ASCII letters, digits and underscore.
- **Unique email in two layers:** `RequireUniqueEmail` in Identity and a unique index on the normalized email in the database. Case-insensitive username uniqueness already comes from Identity: it compares the normalized name, which has a unique index.
- **Password and lockout** use Identity's options: 8 characters, uppercase, lowercase and a symbol, without requiring a digit; 5 attempts and 15 minutes, including for new users.
- **The roles table is created now**, even though the global admin role arrives in F1-14.

**Rationale.**

- `Guid` avoids sequential IDs that can be guessed or walked through in a URL.
- With `AddIdentityCore` there's no half-configured authentication scheme: without the cookie, nothing can authenticate or redirect by accident.
- Keeping the username rule in the domain lets it be tested without a database or Identity, and leaves a single place that defines it.
- Identity's validation queries before inserting; two simultaneous sign-ups with the same email would both pass. The unique index makes the database reject the second one.
- Creating the roles table now avoids a later migration just to add it.

**Consequences.**

- The tables are named `asp_net_users`, `asp_net_roles` and so on. Renaming them adds nothing for now.
- The username columns are capped at 20 characters.
- Identity's error messages are in English (for example, "Username 'x' is already taken."). They were translated in F1-09, with sign-up (see [TD-24](#td-24)).
- "Letters" means letters without accents or ñ. Allowing them requires changing `UsernameRules` and its test.
- Lockout only takes effect once sign-in exists (F1-10), since that's what counts failed attempts.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-24"></a>

### TD-24 · User sign-up and form conventions

**Context.** F1-09 calls for open sign-up with email, username, password and confirmation, with per-field errors that are also validated on the server (including a username that is already taken), and for the user to be signed in after signing up. It is the first real endpoint and the first form, so it sets the pattern for the ones that follow.

**Decision.**

- **Contract.** `POST /api/auth/register` in an `AuthController`, where F1-10 will add sign-in and sign-out. The input is `RegisterRequest` (`email`, `username`, `password`, `confirmPassword`). On success it returns **204 with no body**: the cookie is the result. On failure it returns **400 with per-field `errors`**, including an email or username that is already taken (not 409, because the criterion asks for the error on its field).
- **The DTO validates shape** (required fields, email format, 256 and 128 character limits, matching passwords). The password policy and the username rule are applied by Identity, so they are not repeated in the backend.
- **Identity errors by code.** `UserManager.CreateAsync` returns `IdentityError` values with a `Code`. The controller maps each code to its field with `nameof(IdentityErrorDescriber.X)`. An unknown code goes under the empty key, which the form shows as a general error.
- **Identity messages in Spanish** through `SpanishIdentityErrorDescriber`, which inherits from `IdentityErrorDescriber` and keeps the codes. Every code the controller maps to a field is translated; the rest are translated in the story that uses them. Messages don't echo what the user typed.
- **A single username check.** `AllowedUserNameCharacters` is empty, so Identity skips its own character check and only `UsernameValidator` (which applies `UsernameRules`) validates the format. `UsernameRules.AllowedCharacters` was removed, since nothing used it anymore.
- **The cookie is configured in Api, not in Infrastructure:** `AddSignInManager` on an `IdentityBuilder` created in `Program.cs`, `AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies()`, and `UseAuthentication` before `UseAuthorization`.
- **Explicit cookie attributes:** HttpOnly, SameSite Lax, 14 days with sliding renewal, and `Secure` always outside development (`SameAsRequest` in development). After sign-up, `SignInAsync(user, isPersistent: true)`.
- **Frontend.** `apiFetchNoContent` for 204 responses and `getFieldErrors` to turn the `errors` of a 400 into one text per field. TanStack Query mutations don't retry (`retry ?? 0` by default), and that is kept. The `/registro` page follows the brand book: a card of at most 400 px, the 40 px horizontal logo with `space-12` around it, and a `display` heading. When done it shows "Tu cuenta está lista" instead of redirecting, as a stopgap until F1-12.
- **Convention for every form** (`useFormValidation`, in `web/src/lib`):
  - A field shows its browser-side error once the user leaves it with something typed, or on submit.
  - From then on it is checked on every keystroke: the error goes away as soon as it is fixed and comes back if it breaks.
  - A server error stays until that field is edited.
  - On a submit with errors, focus moves to the first invalid field. General errors (empty key, 429, 5xx) go in a danger `Alert`.
  - The browser uses a copy of the API's format rules (`web/src/auth/accountRules.ts`) with a comment pointing to the source. The server is still the authority. No form library.

**Rationale.**

- With 204 the client gets no data it doesn't need yet; the current user's data arrives through its own endpoint in F1-10, without fixing its shape early.
- Mapping errors by code rather than by text keeps working if the wording changes. With `nameof`, a misspelled code doesn't compile.
- The describer is Identity's intended extension point for messages: they live in one place, outside the controller.
- Infrastructure doesn't reference ASP.NET Core, and the cookie is HTTP. `AddSignInManager` also registers `ISecurityStampValidator`, which Identity's cookie uses on every authenticated request; registering `SignInManager` by hand would leave it out.
- The attributes match the defaults, but writing them down keeps them visible and independent of a given version. With `Secure` always on in production, the cookie stays protected even if reading `X-Forwarded-Proto` fails behind Render. This was checked with the production image in Docker.
- Validating from the first keystroke interrupts while typing; waiting for submit leaves the user guessing what failed. Leaving the field is the middle ground.
- With `aria-describedby`, a screen reader reads the label and the error of the focused field; with four fields, an error summary isn't needed.

**Consequences.**

- **Identity's validation order.** `CreateAsync` validates the password first and, if it fails, doesn't validate the user. A taken username with a weak password is reported on the second attempt. Accepted; browser-side validation makes it rare.
- **Email enumeration.** "Ese correo ya está registrado" confirms that an email has an account. Accepted for a private app among friends: fully avoiding it requires email confirmation. Rate limiting will reduce it when it arrives.
- **Simultaneous sign-ups.** If two people register the same username or email at the same time, the unique index rejects the second one, but the response is 500 instead of 400. Left pending; it is unlikely.
- **Data Protection keys.** Until F1-10 they live inside the container, so every deploy on Render invalidates cookies. Accepted because there are no real users yet.
- **Rules in two places.** Changing the email format, the username rule or the password policy requires changing both the API and `accountRules.ts`.
- **CSRF.** The sign-up POST has no antiforgery token until F1-11. With SameSite Lax, the risk in the meantime is low.
- `UsernameValidator` became public so the API can know its error code.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-25"></a>

### TD-25 · Sign-in, sign-out and Data Protection keys

**Context.** F1-09 configured Identity's cookie, but the app still lacked sign-in, sign-out, a current-user endpoint, API-friendly 401/403 cookie responses instead of redirects to `/Account/Login`, and persistent Data Protection keys outside Render's ephemeral container filesystem so sessions, antiforgery tokens and password reset links survive restarts and deploys.

**Decision.**

- **Data Protection keys in PostgreSQL.** `BatazoDbContext` implements `IDataProtectionKeyContext` (`data_protection_keys`, migration `AddDataProtectionKeys`). `AddInfrastructure` registers `AddDataProtection().SetApplicationName("Batazo").PersistKeysToDbContext<BatazoDbContext>()`.
- **401 and 403 instead of redirects.** Inside `ConfigureApplicationCookie`, `options.Events.OnRedirectToLogin` (401) and `options.Events.OnRedirectToAccessDenied` (403) are updated in place without replacing `options.Events`, preserving Identity's `OnValidatePrincipal`.
- **Endpoints in `AuthController`:**
  - `POST /api/auth/login` (`LoginRequest { email, password }`): looks up by email and calls `PasswordSignInAsync(..., isPersistent: true, lockoutOnFailure: true)`. Returns **204** on success, **429** ProblemDetails when locked out, and **400** with a single generic message under the empty key (`"Correo o contraseña incorrectos."`) when the email does not exist or the password is wrong.
  - `POST /api/auth/logout`: no `[Authorize]`, calls `SignOutAsync()` and returns **204**.
  - `GET /api/auth/me`: `[Authorize]`, returns `CurrentUserResponse(id, username, email)`, or **401** if a valid cookie outlives a deleted user.
- **`/login` page:** reuses `useFormValidation`, `accountRules.ts` and the base components. Shows a stopgap success alert until F1-12 wires real session state and redirects to the original route or `/`.

**Rationale.**

- Container disks on Render are ephemeral. Persisting keys in PostgreSQL with a fixed application name keeps active sessions and issued tokens valid across restarts and deploys.
- In a SPA, a 302 redirect to `/Account/Login` causes `fetch` to follow it and receive HTML with 200. Returning 401 and 403 matches [TD-16](#td-16) and lets the frontend handle navigation.
- Returning the same generic error for a missing email or wrong password avoids account enumeration at sign-in.
- Leaving `logout` without `[Authorize]` makes signing out idempotent: if the session already expired, the user is already in the desired state.

**Consequences.**

- Keys in `data_protection_keys` are stored as XML without an extra encryption key at rest (Neon encrypts storage at rest and transport uses `SSL Mode=VerifyFull`).
- `POST /api/auth/login` and `POST /api/auth/logout` remain without CSRF validation until F1-11 (`KAN-44`).
- `CurrentUserResponse` will add `isAdmin` when the global admin role arrives in F1-14 (`KAN-47`).

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-26"></a>

### TD-26 · Integration test infrastructure

**Context.** Pure business rules are tested in `Batazo.Domain.Tests`, but phase 1 security and persistence features (401/403 cookies, CSRF, Admin policy, password reset token expiration, rate limiting and PostgreSQL constraints) can only be verified reliably by running the full application against a real PostgreSQL database. `F2-01` (`KAN-77`) was brought forward ahead of the rest of stage 1 so these checks run automatically on every PR.

**Decision.**

- **New project `tests/Batazo.Api.Tests`** in `Batazo.slnx`, using `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory<Program>`), `Testcontainers.PostgreSql` with `postgres:18` (matching local and production) and `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`).
- **One container per xUnit collection (`ApiTestCollection`).** PostgreSQL starts once and migrations run on host startup. Before each test, `ResetDatabaseAsync` truncates all `public` tables except `__EFMigrationsHistory` and `data_protection_keys` with `RESTART IDENTITY CASCADE`, and resets `FakeTimeProvider`.
- **`Program.cs` declares `public partial class Program;`** so `WebApplicationFactory<Program>` can reference the entry point.
- **Auth test helpers (`AuthTestHelpers`)** to register, sign in and preserve cookies across requests with `AllowAutoRedirect = false`.

**Rationale.**

- Running against real PostgreSQL catches issues that SQLite or an in-memory provider hides (unique indexes, `timestamptz`, Npgsql migrations, `snake_case`).
- Sharing one container per collection and truncating tables between tests gives fast isolation without starting a container per test or adding a third-party cleanup library.
- Keeping `data_protection_keys` avoids invalidating the in-memory key ring cached by the test host.
- Because the project is part of `Batazo.slnx`, the existing CI workflow (`dotnet test`) runs integration tests automatically on GitHub Actions, where Docker is preinstalled.

**Consequences.**

- Running `dotnet test` locally requires the Docker daemon to be running.
- Tests in the `Api` collection run sequentially because they share the same PostgreSQL container.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-27"></a>

### TD-27 · CSRF protection with Antiforgery and request header

**Context.** Authentication relies on browser-managed cookies (`SameSite=Lax`). F1-11 requires antiforgery validation on every state-changing request (including `POST /api/auth/register`) with the token sent in an HTTP header.

**Decision.**

- **ASP.NET Core Antiforgery on the server.** `AddAntiforgery` configures the `X-CSRF-TOKEN` header and an `HttpOnly`, `SameSite=Lax` cookie with `Secure` always enabled outside development.
- **Global validation by default.** `ValidateAntiforgeryFilter` is added as a global controller filter (instead of `AutoValidateAntiforgeryTokenAttribute`, which depends on MVC ViewFeatures services not registered by `AddControllers`). Any method other than `GET`, `HEAD`, `OPTIONS` or `TRACE` requires a valid token; missing or invalid tokens return `400` ProblemDetails with `code: "auth.invalid-csrf"` and `traceId`. It honors `[IgnoreAntiforgeryToken]` for future internal endpoints.
- **Token delivery endpoint.** `GET /api/auth/csrf` (with `Cache-Control: no-store`) calls `IAntiforgery.GetAndStoreTokens(HttpContext)` and returns `{ "token": "..." }`. No JavaScript-readable `XSRF-TOKEN` cookie is used.
- **Frontend HTTP client.** `web/src/api/csrf.ts` caches the token in memory (coalescing concurrent fetches) and `apiFetch` / `apiFetchNoContent` automatically attach `X-CSRF-TOKEN` to state-changing requests. Sign-up, sign-in and sign-out call `clearCsrfToken()` because ASP.NET Core binds antiforgery tokens to the current user identity.

**Rationale.**

- A global filter ensures new controllers cannot accidentally omit CSRF validation.
- Delivering the token via `GET /api/auth/csrf` and storing it in memory keeps the antiforgery cookie `HttpOnly` and avoids parsing `document.cookie`.
- Clearing the cached token on identity transitions prevents 400 errors on the first authenticated mutation after sign-in or sign-up.

**Consequences.**

- External clients (`curl`, integration tests) must fetch `GET /api/auth/csrf` with cookies enabled and send `X-CSRF-TOKEN` on mutating requests.
- Persisting Data Protection keys in PostgreSQL ([TD-25](#td-25)) ensures antiforgery tokens remain valid across restarts and deploys.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-28"></a>

### TD-28 · Global administrator role and Admin policy

**Context.** Batazo distinguishes between the global administrator (who manages teams, competitions, public matches and results) and each pool's administrator. F1-14 requires creating the `Admin` role in Identity, seeding the first administrator from environment variables on startup, and protecting administration endpoints with the `"Admin"` policy.

**Decision.**

- **`Admin` role (`Roles.Admin`) and `"Admin"` policy.** `Program.cs` registers the `"Admin"` policy with `RequireRole(Roles.Admin)`. All global admin controllers (starting with `AdminController`) carry `[Authorize(Policy = Roles.Admin)]`.
- **Idempotent startup seeding (`AdminSeeder.SeedAdminAsync`).** Reads `AdminSeedOptions` (`SeedAdmin:Email`, `SeedAdmin:Username`, `SeedAdmin:Password`). Always ensures the `Admin` role exists. When `SeedAdmin:Email` is configured:
  - If the user already exists, keeps their username and password untouched and grants the `Admin` role if missing.
  - If the user does not exist yet, requires `Username` and `Password`, creates the account and grants the `Admin` role.
- **Frontend exposure.** `GET /api/auth/me` adds `isAdmin` from `User.IsInRole(Roles.Admin)` (matching the exact cookie claims evaluated by `[Authorize(Policy = "Admin")]`). `useIsGlobalAdmin` reads `isAdmin` from `useCurrentUser`.

**Rationale.**

- Supporting promotion of an existing email avoids creating duplicate accounts when the administrator already signed up.
- Reading `User.IsInRole(Roles.Admin)` in `/me` keeps the UI "Administración" link consistent with the active cookie claims.

**Consequences.**

- A user who already had an active session when granted the `Admin` role must sign out and sign back in once so their cookie includes the role claim.
- `SeedAdmin__*` variables can be removed after initial seeding without blocking startup.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-29"></a>

### TD-29 · Email delivery with MailKit and Mailpit

**Context.** Password reset by link (F1-16) requires sending emails from the backend without coupling application code to a specific provider, with a local inspection setup and strict handling of sensitive data in logs ([TD-18](#td-18)).

**Decision.**

- **Domain abstraction.** `IEmailSender` and `EmailMessage(To, Subject, HtmlBody, TextBody)` live in `Batazo.Domain/Notifications/`, following [TD-05](#td-05).
- **SMTP implementation with MailKit.** `SmtpEmailSender` in `Batazo.Infrastructure/Email/` uses `MailKit` and `EmailOptions` (`ValidateDataAnnotations` and `ValidateOnStart`). Production uses `SecureSocketOptions.StartTls` (port 587); development uses `None` for local Mailpit.
- **Provider-agnostic production config.** Non-secret defaults (`Host`, `Port`, `UseStartTls`, `FromName`) live in `appsettings.Production.json` targeting Gmail SMTP (`smtp.gmail.com:587`), while `Email__Username`, `Email__Password` (Google App Password) and `Email__FromAddress` exist only as Render environment variables. Switching to Brevo or another SMTP relay requires only changing environment variables.
- **Local development with Mailpit.** `compose.yaml` adds `axllent/mailpit` (`127.0.0.1:1025` SMTP and `127.0.0.1:8025` web UI), with `appsettings.Development.json` pointing to it by default.
- **Sensitive data in logs (update to [TD-18](#td-18)).** On delivery failure, `SmtpEmailSender` logs only host, port, subject and the exception; it never logs credentials, message bodies (which may carry reset tokens) or full recipient addresses.

**Rationale.**

- `MailKit` is Microsoft's recommended SMTP client for .NET (replacing the obsolete BCL `SmtpClient`).
- Gmail SMTP with an App Password was chosen over Brevo for the initial deployment because this portfolio app may go months between demos and a free Brevo account can be paused for inactivity; keeping `IEmailSender` and standard SMTP makes switching trivial.
- Mailpit lets developers inspect real emails locally without hitting external mail servers.

**Consequences.**

- Integration tests replace `IEmailSender` with an in-memory `FakeEmailSender`.
- When SMTP delivery fails, `SmtpEmailSender` logs the failure and rethrows so each use case can handle the error without leaking internal details to clients.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-30"></a>

### TD-30 · Password reset by link

**Context.** F1-16 lets users reset their password via an emailed Identity link that expires in 30 minutes and is single-use, returning the same response whether the email exists or not, keeping the current password valid until completion and closing all other sessions on completion.

**Decision.**

- **30-minute Identity token.** `AddDefaultTokenProviders()` is registered with `DataProtectionTokenProviderOptions.TokenLifespan = TimeSpan.FromMinutes(30)`. Tokens are Base64Url-encoded for query strings.
- **Configured base URL (`AppOptions.PublicBaseUrl`).** Reset links are built from `App:PublicBaseUrl` (`ValidateOnStart`), never from the incoming `Host` header.
- **Endpoints in `AuthController`:**
  - `POST /api/auth/forgot-password`: always returns `204` whether the account exists or not (and even if SMTP delivery fails, after logging safely).
  - `POST /api/auth/reset-password`: validates the token via `UserManager.ResetPasswordAsync`. On success, Identity rotates `SecurityStamp`, making the token single-use and invalidating existing session cookies.
- **Immediate `SecurityStamp` validation.** `SecurityStampValidatorOptions.ValidationInterval = TimeSpan.Zero` so other active sessions get `401` on their very next request after a reset.
- **Frontend:** `/olvide-contrasena` and `/restablecer-contrasena` pages linked from `/login`.

**Rationale.**

- Building links from `App:PublicBaseUrl` prevents Host Header Injection attacks.
- Identity defaults to checking `SecurityStamp` every 30 minutes; setting `ValidationInterval` to `TimeSpan.Zero` guarantees immediate session revocation.

**Consequences.**

- Each authenticated request performs a lightweight `asp_net_users` lookup to validate the `SecurityStamp`, which is negligible for a private friends' app.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-31"></a>

### TD-31 · Per-IP rate limiting

**Context.** Public authentication endpoints (login, registration, password reset) and future pool-join endpoints (`KAN-60`) are exposed to brute force, email abuse and invite-code guessing. F1-17 requires native per-IP rate limiting returning `429` with a clear message.

**Decision.**

- **Built-in ASP.NET Core rate limiter** (`RateLimitPolicies.AddBatazoRateLimiting` and `UseRateLimiter()` after `UseForwardedHeaders()`).
- **Partitioned by remote IP** (`HttpContext.Connection.RemoteIpAddress`), reflecting the real client IP behind Render via `UseForwardedHeaders()` ([TD-15](#td-15)).
- **Fixed-window policies (`QueueLimit = 0`):**
  - `auth-login`: 10 requests / 1 minute per IP (`POST /api/auth/login`).
  - `auth-register`: 5 requests / 15 minutes per IP (`POST /api/auth/register`).
  - `auth-password-reset`: 5 requests / 15 minutes per IP (`POST /api/auth/forgot-password` and `POST /api/auth/reset-password`).
  - `pool-join`: 10 requests / 15 minutes per IP (ready for `KAN-60` in stage 3).
- **Consistent `429` response.** `OnRejected` returns `application/problem+json` with `status: 429`, `code: "rate-limit.exceeded"`, a Spanish `detail`, `traceId` and `Retry-After`.

**Rationale.**

- Native middleware adds no external dependencies and needs no Redis for a single Render instance.
- Per-IP fixed windows mitigate brute force and email flooding without hurting normal usage.

**Consequences.**

- Counters live in-process: they reset on deploy and are single-instance only (adequate for Render's free tier).
- Users sharing a Wi-Fi NAT share the same IP bucket; the limits are sized for small groups.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-32"></a>

### TD-32 · HTTP security headers, HSTS and CSP

**Context.** F1-18 requires hardening HTTP responses with HSTS, HTTPS redirection, `X-Content-Type-Options`, `Referrer-Policy` and a `Content-Security-Policy` compatible with the Vite build and self-hosted fonts, while fixing the `"Failed to determine the https port"` warning caused by Render's internal health check.

**Decision.**

- **HTTPS and HSTS outside development.** `AddHsts(MaxAge = 365 days)` and `AddHttpsRedirection(HttpsPort = 443)` are configured outside `Development`. `UseHsts()` runs after `UseForwardedHeaders()`, and `UseHttpsRedirection()` is wrapped in `UseWhen(ctx => !ctx.Request.Path.StartsWithSegments("/health"), ...)` so Render's plain-HTTP internal health check neither redirects nor logs warnings.
- **`UseSecurityHeaders()` middleware** (registered before `UseStaticFiles()` so static assets, HTML and API responses all receive the headers):
  - `X-Content-Type-Options: nosniff`
  - `Referrer-Policy: strict-origin-when-cross-origin`
  - `X-Frame-Options: DENY`
  - `Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; style-src-attr 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'self'; object-src 'none'; base-uri 'self'; form-action 'self'; frame-ancestors 'none'`

**Rationale.**

- Setting `HttpsPort = 443` and excluding `/health` eliminates the HTTPS port warning while keeping HTTPS redirection active for external traffic.
- The Vite production bundle and self-hosted fonts (`Inter`, `Montserrat`) are served from `'self'`, so `script-src` stays strictly `'self'`.
- `style-src-attr 'unsafe-inline'` allows dynamic inline `style` attributes such as team colors in `TeamBadge` without opening `<style>` tags or inline scripts.

**Consequences.**

- Any future external asset origin (such as a CDN) will require explicitly updating `SecurityHeadersMiddleware`.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-33"></a>

### TD-33 · Result/DomainError pattern and competitions domain model

**Context.** F1-19 introduces the first rich domain rules in the project (teams, competitions, ordered matchdays, match invariants and state transitions). A clear pattern was needed for returning business errors without using exceptions for normal control flow or adding third-party libraries, mapped once to ProblemDetails ([TD-16](#td-16)).

**Decision.**

- **Custom `Result` / `Result<T>` and `DomainError` in `Batazo.Domain/Common/`.** Each error has a stable English `Code` (`module.reason`), Spanish `Message` and `DomainErrorType` (`Validation` -> 400, `Forbidden` -> 403, `NotFound` -> 404, `Conflict` -> 409). No external result library.
- **Per-module catalog.** `CompetitionErrors` centralizes error codes and messages for competitions.
- **Single ProblemDetails mapper.** `DomainErrorExtensions.ToProblemResult(HttpContext)` in `Batazo.Api/Errors/` emits `application/problem+json` with `status`, `detail`, `code` and `traceId`.
- **Pure domain model (`Batazo.Domain/Competitions/`):** `Team`, `Competition`, `CompetitionTeam` (with denormalized `TeamCode` for DB-enforced per-competition uniqueness), `Matchday`, `Match` (monotonic `HasStarted` flag and `uint Version` for optimistic concurrency), and `MatchdaySelector` (reusable in stages 2 and 3).

**Rationale.**

- A small in-house `Result` type (~50 lines) avoids third-party dependencies, makes failure paths explicit in method signatures and keeps exceptions for truly unexpected errors.
- Centralizing `ToProblemResult` guarantees uniform [TD-16](#td-16) compliance across controllers.

**Consequences.**

- Input shape validation remains on DTOs ([TD-17](#td-17)); domain invariants and state transitions live in `Batazo.Domain` and are unit-tested without a database in `Batazo.Domain.Tests`.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-34"></a>

### TD-34 · Competitions schema, `xmin` optimistic concurrency and `pings` removal

**Context.** F1-20 persists teams, competitions, matchdays and matches in PostgreSQL with database-enforced integrity, optimistic concurrency on matches, and removal of the temporary phase 0 `pings` example.

**Decision.**

- **Dedicated `IEntityTypeConfiguration<T>` classes** in `Batazo.Infrastructure/Persistence/Configurations/`.
- **PostgreSQL constraints and indexes:** unique `(competition_id, team_code)` on `competition_teams`, unique `(competition_id, "order")` on `matchdays`, `(competition_id, kickoff_at)` and `CHECK` constraints (distinct teams, non-negative scores) on `matches`, `DeleteBehavior.Restrict` on match FKs, and partial unique indexes on `(external_provider, external_id)` where both are non-null.
- **Optimistic concurrency via `xmin`:** `Match.Version` (`uint`) uses `IsRowVersion()`, mapped by Npgsql to PostgreSQL's built-in `xmin` system column.
- **Phase 0 cleanup:** `PingRecord`, `PingRecordConfiguration`, `PingsController`, its DTOs and the `ping_records` table are removed in migration `AddCompetitionsAndRemovePingRecords`.

**Rationale.**

- PostgreSQL updates `xmin` atomically on every row modification, giving zero-overhead optimistic concurrency via `DbUpdateConcurrencyException`.
- Partial unique indexes allow unlimited manual records with null external IDs while enforcing uniqueness for external providers in phase 3.

**Consequences.**

- Updating `Team.Code` in the global catalog (`KAN-54`) must sync `competition_teams.team_code` in the same transaction.
- Migration `AddCompetitionsAndRemovePingRecords` drops `ping_records` on startup in Neon.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-35"></a>

### TD-35 · Pools model, CSPRNG invite codes and unique violation helper

**Context.** F1-25 models private pools, fixed scoring rules, memberships and leave/removal audits. In addition, invite code generation, concurrent joins and concurrent prediction submits need clean PostgreSQL unique-violation (`23505`) handling instead of returning `500`.

**Decision.**

- **Domain types in `Batazo.Domain/Pools/`:** `Pool` (with owned value object `ScoringRules`, defaulting to 5-3-1 and immutable after creation), `PoolMember` (composite PK `(pool_id, user_id)`), `PoolMembershipAudit` (`Left`/`Removed`, actor, timestamp) and `InviteCodeGenerator` (8-digit codes via `RandomNumberGenerator.GetInt32`).
- **PostgreSQL schema (`AddPoolsAndMemberships`):** `pools` (with `CHECK` constraint `exact_points >= difference_points >= outcome_points >= 0` and unique index on `invite_code`), `pool_members` and `pool_membership_audits`.
- **Shared helper `PostgresErrorHelper.IsUniqueViolation`:** inspects `DbUpdateException.InnerException` for `PostgresException` with `SqlState == "23505"` (and optional constraint name) so controllers can retry invite codes or handle concurrent inserts safely.

**Rationale.**

- `RandomNumberGenerator` avoids predictable invite codes while the unique index guarantees uniqueness under concurrency.
- A single `23505` helper keeps race-condition handling consistent across pools, joins and predictions.

**Consequences.**

- Kicking or leaving a pool deletes `PoolMember` (and the user's predictions in that pool) and inserts the audit entry inside one transaction.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-36"></a>

### TD-36 · Global per-pool resource authorization (`PoolAccessFilter`)

**Context.** F1-28 is the primary BOLA/IDOR security boundary: no pool endpoint may ever forget to check membership on the target pool, non-members must receive `404` without leaking pool existence, and the global admin role (`Roles.Admin`) must not grant access to private pools.

**Decision.**

- **Global fail-closed filter (`PoolAccessFilter : IAsyncActionFilter`):** registered globally in `AddControllers` alongside `ValidateAntiforgeryFilter`.
- **Automatic `{poolId}` enforcement:** on any action whose route contains `{poolId}`, the filter runs a single projected query verifying pool existence and current user membership:
  - Non-members and non-existent pools (including global admins who are not members) receive `404 Not Found` (`code: "pool.not-found"`).
  - Actions decorated with `[RequirePoolAdmin]` return `403 Forbidden` (`code: "pool.not-admin"`) when `AdminUserId != CurrentUserId`.
  - Authorized requests receive `PoolAccessContext` via `HttpContext.GetPoolAccess()`.

**Rationale.**

- Enforcing membership globally by route parameter eliminates the risk of forgetting an authorization attribute on future pool endpoints.
- Returning `404` prevents pool ID enumeration (OWASP API1:2023 BOLA).

**Consequences.**

- All pool-scoped routes must use the `{poolId:guid}` route parameter name.

[Back to top](#registro-de-decisiones-técnicas)

<a id="td-37"></a>

### TD-37 · Transactional match audit log and idempotent scoring recalculation

**Context.** F1-35 through F1-39 require auditing every match score, status or kickoff change with source (`Manual`/`Sync`) and actor, and recalculating points across all affected pools without partial states.

**Decision.**

- **`match_audit_logs` (`MatchAuditLog`):** stores before/after snapshots (status, scores, kickoff), `source`, nullable `performed_by_user_id` and UTC `occurred_at`, indexed by `(match_id, occurred_at)`.
- **Single PostgreSQL transaction:** every result entry, score correction or status transition updates `Match` (with `xmin` optimistic concurrency), appends a `MatchAuditLog` row and recalculates all predictions for that match across all pools inside one transaction.
- **Idempotent full recalculation:** `ScoringCalculator` computes `Points` and `HitType` from scratch using each pool's `ScoringRules` when `Finished`, or clears them to `null` otherwise.

**Rationale.**

- Full transactional recalculation avoids brittle incremental point deltas and guarantees idempotency across score corrections.

**Consequences.**

- All match result and status mutations must run inside a transaction covering the match update, audit log and score recalculation.

[Back to top](#registro-de-decisiones-técnicas)

---

<a id="td-38"></a>

### TD-38 · Idempotent pipeline migrations and Deploy Hook gated releases

**Context.** During Phase 1, migrations ran on API startup and Render auto-deployed from `main`. Phase 2 (F2-06) requires production releases to happen only after all CI checks (`Backend`, `Frontend`, `Docs`, `Docker`) pass, with migrations executed in the pipeline against Neon's direct (non-pooled) connection string.

**Decision.**

- **`deploy` job in `.github/workflows/ci.yml`:** runs only on `push` to `main` after all 4 CI jobs succeed. Generates an idempotent SQL script via `dotnet ef migrations script --idempotent`, applies it with `psql` using `NEON_DIRECT_CONNECTION_STRING`, and triggers `RENDER_DEPLOY_HOOK_URL`.
- **`Database:ApplyMigrationsOnStartup` flag:** defaults to `true` for local dev, Testcontainers and zero-downtime transition; set to `false` in Render once the GitHub Secrets are active.

**Rationale.**

- Decouples container startup from DDL operations on Neon and prevents broken builds from reaching production.

**Consequences.**

- Requires configuring `NEON_DIRECT_CONNECTION_STRING` and `RENDER_DEPLOY_HOOK_URL` in GitHub Secrets, disabling Render Auto-Deploy and setting `Database__ApplyMigrationsOnStartup=false` in Render.

[Back to top](#registro-de-decisiones-técnicas)

---

<a id="td-39"></a>

### TD-39 · Separate crest storage, hybrid teams in free pools, and frozen final standings

**Context.** Phase 2 introduced team crests (F2-08), free custom pools with their own matches (F2-09 and F2-10), and pool finalization/reopening (F2-12).

**Decision.**

- **Crests in `team_crests` + `teams.crest_etag`:** binary image payloads (`bytea` <= 200 KB, validated via PNG/JPEG/WebP magic bytes) live in a dedicated 1:1 table while `teams.crest_etag` stores the short SHA-256 hash for cache-busted URLs and `304 Not Modified` responses.
- **Hybrid teams in free pools:** `Competition.IsCustom` isolates private competitions from global lists, and nullable `Team.OwnerCompetitionId` lets free-pool admins either reuse global catalog teams or create private teams scoped strictly to their pool.
- **Frozen final standings (`pool_final_standings`):** finalizing a pool writes a transactional standings snapshot alongside `Pool.FinalizedAt`; later match corrections never alter the frozen podium, and reopening deletes the snapshot to resume live standings.

**Rationale.**

- Keeping `bytea` out of `teams` prevents pulling image blobs on every team or match query.
- Hybrid global/private teams give free-pool admins full autonomy without polluting the global catalog.
- Persisted snapshots guarantee immutable final winners while still supporting safe reopening.

**Consequences.**

- Global catalog queries must always filter `OwnerCompetitionId == null` and `!IsCustom`.
- Mutating pool endpoints reject requests with `409 pool.finalized` while `FinalizedAt != null`.

[Back to top](#registro-de-decisiones-técnicas)
