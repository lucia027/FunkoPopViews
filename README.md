# FunkoPopViews

Proyecto de Entorno Servidor de 2.º de DAW: aplicación web de gestión de Funkos
con **ASP.NET Core MVC**, **Razor Pages** y lógica compartida en **.NET 10**.

## Estado actual

- Se ha retirado el proyecto de la API anterior.
- MVC y Razor Pages referencian `FunkoPop.Shared`, sin pasar por una API REST.
- Los listados utilizan `GetAll` y devuelven las colecciones completas.
- Se mantienen los servicios de correo y el hub SignalR en la biblioteca compartida.
- Las aplicaciones web conservan su arranque de plantilla. Su configuración,
  registro de servicios, publicación del hub, manejo de errores y Dockerfile
  se desarrollarán progresivamente en clase.
- Se mantienen las pruebas unitarias y de integración de la lógica compartida.
  Las pruebas de vistas quedan pendientes de lo que enseñe el profesor.

## Proyectos

| Proyecto | Contenido |
| --- | --- |
| `FunkoPop.Mvc` | Controladores MVC, vistas Razor y recursos estáticos. |
| `FunkoPop.RazorPages` | Páginas Razor, PageModels y recursos estáticos. |
| `FunkoPop.Shared` | Dominio, DTOs, errores, mapeadores, servicios, repositorios, datos, caché, almacenamiento, correo, SignalR y configuración reutilizable. |
| `FunkoPop.Tests` | Pruebas de la biblioteca compartida; no depende de un proyecto API. |

La solución conserva el nombre `FunkoApi.slnx`. Los namespaces del código
empiezan por `FunkoPop.Shared`, `FunkoPop.Mvc`, `FunkoPop.RazorPages` y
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
referencian Shared. Esto no inicializa el almacenamiento ni publica las imágenes
automáticamente en las aplicaciones web.

**Atención:** la inicialización compartida heredada recrea las bases en
Development y limpia `uploads`. Hay que revisar ese comportamiento antes de
conectarla al nuevo arranque, especialmente si hay datos que conservar.

## Compilación

Desde la raíz, con el SDK de .NET 10 instalado:

```powershell
dotnet restore FunkoApi.slnx
dotnet build FunkoApi.slnx --no-restore
```

## Aplicaciones web

```powershell
dotnet run --project FunkoPop.RazorPages
# O, para trabajar con MVC:
dotnet run --project FunkoPop.Mvc
```

Estos comandos ejecutan las aplicaciones con su configuración actual de
plantilla; todavía no conectan los servicios compartidos ni las bases de datos.

## Servicios de datos con Docker

`compose.yaml` contiene únicamente PostgreSQL, MongoDB y Redis, con sus
volúmenes y comprobaciones de disponibilidad. No construye ni arranca una
aplicación web.

```powershell
docker compose up -d postgres mongodb redis
docker compose ps
```

Consulta `.env.example` para las variables de infraestructura y configura las
contraseñas localmente. No publiques el `.env` ni credenciales reales.
Los `appsettings` y las conexiones de las aplicaciones web se prepararán
por separado. No se han eliminado ni recreado los volúmenes existentes.

## Pruebas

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
