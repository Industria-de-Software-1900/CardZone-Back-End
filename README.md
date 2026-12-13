# CardZone Back-End

API REST de **CardZone**, un marketplace hondureño para comprar, vender e intercambiar coleccionables:
cartas TCG (Pokémon, Magic, Yu-Gi-Oh!, One Piece, Dragon Ball Super), videojuegos, consolas y otros artículos.

Principales funcionalidades disponibles:

- **Cuentas:** registro, inicio de sesión con JWT y refresh token, recuperación de contraseña, perfil público y propio.
- **Verificación de contacto:** código OTP por correo y por SMS. Publicar exige tener ambos canales verificados.
- **Publicaciones:** crear el anuncio con fotos, detalle por categoría (carta o videojuego), precio, modalidad
  (Venta, Trade o VentaTrade), métodos de pago y entrega. Editar, pausar, reactivar y eliminar (borrado lógico).
- **Planes:** el plan Gratis admite hasta 2 publicaciones activas; el plan Pro no tiene límite.
- **Descubrimiento:** portada Explorar por secciones, búsqueda de texto sin acentos con filtros y orden,
  detalle de un anuncio y anuncios similares.
- **Catálogos:** categorías, juegos, plataformas, idiomas, regiones, ciudades y guía de condiciones
  (Carta: NM/LP/MP/HP/DMG; Videojuego: SELLADO/CIB/SIN_MANUAL/SOLO_MEDIO).

Los montos están en lempiras y las fechas se guardan en UTC.

---

## Stack técnico

| Área | Tecnología |
|---|---|
| Lenguaje y runtime | C# · .NET 8 |
| Web | ASP.NET Core (controllers), Swagger (Swashbuckle) |
| Datos | PostgreSQL 16 · EF Core 8 + Npgsql · EFCore.NamingConventions (snake_case) |
| Identidad | ASP.NET Core Identity · JWT Bearer + refresh token |
| Validación | FluentValidation 12 |
| Archivos e imágenes | Cloudflare R2 (AWSSDK.S3) · SkiaSharp |
| Tests | xUnit · Moq · FluentAssertions · Testcontainers (PostgreSQL) |
| CI | GitHub Actions (`.github/workflows/dotnet.yml`) |

## Arquitectura

Clean Architecture. Las dependencias apuntan hacia adentro.

```
CARDZONE.sln
├── Core/            Entidades, enums, constantes, reglas de dominio (Rules/) y excepciones. Sin dependencias.
├── Contracts/       DTOs públicos de respuesta de la API (CardZone.Contracts). Sin dependencias.
├── Application/     Casos de uso, DTOs de entrada, interfaces (repositorios, servicios) y validadores.
├── Infrastructure/  DbContext, configuraciones de EF Core, repositorios, Identity, JWT, correo, SMS y archivos.
├── API/             Controllers, middleware de errores, autenticación, autorización y Swagger. Sin lógica de negocio.
└── Tests/           Tests unitarios (Application/) y de integración con Postgres real (Integration/).
```

```
API ──► Application ──► Core
 │           └────────► Contracts
 └──► Infrastructure ──► Application / Core
```

Dentro de cada capa el código se organiza **por feature**, por ejemplo `Application/Features/Publicaciones/`
con sus carpetas `DTOs/`, `Interfaces/`, `Services/` y `Validators/`.

---

## Herramientas necesarias

