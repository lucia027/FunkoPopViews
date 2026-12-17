
param(
    [Alias("p")]
    [string[]]$Project = @(),

    [Alias("e")]
    [string]$EnvFile = "",

    [Alias("l")]
    [switch]$List,

    [Alias("c")]
    [switch]$Clear,

    [Alias("h")]
    [switch]$Help,

    [Parameter(Position = 0, ValueFromRemainingArguments = $true)]
    [string[]]$Arguments = @()
)

$ErrorActionPreference = "Stop"

# --------------------------------------------------
# AYUDA
# --------------------------------------------------

function Show-Help {
    @"
Uso: .\manage-secrets.ps1 [OPCIONES] [CLAVE] [VALOR]

Gestor CLI de .NET User Secrets sincronizado desde un archivo .env.

OPCIONES:
  -p, -Project RUTA       Ruta al archivo .csproj (se puede repetir).
  -e, -EnvFile RUTA       Ruta al archivo .env.
  -l, -List               Muestra los secretos configurados.
  -c, -Clear              Limpia todos los secretos.
  -h, -Help               Muestra esta ayuda.

EJEMPLOS:

  # 1. Leer .env e inyectar en proyectos detectados
  .\manage-secrets.ps1

  # 2. Leer un archivo .env específico
  .\manage-secrets.ps1 -EnvFile .env.local

  # 3. Inyectar en múltiples proyectos
  .\manage-secrets.ps1 `
    -Project src/FunkoWeb/FunkoWeb.csproj `
    -Project tests/FunkoWeb.Tests/FunkoWeb.Tests.csproj

  # 4. Guardar un secreto individual
  .\manage-secrets.ps1 -Project src/FunkoWeb/FunkoWeb.csproj Postgres:Password Patata1

  # 5. Listar secretos
  .\manage-secrets.ps1 -Project src/FunkoWeb/FunkoWeb.csproj -List

  # 6. Limpiar secretos
  .\manage-secrets.ps1 -Project src/FunkoWeb/FunkoWeb.csproj -Clear
"@ | Write-Host
}

# --------------------------------------------------
# VALIDACIONES INICIALES
# --------------------------------------------------

if ($Help) {
    Show-Help
    exit 0
}

# Comprobar que dotnet está disponible
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    Write-Host "❌ Error: No se encontró el comando dotnet." -ForegroundColor Red
    exit 1
}

# Determinar acción
$Action = "set"

if ($List) {
    $Action = "list"
}

if ($Clear) {
    $Action = "clear"
}

# --------------------------------------------------
# DETECTAR ARCHIVO .ENV
# --------------------------------------------------

if ([string]::IsNullOrWhiteSpace($EnvFile)) {

    if (Test-Path ".env" -PathType Leaf) {
        $EnvFile = ".env"
    }
    elseif (Test-Path ".env.Development" -PathType Leaf) {
        $EnvFile = ".env.Development"
    }
}

# --------------------------------------------------
# DETECTAR PROYECTOS AUTOMÁTICAMENTE
# --------------------------------------------------

if ($Project.Count -eq 0) {

    $Project = @(
    Get-ChildItem -Path "." -Filter "*.csproj" -File -Recurse |
            Where-Object {
                $RelativePath = [System.IO.Path]::GetRelativePath(
                        (Get-Location).Path,
                        $_.FullName
                )

                ($RelativePath.Split([IO.Path]::DirectorySeparatorChar).Count -le 3)
            } |
            Select-Object -ExpandProperty FullName
    )

    if ($Project.Count -eq 0) {
        Write-Host "❌ Error: No se encontraron proyectos .csproj." -ForegroundColor Red
        exit 1
    }
}

# --------------------------------------------------
# ARGUMENTOS POSICIONALES
# --------------------------------------------------

$PositionalArgs = @($Arguments | Where-Object { $_ -ne $null })

# --------------------------------------------------
# PROCESAR PROYECTOS
# --------------------------------------------------

