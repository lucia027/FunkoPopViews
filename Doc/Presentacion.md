# Presentación estática de FunkoPop

Solo maquetación: HTML fijo en `.cshtml`, CSS y PNG del diseño aportado.
No se han añadido controladores, servicios, modelos, PageModels, acceso a datos,
JavaScript ni reglas de negocio. La programación queda para Lucia.

## Archivos

- MVC: `Views/Funkos/Index.cshtml`, `Details.cshtml`, `Create.cshtml`,
  `Edit.cshtml` y `Delete.cshtml`.
- MVC: `Views/Categorias/Index.cshtml`.
- Razor Pages: `Pages/AcercaDe.cshtml`, con `@page` y sin PageModel.
- `Views/Funkos/DetailsWithoutImage.cshtml` conserva la variante visual sin foto.
  Es una maqueta de referencia: no necesita una acción propia. Más adelante se
  podrá incorporar su marcado de imagen a `Details` al programar esa vista.
- Ambos layouts tienen cabecera, navegación y pie. No cargan Bootstrap,
  `site.css`, los estilos aislados antiguos del layout ni los scripts de plantilla.
  Los archivos de plantilla se conservan, pero no se enlazan desde el layout.
- Cada aplicación tiene su copia de `wwwroot/css/funkopop.css` y los cinco PNG
  en `wwwroot/imagenes/`. El logo PNG también se usa como favicon.

El CSS y los PNG se copiaron sin modificarlos; se verificó la igualdad de sus
hashes antes de borrar la carpeta de origen. Se mantiene la relación
`../imagenes/figuras-ejemplo-cinnamoroll-pompompurin.png` del CSS.

## Rutas pendientes de programar

No existen todavía `FunkosController` ni `CategoriasController`. Por tanto,
los enlaces MVC siguientes no mostrarán las maquetas hasta que Lucia implemente
las acciones correspondientes:

| Destino del enlace | Vista prevista |
| --- | --- |
| `/Funkos` | `Funkos/Index` |
| `/Categorias` | `Categorias/Index` |
| `/Funkos/Details/1` | `Funkos/Details` |
| `/Funkos/Create` | `Funkos/Create` |
| `/Funkos/Edit/1` | `Funkos/Edit` |
| `/Funkos/Delete/1` | `Funkos/Delete`, solo confirmación visual |

Los identificadores 1–8 del catálogo son ejemplos estáticos, no identificadores
reales de la API. Los enlaces de categorías vuelven al catálogo sin filtrar.
No se ha cambiado `Home/Index`, la página inicial de Razor Pages ni `Program.cs`.

`/AcercaDe` pertenece a Razor Pages y no requiere controlador. La navegación
entre aplicaciones utiliza los perfiles HTTP locales existentes:
MVC `http://localhost:5009` y Razor Pages `http://localhost:5070`.
Son direcciones de desarrollo, no una configuración de despliegue. Para navegar
entre ellas deben estar arrancadas ambas aplicaciones; el backend no es necesario.

## Controles sin funcionalidad

- Buscar y seleccionar categoría no modifican el listado.
- Crear y editar usan un `div` con aspecto de formulario, sin envío siquiera
  al pulsar Intro. Todos sus botones y el de confirmar eliminación tienen
  `type="button"`.
- El selector de archivo es HTML nativo: no sube, procesa ni previsualiza imágenes.
- La tarjeta lateral, los nombres, precios, existencias y categorías son fijos.
- Los asteriscos y el texto de formatos/tamaño de imagen pertenecen al boceto:
  no implementan validaciones ni sustituyen los requisitos reales del backend.

Se aplicó también la revisión visual `CAMBIOS_DTO_FUNKO`: desplegable de
proveedor con ejemplos, retirada de descripción, proveedor en ambos detalles y
confirmación de borrado, y textos de precio, stock e imagen actualizados.
Los campos conservan los nombres HTML `Nombre`, `Categoria`, `Proveedor`,
`Precio`, `Stock` e `Imagen`, sin binding ni envío. Los IDs son texto de ejemplo.
Los intervalos de precio y stock se contrastaron con los DTO existentes, y el
aviso de imagen al editar con `FunkoServices.Update`. No se modificaron esos
archivos ni se añadieron restricciones HTML o validaciones funcionales.

El contenido visual se extrajo de las plantillas `catalog`, `listResults`,
`detail`, `formFunko`, `deleteFunko`, `categories` y `about` del diseño entregado.
No se trasladaron su CRUD, almacenamiento local ni JavaScript. `VistaIA/` se
elimina al terminar por petición expresa de Lucia.

## Material consultado

- [Tema 1, 06-web-dinamica.md, apartados 6.1 y 6.4](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-01-2026-2027/blob/main/06-web-dinamica.md):
  contenido fijo y plantillas `.cshtml`.
- [Tema 2, 04-controladores-mvc.md, apartado 4.1.1](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/04-controladores-mvc.md):
  distingue presentación y controladores de API; no es un ejemplo de layouts web.
- [ProductosFileStorage, Program.cs](https://github.com/joseluisgs/DesarrolloWebEntornosServidor-02-2026-2027/blob/main/soluciones/18-ProductosFileStorage/ProductosTest/Program.cs):
  referencia de archivos estáticos, no de layouts. No se ha cambiado el arranque.
- No se encontró un ejemplo equivalente de layouts MVC/Razor Pages en las
  soluciones consultadas. La guía visual es el diseño aportado y la integración
  mínima utiliza los layouts Razor que ya existían en este proyecto.
- `LSPlaura/FunkoApiProyecto`, rama `dev`, devolvió 404; no se utilizó su contenido.
