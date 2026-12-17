# Guía Completa de Uso: Script de Gestión de .NET User Secrets

El script de automatización `manage-secrets` ha sido diseñado para resolver la gestión de configuraciones sensibles en entornos de desarrollo local en proyectos .NET. Actúa como un puente entre una **única fuente de la verdad** (un archivo `.env` o `.env.Development`) y el sistema local de **User Secrets** de la interfaz de línea de comandos de .NET (`dotnet user-secrets`), permitiendo que múltiples desarrolladores utilicen las mismas variables sin riesgo de subir credenciales al repositorio de control de versiones.

---

## 1. Propósito y Filosofía de Diseño

En el desarrollo de software colaborativo con .NET, incluir contraseñas de bases de datos, claves API o credenciales de usuarios de prueba en el archivo `appsettings.json` representa una vulnerabilidad de seguridad, ya que este archivo se sube habitualmente al repositorio Git.

Para evitar el almacenamiento de información sensible en el código fuente, la plataforma .NET provee la herramienta **User Secrets**. Sin embargo, la CLI nativa exige ejecutar comandos individuales por cada variable y por cada proyecto `.csproj` (`dotnet user-secrets set "Clave" "Valor"`).

Este script automatiza este proceso garantizando los siguientes principios:

* **Única fuente de la verdad (*Single Source of Truth*)**: Todas las credenciales locales se definen en un único archivo de entorno (`.env` o `.env.Development`).
* **Seguridad en el control de versiones**: Las credenciales locales se almacenan en el perfil de usuario del sistema operativo fuera del árbol del proyecto, previniendo fugas accidentales en Git.
* **Sincronización multi-proyecto**: Permite inyectar las variables en un solo proyecto o en todos los proyectos `.csproj` de la solución simultáneamente con un único comando.
* **Cero código acoplado**: El código C# continúa leyendo la configuración de manera neutral mediante la interfaz genérica `IConfiguration`.

---

## 2. Arquitectura y Funcionamiento del Script

El script automatiza el ciclo de vida de la configuración local realizando las siguientes tareas secuenciales:

1. **Localización de la fuente de datos**: Busca automáticamente el archivo `.env` o `.env.Development` en la raíz del proyecto si no se especifica una ruta mediante parámetros.
2. **Descubrimiento de proyectos**: Escanea el árbol de directorios hasta una profundidad de 3 niveles para identificar todos los archivos `.csproj` existentes si no se pasan rutas explícitas.
3. **Inicialización automática**: Ejecuta internamente `dotnet user-secrets init` en cada proyecto identificado para garantizar que el elemento `<UserSecretsId>` esté presente en el archivo `.csproj`.
4. **Transformación y filtrado**: Procesa el archivo de entorno línea por línea, ignorando comentarios y líneas en blanco, y convirtiendo el delimitador de entornos (`__`) a la sintaxis jerárquica de .NET (`:`).
5. **Inyección en almacenamiento local**: Aplica cada variable en la ruta de almacenamiento de secretos del usuario (`secrets.json`).

---

## 3. Estructura del Archivo `.env`

El script lee archivos con formato estándar clave-valor. Para representar secciones anidadas compatibles con la jerarquía de `appsettings.json`, se utiliza la convención del **doble guion bajo (`__`)**.

### Ejemplo de archivo `.env.Development`:

```env
# Configuración de Bases de Datos
Postgres__Password=Patata!
MongoDb__Password=Patata2!

# Usuarios para Pruebas E2E y Seeder
Admin__Email=admin@funkopop.com
Admin__Password=TuPasswordSegura123!
User__Email=user@funkopop.com
User__Password=Test1234!
```

---

## 4. Mapeo Automático de Claves (`__` a `:`)

En el ecosistema .NET, las variables de entorno del sistema operativo utilizan el doble guion bajo (`__`) como sustituto de los dos puntos (`:`) para representar objetos anidados, debido a que algunos sistemas operativos o consolas no permiten los dos puntos en los nombres de las variables.

El script realiza esta conversión de forma transparente durante el proceso de lectura:

| Sintaxis en el archivo `.env` | Transformación del Script | Estructura resultante en `IConfiguration` |
| :--- | :--- | :--- |
| `Postgres__Password` | `Postgres:Password` | `Configuration["Postgres:Password"]` |
| `MongoDb__Password` | `MongoDb:Password` | `Configuration["MongoDb:Password"]` |
| `Admin__Email` | `Admin:Email` | `Configuration["Admin:Email"]` |
| `User__Password` | `User:Password` | `Configuration["User:Password"]` |

---

## 5. Referencia de Parámetros y Comandos

El script acepta parámetros opcionales tanto en su versión de PowerShell (`manage-secrets.ps1`) como en su versión de Bash (`manage-secrets.sh`):

| Parámetro (PowerShell) | Parámetro (Bash) | Descripción |
| :--- | :--- | :--- |
| `-p`, `-Project` | `-p`, `--project` | Especifica la ruta a un archivo `.csproj`. Admite múltiples proyectos. |
| `-e`, `-EnvFile` | `-e`, `--env-file` | Especifica la ruta a un archivo `.env` personalizado. |
| `-l`, `-List` | `-l`, `--list` | Muestra la lista de secretos configurados en los proyectos. |
| `-c`, `-Clear` | `-c`, `--clear` | Elimina todos los secretos almacenados en los proyectos indicados. |
| `-h`, `-Help` | `-h`, `--help` | Muestra el menú de ayuda y ejemplos de uso. |
| `CLAVE` `VALOR` | `CLAVE` `VALOR` | Asigna manualmente un secreto individual sin leer el archivo `.env`. |

---

## 6. Casos de Uso y Comandos Frecuentes

### 6.1. Inyección automática desde el archivo `.env` por defecto

Si el archivo `.env` o `.env.Development` se encuentra en la misma carpeta que el script, no se requieren parámetros:

```powershell
.\manage-secrets.ps1
```

### 6.2. Inyección usando un archivo de entorno personalizado

```powershell
.\manage-secrets.ps1 -e .env.local
```

### 6.3. Especificar proyectos concretos de la solución

```powershell
.\manage-secrets.ps1 -p src/FunkoWeb/FunkoWeb.csproj, tests/FunkoWeb.Tests/FunkoWeb.Tests.csproj
```

### 6.4. Consultar los secretos guardados en la máquina local

```powershell
.\manage-secrets.ps1 -l
```

### 6.5. Asignar o modificar una variable individual

```powershell
.\manage-secrets.ps1 Postgres:Password NuevaClave123!
```

### 6.6. Limpiar los secretos almacenados

```powershell
.\manage-secrets.ps1 -c
```

---

## 7. Solución de Problemas y Permisos en PowerShell

Si al ejecutar el script en Windows PowerShell se muestra el mensaje de error *"El archivo no se puede cargar porque la ejecución de scripts está deshabilitada en este sistema"*, se debe a la política de ejecución por defecto del sistema operativo.

Para habilitar temporalmente la ejecución de scripts en la sesión actual de PowerShell, ejecute el siguiente comando:

```powershell
Set-ExecutionPolicy -ExecutionPolicy Unrestricted -Scope Process
```

Una vez ejecutada esta orden en la terminal activa, el script `.\manage-secrets.ps1` se ejecutará correctamente.
