# Retirada de Identity y autenticación

Por petición de Lucia, REST, GraphQL, MVC, Razor Pages y el hub de SignalR
no requieren inicio de sesión ni roles. Se conservan las validaciones,
CORS, las reglas de negocio y rate limiting.

Se han retirado el controlador y servicio Auth, DTO de autenticación, AppUser,
JwtSettings, IdentityConfig, IdentitySeeder y sus paquetes y pruebas específicas.
AppDbContext hereda ahora de DbContext; no gestiona tablas AspNet*.
No se ha ejecutado ninguna eliminación de tablas ni de datos existentes.
El arranque destructivo que ya existía en Development sigue existiendo.

Swagger no declara esquema Bearer. Las notificaciones FunkoCreado se envían a
Clients.All, no al antiguo grupo admins. Las pruebas unitarias comprueban la
ausencia de Authorize y el envío a todos. Bruno conserva las comprobaciones de
CRUD y errores funcionales, ahora sin credenciales, y reemplaza el login inicial
por la preparación de nombres e identificadores.

## Fuentes consultadas

- [Tema 1, 20.2: DbContext](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-01-2026-2027/blob/main/20-entity-framework-core.md#202-dbcontext-el-corazón-de-ef-core).
- [Tema 2, 17.1 y 17.3: middleware, atributos y roles](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/17-autorizacion.md).
- [Ejemplo principal: IdentityConfig de 15-ProductosIdentity](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/soluciones/15-ProductosIdentity/ProductosTest/Infrastructures/IdentityConfig.cs).
  Se han identificado y retirado sus registros, no sustituido por otro sistema.
- [Testing 06: 2.1 y 2.3, AAA y NUnit/Moq](https://github.com/joseluisgs/DespliegueAplicacionesWeb-06-2025-2026/blob/master/02-Pruebas-Unitarias.md).
- [Testing 06: 3.3, integración con Testcontainers .NET](https://github.com/joseluisgs/DespliegueAplicacionesWeb-06-2025-2026/blob/master/03-Pruebas-Integracion.md).
- [Testing 06: 4.3, Bruno](https://github.com/joseluisgs/DespliegueAplicacionesWeb-06-2025-2026/blob/master/04-Automatizacion-APIs.md).
- [Testing 07: 2.3 y 2.4, ejecución e informes](https://github.com/joseluisgs/DespliegueAplicacionesWeb-07-2025-2026/blob/master/02-Integracion-Continua-CI.md).

El repositorio personal LSPlaura/FunkoApiProyecto y su rama dev devolvieron 404;
no se ha podido contrastar su contenido. La retirada del acceso restringido es
una adaptación solicitada, no una recomendación de seguridad del profesor.

## Comprobaciones de esta revisión

- `dotnet restore FunkoApi.slnx`: correcto.
- `dotnet build FunkoApi.slnx --no-restore`: correcto.
- `dotnet test FunkoPop.Tests/FunkoPop.Tests.csproj --no-build --no-restore --filter "Category=Integration"`: 118 correctas, 0 fallidas.
- Mismo comando con `--filter "Category!=Integration"`: 480 correctas y 2 fallidas.
  Los dos fallos son de `StorageInitializationExtensionsTests`, al comprobar la
  creación de `uploads/funkos`; no se ha modificado esa implementación.
- Se completaron los datos de siete fixtures de Funkos con el Proveedor que
  exige el DTO actual y se ajustó el inventario de ese campo en Swagger.
- No se ejecutó Bruno ni se arrancó la API contra las bases habituales.
  La CLI local no está instalada y el arranque en Development recrea datos.
- No se han realizado operaciones de staging, commit, push ni despliegue.