| Herramienta | Versión | Para qué |
|---|---|---|
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0 o superior (con el **runtime 8.0** instalado) | Compilar, correr y probar |
| [PostgreSQL](https://www.postgresql.org/download/) | 16 o superior, con la extensión `unaccent` (contrib) | Base de datos local |
| `psql` | La de tu PostgreSQL | Correr los scripts de la base |
| [Git](https://git-scm.com/) | Cualquiera reciente | Clonar los repositorios |
| [Docker](https://docs.docker.com/get-docker/) | Cualquiera reciente | Solo para los tests de integración (Testcontainers) |
| IDE | VS Code + C# Dev Kit, Rider o Visual Studio 2022 | Desarrollo |
| [Postman](https://www.postman.com/) | Opcional | Probar endpoints (también está Swagger) |

> Si usas el SDK 10 (por ejemplo, porque lo exige C# Dev Kit), instala también el **runtime 8.0**.
> Sin él, `dotnet build` funciona, pero `dotnet run` y `dotnet test` fallan con *"You must install or update .NET"*.
> Comprueba qué tienes con `dotnet --list-runtimes`.

---

## Instalación y puesta en marcha

### 1. Clonar los repositorios

La base de datos vive en un repositorio aparte, y sus scripts son la **única fuente de verdad** del esquema.

```bash
git clone https://github.com/Industria-de-Software-1900/CardZone-Back-End.git
git clone https://github.com/Industria-de-Software-1900/CardZone-DataBase_PostgreSQL.git
```

### 2. Crear la base de datos

El proyecto **no usa migraciones**: el esquema se crea con los scripts SQL.

```bash
cd CardZone-DataBase_PostgreSQL

# Base vacía en UTF-8
createdb -U postgres -E UTF8 -T template0 cardzone_dev

# Esquema "cardzone", tablas, índices y configuración de búsqueda en español sin acentos
psql -U postgres -d cardzone_dev -f 01_schema.sql

# Catálogos y datos demo de desarrollo
PGOPTIONS="-c cardzone.entorno=dev" psql -U postgres -d cardzone_dev -f 02_seed_base.sql
```

Notas:
- `01_schema.sql` trae al inicio un `CREATE DATABASE cardzone_dev`. Si ya creaste la base, esa línea muestra
  *"ya existe"* y el resto del script sigue normalmente.
- La segunda parte de `02_seed_base.sql` (los datos demo) solo corre si existe `cardzone.entorno = dev`; por eso se
  usa `PGOPTIONS`. Ese bloque nunca debe correrse en producción.
- El usuario de PostgreSQL necesita permiso para `CREATE EXTENSION unaccent`.

### 3. Configurar la API

**Cadena de conexión.** En `API/appsettings.Development.json`, o mejor en *user-secrets* para no versionar tu contraseña:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Host=localhost;Port=5432;Database=cardzone_dev;Username=postgres;Password=TU_PASSWORD;Search Path=cardzone" \
  --project API
```

> `Search Path=cardzone` es obligatorio: todas las tablas están en el esquema `cardzone`.

**Clave de JWT (obligatoria).** Debe tener al menos 32 bytes; si falta, la API no arranca.

```bash
dotnet user-secrets set "Jwt:SecretKey" "$(openssl rand -base64 48)" --project API
```

**Almacenamiento de imágenes (Cloudflare R2).** Con el proveedor por defecto (`R2`), la API no arranca si falta
alguna clave de `R2`:

```bash
dotnet user-secrets set "R2:AccountId" "<id de la cuenta, sin https://>" --project API
dotnet user-secrets set "R2:AccessKeyId" "<access key id>" --project API
dotnet user-secrets set "R2:SecretAccessKey" "<secret access key>" --project API
dotnet user-secrets set "R2:Bucket" "cardzone-media" --project API
dotnet user-secrets set "R2:PublicBaseUrl" "<URL pública del bucket: dominio propio o https://pub-xxxx.r2.dev>" --project API
```

Para trabajar sin internet, usa el disco local: `Almacenamiento__Proveedor=Local dotnet run --project API`.

**Correo y SMS (opcionales en desarrollo).**
- **Correo:** si `Correo:SmtpHost` está vacío, los correos no se envían y solo se registra en la consola un aviso
  `[DEV - CORREO SIMULADO]`. Para enviar correos reales, completa la sección `Correo` (host, puerto, usuario,
  contraseña y SSL) con user-secrets.
- **SMS:** siempre es simulado. El código aparece en la consola como `[SIMULADOR SMS -> +504…]`.

| Sección | Clave | Descripción |
|---|---|---|
| `ConnectionStrings` | `DefaultConnection` | Conexión a PostgreSQL (con `Search Path=cardzone`) |
| `Jwt` | `SecretKey` | Clave de firma, 32 bytes o más (**secreta**) |
| `Jwt` | `Issuer` / `Audience` | `CardZone.Api` / `CardZone.Clients` |
| `Jwt` | `AccessTokenMinutes` / `RefreshTokenDays` | Vigencia: de 1 a 60 minutos y de 1 a 30 días |
| `Correo` | `SmtpHost`, `SmtpPort`, `SmtpUsuario`, `SmtpContrasena`, `UsarSsl` | SMTP; vacío = simulado |
| `Correo` | `FrontendBaseUrl`, `RemitenteCorreo`, `RemitenteNombre` | Enlaces y remitente de los correos |
| `Almacenamiento` | `Proveedor` | `R2` (por defecto) o `Local` (disco; solo desarrollo sin internet) |
| `Almacenamiento` | `CarpetaRaizWeb`, `SubcarpetaPublica`, `PublicBaseUrl` | Solo con `Proveedor = Local` (por defecto, `wwwroot/uploads`) |
| `R2` | `AccountId`, `AccessKeyId`, `SecretAccessKey`, `Bucket`, `PublicBaseUrl` | Cloudflare R2 (**secretas**, solo con user-secrets o variables de entorno). `AccountId` va sin URL |
| `Imagenes` | `LadoMaximoPerfil`, `LadoMaximoPublicacion` | Lado máximo al redimensionar: 512 y 1600 px |

### 4. Ejecutar

```bash
dotnet restore
dotnet run --project API --launch-profile http
```

- API: `http://localhost:5075`
- Swagger: `http://localhost:5075/swagger`
- CORS: permite el front en `http://localhost:8081`

Para probar endpoints protegidos:
1. Llama a `POST /api/v1/auth/login` y copia el `accessToken`.
2. En Swagger, pulsa **Authorize** y pega el token; en Postman, usa la cabecera `Authorization: Bearer <token>`.

---

## Desarrollo

### Comandos frecuentes

```bash
dotnet build                                                         # compilar (debe quedar sin advertencias)
dotnet test --filter "FullyQualifiedName!~CardZone.Tests.Integration" # tests unitarios (lo mismo que corre el CI)
dotnet test --filter "FullyQualifiedName~Publicaciones"              # tests de un área
dotnet test --filter "FullyQualifiedName~CardZone.Tests.Integration" # integración (requiere Docker)
```

### Tests de integración

Están en `Tests/Integration/`:
- Levantan un contenedor `postgres:16` con Testcontainers y ejecutan los scripts reales de la base.
- Del seed solo cargan los catálogos; cada test inserta sus propios datos.
- Buscan los scripts en la variable `CARDZONE_BD_SCRIPTS`. Si no está definida, usan la ruta local por defecto
  definida en `Tests/Integration/PostgresFixture.cs`. Para usar otra carpeta:

```bash
export CARDZONE_BD_SCRIPTS=/ruta/a/CardZone-DataBase_PostgreSQL
dotnet test --filter "FullyQualifiedName~CardZone.Tests.Integration"
```

> El CI **no** corre los tests de integración, porque el repositorio de la base es privado.
> Córrelos en local antes de abrir un PR que toque consultas o mapeos de EF Core.

### Convenciones

**Base de datos y EF Core**
- El esquema lo mandan los scripts SQL: no se generan migraciones ni se llama a `EnsureCreated()`.
- Nombres en snake_case con `UseSnakeCaseNamingConvention()`. Se usa `HasColumnName` solo si el nombre no sale de la convención.
- Una clase `IEntityTypeConfiguration<T>` por entidad, en `Infrastructure/Persistence/Configurations/`.
- Tipos:
  - `uuid` → `Guid`;
  - `numeric(12,2)` → `decimal` con `HasPrecision(12,2)` (nunca `double`);
  - `timestamptz` → `DateTimeOffset` en UTC.
- Sin borrado en cascada. Usuarios y publicaciones se borran de forma lógica (`eliminado_en`).
- Las consultas de solo lectura usan `AsNoTracking()` y proyectan a DTO con `Select`.

**Código**
- Un caso de uso por clase, con su interfaz (`ICrearPublicacion` → `CrearPublicacion`), registrado en el
  `DependencyInjection.cs` de su capa (`AddApplication()`, `AddInfrastructure()`).
- La entrada se valida con FluentValidation: el caso de uso inyecta `IValidator<T>` y llama a `ValidateAndThrowAsync`.
- Las reglas de negocio puras van en `Core` (por ejemplo, `Core/Rules/LimitePublicaciones.cs` o los métodos de estado de `Publicacion`).
- Los controllers solo delegan en el caso de uso y nunca exponen entidades.
- `async/await` de punta a punta con `CancellationToken`.
- Nullable activado, sin `!` para silenciar advertencias.
- Nombres en español, siguiendo los existentes.
- Pide revisión antes de agregar un paquete NuGet nuevo.

**Tests**
- Nombre `Metodo_Escenario_ResultadoEsperado`.
- Unitarios en `Tests/Application/<Feature>/`, con mocks de las interfaces y el validador real.

### Formato de errores

`API/Middleware/ExceptionHandlingMiddleware.cs` traduce las excepciones a `ProblemDetails`:

| Excepción | HTTP | Notas |
|---|---|---|
| `ValidationException` (FluentValidation) | 400 | `ValidationProblemDetails`; claves de `errors` en minúscula |
| `DomainException` | 400 | Regla de negocio genérica |
| `UnauthorizedException` | 401 | |
| `ForbiddenException` | 403 | Por ejemplo, editar una publicación ajena |
| `NotFoundException` | 404 | |
| `ConflictException` | 409 | Dato único repetido (correo, usuario, teléfono) |
| `ConflictoEstadoException` | 409 | Incluye `codigo`: `ESTADO_INVALIDO` o `PEDIDO_EN_CURSO` |
| `ReglaNegocioException` | 422 | Incluye `codigo`, por ejemplo `LIMITE_PLAN` |
| `AccountLockedException`, `TooManyRequestsException` | 429 | Bloqueo por intentos o reenvío de código |

### Flujo de trabajo con Git

- Se trabaja por historia de usuario, en una rama `HU-xx.x-Descripcion`, y se integra a `main` con pull request.
- El CI compila y corre los tests unitarios en cada push a una rama distinta de `main` y en cada PR hacia `main`.

---

## Endpoints

Todos usan el prefijo `/api/v1`. El detalle de cada request y response está en Swagger.

| Método | Ruta | Acceso | Descripción |
|---|---|---|---|
| POST | `/auth/registro` | Público | Registro de usuario |
| POST | `/auth/login` | Público | Inicio de sesión (access y refresh token) |
| POST | `/auth/refresh` | Público | Renueva tokens |
| POST | `/auth/logout` | Público | Revoca el refresh token |
| POST | `/auth/recuperar` | Público | Envía el enlace de recuperación de contraseña |
| POST | `/auth/restablecer` | Público | Restablece la contraseña |
| GET | `/verificacion/estado` | Autenticado | Estado de verificación de correo y teléfono |
| POST | `/verificacion/{canal}/enviar` | Autenticado | Envía un código OTP (`correo` o `telefono`) |
| POST | `/verificacion/{canal}/confirmar` | Autenticado | Confirma el código |
| GET | `/verificacion/estado-habilitado` | Contacto verificado | 200 si puede publicar y comprar; 403 si no |
| GET | `/usuarios/{id}/perfil` | Público | Perfil público y anuncios activos |
| GET | `/usuarios/me` | Autenticado | Cuenta propia, plan y publicaciones activas restantes |
| PUT | `/usuarios/me` | Autenticado | Edita el perfil |
| POST | `/usuarios/me/foto` | Autenticado | Sube la foto de perfil (JPG, PNG o WebP, hasta 5 MB) |
| GET | `/catalogos` | Público | Catálogos del formulario de publicar |
| GET | `/catalogos/ciudades` | Público | Ciudades |
| GET | `/explorar` | Público | Portada: Cartas, Videojuegos y Recientes |
| GET | `/deseos` | Autenticado | Lista de deseos, más recientes primero (`pagina`, `tamanoPagina`); `disponible` = sigue Activa |
| PUT | `/deseos/{publicacionId}` | Autenticado | Agrega a la lista de deseos (idempotente; no la propia) |
| DELETE | `/deseos/{publicacionId}` | Autenticado | Quita de la lista de deseos (idempotente) |
| GET | `/alertas` | Autenticado | Alertas de búsqueda del usuario |
| POST | `/alertas` | Autenticado | Crea alerta: `texto`, `categoria` (código), `condicion`, `ciudad`, `precioMaximo`; máximo 10 activas (422 `LIMITE_ALERTAS`) |
| PATCH | `/alertas/{id}` | Dueño | Activa o pausa (`{ "activa": true }`) |
| DELETE | `/alertas/{id}` | Dueño | Borra la alerta |
| POST | `/publicaciones/{id}/verificacion` | Dueño | Pide verificar una publicación activa → `{ estado: "Pendiente" }`; 409 si ya está verificada o en curso |
| GET | `/verificaciones/pendientes?pagina=&tamano=` | Verificador | Cola de solicitudes (pendientes y las propias en revisión) |
| GET | `/verificaciones/{id}` | Verificador | Detalle con fotos; la solicitud queda EnRevision y asignada al verificador |
| POST | `/verificaciones/{id}/reporte` | Verificador | `{ autentico, condicionVerificada, observaciones }`; rechazo con motivo ≥ 10 caracteres |
| GET | `/conversaciones` | Autenticado | Mis chats: publicación, interlocutor, último mensaje y `noLeidos`; el más reciente primero |
| POST | `/conversaciones` | Autenticado | `{ publicacionId }` → `{ id }`; 201 si se crea, 200 si ya existía; publicación activa y ajena |
| GET | `/conversaciones/{id}` | Participante | Encabezado del chat (404 si no participa) |
| GET | `/conversaciones/{id}/mensajes?limite=100` | Participante | Últimos mensajes, del más antiguo al más nuevo (máx. 200) |
| POST | `/conversaciones/{id}/leer` | Participante | Marca leídos los mensajes del otro |
| POST | `/conversaciones/{id}/mensajes/foto` | Participante | Foto (`archivo`, ≤ 5 MB) → 201 `MensajeDto` |
| HUB | `/hubs/chat` | Autenticado | `EnviarMensaje(conversacionId, texto)` → `MensajeDto` (1–1000 caracteres; `marcadoRiesgo` si tiene palabras de `palabra_riesgo`); evento `MensajeRecibido` a ambos participantes |
| GET | `/bloqueos` | Autenticado | Personas que bloqueé: `usuarioId`, `nombreUsuario`, `bloqueadoEn` |
| POST | `/bloqueos` | Autenticado | `{ usuarioId }` → 204 (idempotente). Con un bloqueo en cualquier dirección no se envían mensajes ni se abren chats nuevos: 422 `USUARIO_BLOQUEADO` |
| DELETE | `/bloqueos/{usuarioId}` | Autenticado | Quita el bloqueo → 204 (idempotente) |
| GET | `/publicaciones/buscar` | Público | Búsqueda con texto, filtros, orden y paginación |
| GET | `/publicaciones/{id}` | Público | Detalle de un anuncio |
| GET | `/publicaciones/{id}/similares` | Público | Anuncios similares |
| POST | `/publicaciones` | Contacto verificado | Crea una publicación |
| POST | `/publicaciones/fotos` | Contacto verificado | Sube hasta 4 fotos (JPG/PNG/WebP, 5 MB c/u, 1600 px) y devuelve sus URLs en orden |
| GET | `/publicaciones/mias` | Autenticado | Mis publicaciones (paginado, filtro por estado) |
| PUT | `/publicaciones/{id}` | Dueño | Edita datos, fotos y precio |
| POST | `/publicaciones/{id}/pausar` | Dueño | Pausa |
| POST | `/publicaciones/{id}/reactivar` | Dueño | Reactiva (respeta el límite del plan) |
| DELETE | `/publicaciones/{id}` | Dueño | Borrado lógico |
| GET | `/admin/precios` | Administrador | Precio vigente e historial de cada clave |
| PUT | `/admin/precios/{clave}` | Administrador | Nuevo valor (inmediato o programado con `vigenteDesde`); auditado |
| GET | `/admin/usuarios` | Administrador | Usuarios con roles (`texto`, `rol`, `plan`, `desde`/`hasta` de registro) |
| GET | `/admin/publicaciones` | Administrador | Publicaciones (`texto`, `estado`, `vendedorId`, `incluirEliminadas`, `desde`/`hasta`) |
| GET | `/admin/pedidos` | Administrador | Pedidos (`estado`, `usuarioId` como comprador o vendedor, `desde`/`hasta`) |
| GET | `/admin/transacciones` | Administrador | Transacciones (`concepto`, `estado`, `usuarioId`, `desde`/`hasta`) |
| POST | `/admin/transacciones/{id}/confirmar` | Administrador | Confirma el pago de un destacado y lo activa desde ahora por los días del paquete (409 `DESTACADO_ACTIVO` si la publicación ya tiene uno); auditado |
| GET | `/admin/auditoria` | Administrador | Acciones de administradores (`adminId`, `desde`/`hasta`) |
| GET | `/vendedor/resumen` | Autenticado | Ventas del mes (hora de Honduras), pedidos por cobrar y acciones pendientes |
| GET | `/pedidos?rol=comprador\|vendedor&estado=` | Autenticado | Compras o ventas del usuario, del más reciente al más antiguo (`pagina`, `tamanoPagina` de 1 a 50). Cada fila trae foto de portada, título, total, estado, método de pago y la otra parte (`contraparte.nombreUsuario`) |
| POST | `/pedidos` | Contacto verificado | Compra al precio publicado: `{ publicacionId, metodoPago, tipoEntrega, puntoEncuentro }`. Valida que el vendedor acepte el método y la entrega (422), efectivo solo en persona y contra entrega solo con encomienda (400). Reserva la publicación (`EnNegociacion`, sale de búsqueda) y calcula `total = precio + costoEntrega` (el envío solo con encomienda). Anuncio propio: 400. Ya comprado por otra persona: 409 `PUBLICACION_NO_DISPONIBLE` |
| POST | `/pedidos/{id}/enviar` | Vendedor | `{ numeroGuia, guiaEnvioUrl }`. Pagado → Enviado (encomienda, `numeroGuia` obligatorio) o EnPuntoEntrega (en persona). Con efectivo o contra entrega también desde Pendiente |
| POST | `/pedidos/{id}/recibido` | Comprador | Enviado o EnPuntoEntrega → Recibido → Completado; la publicación queda Vendida |
| POST | `/pedidos/{id}/cancelar` | Comprador o vendedor | `{ motivo }` opcional. Desde Pendiente o Pagado; la publicación vuelve a Activa |
| GET | `/pedidos/{id}/pago` | Comprador o vendedor | Estado del pago, comprobante y plazo de 48 h |
| POST | `/pedidos/{id}/comprobante` | Comprador | Sube el comprobante (JPG/PNG/WebP o PDF, hasta 5 MB) en el campo `archivo` |
| POST | `/pedidos/{id}/pago/confirmar` | Vendedor | Confirma el comprobante; el pedido pasa a Pagado |
| POST | `/pedidos/{id}/pago/rechazar` | Vendedor | Rechaza el comprobante con `motivo` opcional; el pedido no avanza |
| POST | `/ofertas` | Contacto verificado | `{ publicacionId, monto }`. El comprador ofrece entre el 50 % y menos del precio publicado (400 `errors.monto`); abre o reutiliza la conversación. Anuncio propio: 403. Anuncio que no está Activo o es solo intercambio: 409 `PublicacionNoActiva`. Ya tiene una oferta abierta ahí: 409 `OfertaActivaExistente` con `conversacionId` |
| POST | `/conversaciones/{id}/ofertas` | Contacto verificado | `{ monto }`. Igual, dentro de una conversación existente |
| GET | `/conversaciones/{id}/ofertas` | Comprador o vendedor | Negociaciones de la conversación, de la más antigua a la más reciente |
| GET | `/ofertas/{id}` | Comprador o vendedor | La negociación de la oferta: `montoActual`, `estado`, `rondas`, `venceEn`, `pedidoId` |
| POST | `/ofertas/{id}/aceptar` | La otra parte | Acepta el último monto y crea el pedido a ese precio (HU-05.1; pago y entrega se eligen entre los que acepta el vendedor, preferente transferencia y encomienda). Repetirlo devuelve el mismo pedido |
| POST | `/ofertas/{id}/rechazar` | La otra parte | Rechaza la oferta; el comprador puede volver a ofertar |
| POST | `/ofertas/{id}/contraofertar` | La otra parte | `{ monto }`. Crea una oferta hija y cierra la anterior (Contraofertada). El monto queda entre la última oferta del comprador y la última del vendedor (o el precio) |
| GET | `/notificaciones` | Autenticado | Notificaciones, más recientes primero (`pagina`, `tamanoPagina`, `soloNoLeidas`) |
| GET | `/notificaciones/no-leidas` | Autenticado | Contador de no leídas |
| POST | `/notificaciones/{id}/leida` | Autenticado | Marca una como leída |
| POST | `/notificaciones/leer-todas` | Autenticado | Marca todas como leídas |
| GET | `/notificaciones/preferencias` | Autenticado | Canales (App, Correo, Push) por tipo de aviso |
| PUT | `/notificaciones/preferencias` | Autenticado | Cambia canales; los avisos de pagos y seguridad no se pueden desactivar (422 `PREFERENCIA_OBLIGATORIA`) |

**Estados del pedido (HU-05.2):** Pendiente → Pagado → Enviado o EnPuntoEntrega → Recibido → Completado; Cancelado solo desde Pendiente o Pagado. Una transición inválida responde 422 `TRANSICION_INVALIDA` y cada cambio queda en `historial_estado_pedido`. Si el comprador no confirma, el pedido se completa solo a los 7 días del envío: lo revisa una tarea en segundo plano cada `CompletarPedidos:IntervaloMinutos` (60 por defecto; `CompletarPedidos:Habilitado=false` la apaga).

**Ofertas (HU-07.2):** responde solo quien no hizo la última oferta (409 `NoEsSuTurno`; quien no participa, 403). Una oferta ya respondida responde 409 `OfertaResuelta` y una que pasó 48 h sin respuesta, 409 `OfertaVencida` (los 409 traen `code`). Una tarea en segundo plano marca las vencidas cada `VencerOfertas:IntervaloMinutos` (15 por defecto; `VencerOfertas:Habilitado=false` la apaga) y cada operación las detecta por su cuenta entre vueltas. Cada cambio publica un mensaje de sistema en el chat ("Ofreció L 900.00", "Contraofertó L 1,100.00", "Aceptó la oferta de L 1,100.00", "Rechazó la oferta", "La oferta venció sin respuesta"): se guarda en `mensaje` y se emite por `/hubs/chat` con su `ofertaId` (en el historial `ofertaId` sale null, porque `mensaje` no tiene esa columna).

**Administración (HU-15.1):** todo `/admin` exige rol Administrador o Super_Administrador (política `SoloAdmin`; 403 al resto). Las consultas se paginan con `pagina` (desde 1) y `tamanoPagina` (1 a 100, 20 por defecto); `desde` es inclusive y `hasta` exclusive. Cada POST, PUT, PATCH o DELETE de administrador lleva `[Auditar]` y queda en `accion_admin` (admin, IP, antes y después) en la misma transacción que el cambio: si la acción falla, no se audita, y si la auditoría falla, el cambio se revierte.

**Aviso en vivo (SignalR):** conectar a `/hubs/notificaciones?access_token=<accessToken>` y escuchar el evento `NotificacionRecibida`, que trae el mismo objeto que `GET /notificaciones`.

Los comprobantes sin respuesta del vendedor en 48 h generan una notificación `PagoSinRespuesta` para cada administrador. La revisa una tarea en segundo plano cada `AlertasPagos:IntervaloMinutos` (60 por defecto).

---

## Solución de problemas

| Síntoma | Causa y solución |
|---|---|
| `You must install or update .NET ... Microsoft.NETCore.App 8.0.0` | Falta el runtime 8. Instálalo; con `dotnetup`: `dotnetup runtime install 8.0 aspnetcore@8.0` |
| `MSB4062` / `ProjectData.Tasks.dll` al compilar desde VS Code | C# Dev Kit necesita el **SDK 10**. Instálalo; el proyecto sigue apuntando a `net8.0` |
| La API no arranca: *"'Jwt:SecretKey' no está configurado..."* | Configura la clave con user-secrets (paso 3) |
| `relation "..." does not exist` | Falta `Search Path=cardzone` en la cadena de conexión, o no se corrió `01_schema.sql` |
| `extension "unaccent" is not available` | Instala el paquete *contrib* de PostgreSQL o usa un usuario con permisos |
| Los tests de integración fallan al iniciar | Docker no está corriendo, o `CARDZONE_BD_SCRIPTS` no apunta a la carpeta de los scripts |
| `POST /publicaciones` responde 403 | El usuario no tiene correo y teléfono verificados |
| La API no arranca: *"R2:... debe ser..."* | Falta una clave de `R2` en user-secrets, o `AccountId` trae la URL completa. Sin internet, usa `Almacenamiento__Proveedor=Local` |
