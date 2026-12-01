# Docker: desarrollo y producción con el mismo comando

Hay un único `compose.yaml` y un único `.env`, ambos en la raíz.
MVC es el único proceso web; incluye Shared y las páginas de `Pages/`.
Se mantienen las rutas de almacenamiento preparadas por la compañera:
semillas en `AppContext.BaseDirectory/SeedImages` y subidas en `wwwroot/uploads`.

## Preparación

Arranca Docker Desktop con contenedores Linux. Solo si todavía no existe `.env`:

```powershell
Copy-Item .env.example .env
```

No sobrescribas un `.env` que ya funciona. No lo publiques ni compartas su contenido.
Los usuarios y contraseñas deben coincidir con los de los volúmenes existentes;
cambiar el `.env` no cambia las credenciales guardadas en las bases.

## Elegir el entorno

Cambia **estas dos líneas juntas** en `.env`:

| Desarrollo | Producción |
| --- | --- |
| `COMPOSE_PROJECT_NAME=funkoapp-des` | `COMPOSE_PROJECT_NAME=funkoapp-prod` |
| `ASPNETCORE_ENVIRONMENT=Development` | `ASPNETCORE_ENVIRONMENT=Production` |

MVC rechaza una combinación incompatible antes de inicializar datos o imágenes.
No utilices `-p` para cambiar el grupo al margen de esta configuración.
Una variable del mismo nombre definida en PowerShell puede prevalecer sobre
`.env`: no mantengas variables de entorno antiguas seleccionando otro grupo o modo.

## Arrancar: el mismo comando en ambos modos

Desde la raíz:

```powershell
docker compose up -d --build
```

Abre **http://localhost:5000**. MVC, PostgreSQL, MongoDB y Redis se ejecutan en Docker.
La misma imagen sirve para ambos modos: el entorno se pasa al arrancar, no al compilar.

```powershell
docker compose ps
docker compose logs -f mvc
```

Los puertos de MVC y las bases se publican en el propio equipo (`127.0.0.1`).
Redis no usa contraseña en esta simulación. No arranques la API antigua.

## Cambiar de entorno

1. **Antes de editar `.env`**, detén el entorno seleccionado:

   ```powershell
   docker compose down
   ```

2. Cambia las dos líneas de selección de `.env`.
3. Vuelve a ejecutar:

   ```powershell
   docker compose up -d --build
   ```

Se para antes de cambiar porque ambos modos usan los mismos puertos publicados.
No uses `down -v`, `down --volumes` ni borres volúmenes.

## Datos e imágenes

- **Development:** cada arranque de MVC borra y siembra sus bases y limpia sus imágenes.
- **Production:** los arranques normales no ejecutan seeders de bases. Se conservan
  ediciones, borrados y subidas. Solo se copian las imágenes semilla que faltan,
  sin sobrescribir las existentes; una imagen semilla borrada físicamente puede
  recuperarse al reiniciar, pero eso no recrea su registro en la base.
- Cada grupo selecciona sus propios volúmenes de PostgreSQL, MongoDB, Redis y subidas.
  Las dos bases pueden llamarse `funkoWeb` porque están en motores/volúmenes separados.
- El Compose declara ambos juegos de volúmenes, pero cada servicio monta solo
  el del grupo seleccionado. No montes el mismo volumen de base en dos motores en marcha.
- Haz copias de seguridad de las bases y de las imágenes: persistencia no es backup.

### Solo en una instalación nueva de Production

La carga inicial sigue siendo un paso explícito **una sola vez**, no un paso de
cada arranque. Selecciona Production en `.env` y ejecuta:

```powershell
docker compose build mvc
docker compose run --rm -e Database__InitializeOnly=true mvc
```

Si termina correctamente, arranca normalmente con `docker compose up -d --build`.
La carga crea el esquema si falta, siembra primero proveedores y después categorías
y Funkos, y termina sin iniciar el servidor HTTP. Rechaza catálogos con datos,
incluidos los borrados lógicos. No repitas este paso al cambiar de modo o actualizar.

El sembrado entre ambas bases no es una transacción conjunta. Si falla, revisa el
error antes de continuar: puede quedar una carga parcial que requiera revisión manual.
`EnsureCreatedAsync` no actualiza esquemas existentes: un cambio futuro del modelo
necesita preparar aparte la actualización de la base sin eliminarla.

### Volúmenes existentes del equipo de Lucia

El `.env` local conserva las variables `DEV_*_VOLUME` y `PROD_*_VOLUME` con sus
nombres históricos (`funkoapiproyecto_*` y `funkopop-prod_*`). Están declarados
como externos para conservar los datos, sin copiarlos ni renombrarlos. No cambies
esas variables al alternar los dos modos. No hacen falta en una instalación nueva.
La producción de este equipo ya está sembrada: **no repitas la carga inicial**.

Antes de arrancar los grupos nuevos, detén los contenedores anteriores. El cambio
de archivos no detiene ni elimina automáticamente los grupos antiguos.

## MVC fuera de Docker (opcional)

Para desarrollar con el depurador en Windows, puedes arrancar solo sus dependencias
y después MVC local. Hazlo únicamente con `funkoapp-des` y `Development` seleccionados:

```powershell
docker compose up -d postgres mongodb redis
dotnet run --project FunkoPop.Mvc
```

No ejecutes al mismo tiempo MVC local y MVC Docker de desarrollo sobre las mismas
bases: ambos reinicializan sus datos. Los perfiles locales fijan Development;
editar el `.env` por sí solo no cambia el entorno de `dotnet run` ni carga sus valores.
No apuntes MVC local a los servicios del grupo de producción.

## Alcance y referencias

Esto es una simulación local de producción. No configura dominio, HTTPS público,
proxy ni copias de seguridad automáticas. El contenedor escucha HTTP en 8080.

- Profesor, tema 2: [29-docker.md, apartados 29.4.1 y 29.5](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/29-docker.md):
  aplicación y dependencias en un Compose, variables y volúmenes.
- Profesor, tema 2: [25-perfiles.md, apartados 25.4 y 25.11](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/25-perfiles.md)
  y tema 3: [20-configuracion-entornos.md, apartados 20.1 y 20.4](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/20-configuracion-entornos.md):
  selección de entorno y prioridad de configuración.
- Modelo principal de inicialización: [DatabaseInitializationExtensions.cs de 04-ProductosFicheros](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/soluciones/04-ProductosFicheros/ProductosWeb.Shared/Infrastructures/DatabaseInitializationExtensions.cs):
  scope, `EnsureCreatedAsync` y seeders. Su ejemplo no siembra en producción:
  la carga puntual y la protección de grupos son adaptaciones de este proyecto.
- Se conserva el Dockerfile por fases, siguiendo el [tema 3, apartado 25](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-03-2026-2027/blob/main/25-docker-despliegue.md).
- FunkoApiProyecto, rama `dev`: la API de GitHub devolvió 404. El contraste con la
  práctica anterior se realizó con el README adjuntado por Lucia, secciones
  «Inicio rápido» y «Despliegue con Docker», no con código remoto inaccesible.
  A diferencia del antiguo Compose fijado en Development, aquí ambos modos son seleccionables.
