# FunkoPopViews

Proyecto de Entorno Servidor de 2.º de DAW: aplicación web de gestión de Funkos
con **ASP.NET Core MVC**, páginas Razor alojadas en el mismo proyecto y lógica
compartida en **.NET 10**.

## Estado actual

- Se ha retirado el proyecto de la API anterior.
- `FunkoPop.Mvc` es el único ejecutable web y referencia `FunkoPop.Shared`, sin API REST intermedia.
- Los listados utilizan `GetAll` y devuelven las colecciones completas.
- Se mantienen los servicios de correo y el hub SignalR en la biblioteca compartida.
- MVC registra la infraestructura compartida y muestra el catálogo con sus
  categorías en `/`. La búsqueda y el filtrado todavía están pendientes.
- MVC aloja también las páginas de `Pages/`, incluida `/AcercaDe`, en el mismo puerto.
- `AcercaDe` se mantiene en Razor Pages con su propio `_ViewImports`, `_ViewStart`
  y layout en `Pages/Shared`, siguiendo el apartado 12.3 del tema 3.
  Los errores se atienden únicamente en MVC mediante la ruta explícita `/Error`;
  no se conserva una segunda página Razor para esa dirección.
- El hub no está publicado y el correo de MVC se procesa en memoria, sin SMTP.
- Se mantienen las pruebas unitarias y de integración de la lógica compartida.
- Hay pruebas unitarias de los listados MVC de Funkos y categorías. No renderizan
  las vistas ni comprueban HTML, CSS, navegación o enlazado HTTP de parámetros.

## Proyectos

| Proyecto | Contenido |
| --- | --- |
| `FunkoPop.Mvc` | Controladores MVC, vistas Razor y recursos estáticos. |
| `FunkoPop.Shared` | Dominio, DTOs, errores, mapeadores, servicios, repositorios, datos, caché, almacenamiento, correo, SignalR y configuración reutilizable. |
| `FunkoPop.Tests` | Pruebas de la biblioteca compartida; no depende de un proyecto API. |

La solución conserva el nombre `FunkoApi.slnx`. Los namespaces del código
empiezan por `FunkoPop.Shared`, `FunkoPop.Mvc` y
`FunkoPop.Tests`.

## Lógica compartida

- PostgreSQL con Entity Framework Core para Funkos y categorías.
- MongoDB con su driver para proveedores.
- Redis para caché.
- `CSharpFunctionalExtensions` para resultados y errores de dominio.
- Almacenamiento de imágenes con validación de archivos.
- Correo simulado o SMTP con MailKit, cola y worker.
- Hub SignalR para notificaciones de Funkos.

Las imágenes originales están en `FunkoPop.Shared/SeedImages/funkos`.
Se copian a la salida de compilación y publicación de los proyectos que
referencian Shared. MVC copia las imágenes iniciales a `wwwroot/uploads/funkos`
mediante `InitializeStorage` y publica esa carpeta con `UseStaticFiles`.
En Production solo copia las imágenes que faltan, sin sobrescribir las existentes;
en Development limpia primero el almacenamiento.

El sembrado de `EfcSeeder` crea seis categorías (Marvel, Star Wars, Anime,
Sanrio, Princesas y Terror) y 22 Funkos. Solo Iron Man, Darth Vader y Goku
conservan la imagen por defecto; el resto usa una imagen propia dentro de
`SeedImages/funkos`. El sembrado busca cada Funko por nombre, así que se puede
ejecutar más de una vez sin duplicar registros.