foreach ($Proj in $Project) {

    Write-Host ""
    Write-Host "--------------------------------------------------"
    Write-Host "⚙️ Procesando proyecto: $Proj" -ForegroundColor Cyan
    Write-Host "--------------------------------------------------"

    if (-not (Test-Path $Proj -PathType Leaf)) {
        Write-Host "❌ No se encontró el proyecto: $Proj" -ForegroundColor Red
        exit 1
    }

    # Inicializar User Secrets
    & dotnet user-secrets init --project "$Proj" *> $null

    if ($LASTEXITCODE -ne 0) {
        Write-Host "❌ Error inicializando User Secrets en $Proj" -ForegroundColor Red
        exit 1
    }

    switch ($Action) {

        # ------------------------------------------
        # LIMPIAR SECRETOS
        # ------------------------------------------

        "clear" {

            Write-Host "🧹 Limpiando secretos..." -ForegroundColor Yellow

            & dotnet user-secrets clear --project "$Proj"

            if ($LASTEXITCODE -ne 0) {
                Write-Host "❌ Error limpiando secretos." -ForegroundColor Red
                exit 1
            }

            Write-Host "✅ Secretos eliminados correctamente." -ForegroundColor Green
        }

        # ------------------------------------------
        # LISTAR SECRETOS
        # ------------------------------------------

        "list" {

            Write-Host "📋 Secretos configurados:" -ForegroundColor Cyan

            & dotnet user-secrets list --project "$Proj"

            if ($LASTEXITCODE -ne 0) {
                Write-Host "❌ Error listando secretos." -ForegroundColor Red
                exit 1
            }
        }

        # ------------------------------------------
        # GUARDAR SECRETOS
        # ------------------------------------------

        "set" {

            # --------------------------------------
            # CARGAR DESDE ARCHIVO .ENV
            # --------------------------------------

            if ($PositionalArgs.Count -eq 0) {

                if ($EnvFile -and (Test-Path $EnvFile -PathType Leaf)) {

                    Write-Host "📄 Cargando fuente de la verdad desde: $EnvFile" -ForegroundColor Cyan

                    Get-Content $EnvFile | ForEach-Object {

                        $line = $_.Trim()

                        # Ignorar líneas vacías y comentarios
                        if ($line -and -not $line.StartsWith("#")) {

                            # Separar clave y valor por el primer =
                            $parts = $line -split '=', 2

                            if ($parts.Count -eq 2) {

                                $k = $parts[0].Trim().Replace("__", ":")
                                $v = $parts[1].Trim().Trim('"').Trim("'")

                                # Evitar claves vacías
                                if ([string]::IsNullOrWhiteSpace($k)) {
                                    return
                                }

                                # No mostrar el valor del secreto
                                Write-Host " 🔑 Configurando: $k" -ForegroundColor Green

                                & dotnet user-secrets set "$k" "$v" --project "$Proj" *> $null

                                if ($LASTEXITCODE -ne 0) {
                                    throw "Error guardando el secreto '$k' en el proyecto '$Proj'."
                                }
                            }
                        }
                    }

                    Write-Host "✅ Secretos de $EnvFile inyectados correctamente." -ForegroundColor Green
                }
                else {

                    Write-Host "❌ Error: No se encontró ningún archivo .env." -ForegroundColor Red
                    Write-Host "Usa -EnvFile para especificar uno." -ForegroundColor Yellow

                    exit 1
                }
            }

            # --------------------------------------
            # GUARDAR SECRETO INDIVIDUAL
            # --------------------------------------

            elseif ($PositionalArgs.Count -eq 2) {

                $Key = $PositionalArgs[0]
                $Value = $PositionalArgs[1]

                $FormattedKey = $Key.Replace("__", ":")

                Write-Host "🔑 Guardando secreto individual: $FormattedKey" -ForegroundColor Green

                & dotnet user-secrets set "$FormattedKey" "$Value" --project "$Proj" *> $null

                if ($LASTEXITCODE -ne 0) {
                    Write-Host "❌ Error guardando el secreto." -ForegroundColor Red
                    exit 1
                }

                Write-Host "✅ Secreto guardado correctamente." -ForegroundColor Green
            }

            else {

                Write-Host "❌ Error: Indica CLAVE y VALOR, o pasa un archivo .env." -ForegroundColor Red
                exit 1
            }
        }
    }
}

Write-Host ""
Write-Host "🎉 Operación finalizada correctamente." -ForegroundColor Green