Las fotos de producto se han descargado del catálogo público de
[Funko](https://funko.com) y se usan únicamente como material educativo del
proyecto. Los derechos de las imágenes pertenecen a sus titulares. Para
sustituir una foto, basta con reemplazar el archivo manteniendo el mismo nombre.

**Atención:** MVC ejecuta la inicialización compartida de las bases en cada
arranque en Development: borra y vuelve a sembrar PostgreSQL y MongoDB.
Se pierden los registros añadidos y los cambios sobre los datos iniciales.
También se limpia `uploads` y se copian de nuevo las imágenes semilla en Development.

## Compilación

Desde la raíz, con el SDK de .NET 10 instalado:

```powershell
dotnet restore FunkoApi.slnx
dotnet build FunkoApi.slnx --no-restore
```

## Aplicaciones web

```powershell
dotnet run --project FunkoPop.Mvc
```

MVC conserva la configuración local en `FunkoPop.Mvc/appsettings.json`.
En Docker, Compose pasa las conexiones internas y el entorno elegido en `.env`.
Los grupos `funkoapp-des` y `funkoapp-prod` utilizan motores y volúmenes separados,
aunque las bases se llamen `funkoWeb` en ambos. El entorno también controla
la presentación de errores y la inicialización de datos e imágenes.

Los JSON conservan los valores ficticios locales de esta práctica. MVC también
admite User Secrets (identificador `FunkoPopViews-Mvc-local`) en Development.
Docker obtiene las contraseñas del `.env` de la raíz, que no se publica.
No sustituyas esos valores ficticios por secretos reales en archivos versionados.

MVC ejecuta `InitializeStorage` y `InitializeDatabaseAsync`: en Development
limpia las imágenes y recrea las bases configuradas (`funkoWeb`) con las semillas.
En Production, el arranque normal conserva las bases y no ejecuta sus seeders.
La carga inicial de producción se solicita explícitamente mediante
`Database__InitializeOnly=true` en un contenedor puntual, que termina sin servir
la web. No se eliminan volúmenes de Docker.

La API antigua (`funkoapi-api`) se ha detenido localmente y tiene el reinicio
automático desactivado. No hace falta para MVC ni Razor Pages y no debe arrancarse
con su inicialización destructiva contra las bases de esta web.

## Docker: el mismo arranque para desarrollo y producción

Un único `compose.yaml` contiene MVC, PostgreSQL, MongoDB y Redis. Ambos modos
usan el mismo `.env`. Si no existe, copia `.env.example` sin sobrescribir uno existente.

Selecciona el modo cambiando **las dos líneas juntas** en `.env`:

| Desarrollo | Producción |
| --- | --- |
| `COMPOSE_PROJECT_NAME=funkoapp-des` | `COMPOSE_PROJECT_NAME=funkoapp-prod` |
| `ASPNETCORE_ENVIRONMENT=Development` | `ASPNETCORE_ENVIRONMENT=Production` |

Desde la raíz, el comando de arranque es siempre:

```powershell
docker compose up -d --build
```

Web: **http://localhost:5000**. Para consultar el estado y los mensajes:

```powershell
docker compose ps
docker compose logs -f mvc
```

Para cambiar de modo: ejecuta `docker compose down` **antes de editar `.env`**,
cambia las dos líneas y repite el comando de arranque. No uses `down -v`.
Los dos modos usan los mismos puertos publicados y no se arrancan simultáneamente.

En Development se reinician sus datos e imágenes; en Production se conservan.
Solo una instalación nueva de Production necesita la carga inicial explícita:
**la producción de este equipo ya está sembrada y no debe repetirse**.
Consulta [la guía completa](Doc/DOCKER-PRODUCCION.md) para la primera instalación,
los volúmenes existentes y la opción de ejecutar MVC local con las bases en Docker.

## Pruebas

### Listados MVC: tema 3 hasta el apartado 11

Las nuevas pruebas están en `FunkoPop.Tests/Unit/Controllers` y siguen el ejemplo
[`HomeControllerTests.cs` de 02-ProductosMvc](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/soluciones/02-ProductosMvc/ProductosMvc.Test/Controllers/HomeControllerTests.cs).
Se conserva el procedimiento del profesor: construir el controlador con servicios
simulados, invocar la acción y comprobar el `ViewResult` y su ViewModel.

- `FunkosControllerTests`: listado, búsqueda parcial sin distinguir mayúsculas,
  categoría, combinación de filtros, resultados vacíos, conservación de los
  valores buscados y de todas las opciones de categorías.
- `CategoriasControllerTests`: listado completo y listado vacío.
- NUnit y FluentAssertions, bloques AAA, `Verify` con `Times.Once` para consultas
  y `Times.Never` para las consultas que no deben realizarse.
- No acceden a `funkoWeb`, Redis ni Docker y no necesitan arrancar la web.
- Las pruebas iniciales de listados no cubren integración HTTP, renderizado de vistas ni E2E.
  `AcercaDe.OnGet()` no tiene lógica que justifique una prueba unitaria.

Como regresión de las correcciones de los formularios, `FunkosControllerTests`
también comprueba la categoría precargada por ID, el proveedor y la imagen actual,
los registros inexistentes y los avisos de éxito/error de crear y editar.
Se utiliza `TempDataDictionary`, como en
[`ProductosControllerTests.cs` de 03-ProductosFormularios](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/soluciones/03-ProductosFormularios/ProductosWeb.Test/Controllers/ProductosControllerTests.cs),
solo para probar el comportamiento ya existente. No se añaden funcionalidades
del bloque posterior de formularios a la aplicación. Estos tests invocan las
acciones directamente: no prueban el model binding, el HTML de los desplegables,
la aparición visual de los avisos ni el formato decimal en una petición HTTP.

```powershell
dotnet test FunkoPop.Tests/FunkoPop.Tests.csproj --configuration Release --filter "FullyQualifiedName~FunkoPop.Tests.Unit.Controllers" --logger "trx;LogFileName=mvc-listados.trx"
```

El proyecto de tests referencia MVC y `Microsoft.AspNetCore.App`, como el
[`ProductosMvc.Test.csproj` del profesor](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/soluciones/02-ProductosMvc/ProductosMvc.Test/ProductosMvc.Test.csproj),
sin incorporar nuevos paquetes NuGet. El resultado TRX queda en
`FunkoPop.Tests/TestResults/` (excluido de Git).

Como complemento se han consultado los apartados 2.1 y 2.3 del tema 06 de
Despliegue y 2.3 y 2.4 del tema 07, enlazados al final. Se ha aplicado la revisión
metodológica de `tests-daw` después de consultar las referencias. El contraste de
tests con `LSPlaura/FunkoApiProyecto`, rama `dev`, no pudo hacerse: la API de
contenidos devolvió 404.

### Pruebas existentes de la biblioteca compartida

Se utiliza NUnit y FluentAssertions, con Moq cuando hay que aislar dependencias.
Las pruebas de integración utilizan PostgreSQL y MongoDB reales mediante
Testcontainers, con datos y contenedores de prueba propios.

```powershell
# Unitarias, sin Docker:
dotnet test FunkoPop.Tests/FunkoPop.Tests.csproj --filter "TestCategory!=Integration"

# Integración, con Docker disponible:
docker info
dotnet test FunkoPop.Tests/FunkoPop.Tests.csproj --filter "TestCategory=Integration"

# Suite completa de .NET:
dotnet test FunkoPop.Tests/FunkoPop.Tests.csproj
```

Se conservan los casos de éxito y errores de dominio, listados completos,
persistencia, mapeadores, configuración compartida, caché, almacenamiento,
correo y hub SignalR. No hay colección HTTP ni suite de pruebas de vistas.

## Referencias de clase

- [Tema 1, patrones y organización de carpetas](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-01-2026-2027/blob/main/12-patrones-arquitecturas.md): apartados 12.1, 12.2 y 12.6.
- [Tema 2, arquitectura y pipeline](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/05-arquitectura-pipeline.md): apartados 5.2 y 5.5.
- [Ejemplo del profesor: biblioteca compartida](https://github.com/joseluisgs/TiendaDawWeb-NetCore/blob/main/TiendaDawWeb.Shared/TiendaDawWeb.Shared.csproj) y [registro de servicios](https://github.com/joseluisgs/TiendaDawWeb-NetCore/blob/main/TiendaDawWeb.Shared/Infrastructures/ServicesConfig.cs). Se adapta solo la separación MVC/Razor Pages/Shared; no se incorpora Blazor.
- [Tema 06, pruebas unitarias](https://github.com/joseluisgs/DespliegueAplicacionesWeb-06-2025-2026/blob/master/02-Pruebas-Unitarias.md): 2.1 y 2.3, AAA y NUnit/Moq.
- [Tema 06, integración](https://github.com/joseluisgs/DespliegueAplicacionesWeb-06-2025-2026/blob/master/03-Pruebas-Integracion.md): 3.1 y 3.3, bases reales y Testcontainers para .NET.
- [Tema 07, integración continua](https://github.com/joseluisgs/DespliegueAplicacionesWeb-07-2025-2026/blob/master/02-Integracion-Continua-CI.md): 2.3 y 2.4, ejecución de tests y artefactos. No se ha añadido un pipeline en esta migración.

Los documentos de `Doc/` describen trabajos anteriores y pueden contener
referencias históricas que no corresponden a la estructura actual.
