using FunkoPop.Shared.Config;
using Path = System.IO.Path;

namespace FunkoPop.Shared.Infrastructure;

/// <summary>
/// Extensiones para preparar el directorio de almacenamiento de imágenes.
/// </summary>
public static class StorageInitializationExtensions {
    
    /// <summary>
    /// Prepara el almacenamiento y copia las imágenes iniciales.
    /// En Development reinicia el contenido; en otros entornos conserva los archivos existentes.
    /// </summary>
    /// <param name="app">Aplicación de la que se obtienen las rutas del entorno.</param>
    /// <param name="configuration">Configuración de la app.</param>
    public static void InitializeStorage(this WebApplication app, IConfiguration configuration) {
        var storageSettings = configuration
            .GetSection(StorageSettings.SectionName)
            .Get<StorageSettings>() ?? new StorageSettings();

        var rootPath = app.Environment.WebRootPath ?? app.Environment.ContentRootPath;
        var uploadPath = string.IsNullOrWhiteSpace(storageSettings.UploadPath)
            ? "uploads"
            : storageSettings.UploadPath;
        var storagePath = Path.Combine(rootPath, uploadPath);
        var sourceSeedPath = Path.Combine(AppContext.BaseDirectory, "SeedImages");

        if (!Directory.Exists(sourceSeedPath)) {
            throw new DirectoryNotFoundException(
                $"No se encontró la carpeta de imágenes iniciales: {sourceSeedPath}");
        }

        Directory.CreateDirectory(storagePath);

        if (app.Environment.IsDevelopment()) {
            app.Logger.LogInformation("Development: limpiando el almacenamiento de imágenes en {Path}", storagePath);

            foreach (var file in Directory.GetFiles(storagePath)) {
                File.Delete(file);
            }

            foreach (var directory in Directory.GetDirectories(storagePath)) {
                Directory.Delete(directory, recursive: true);
            }
        }

        foreach (var (key, domainFolderName) in storageSettings.Folders) {
            var seedDirectory = Path.Combine(sourceSeedPath, domainFolderName);
            if (!Directory.Exists(seedDirectory)) {
                app.Logger.LogWarning("No existe la carpeta de imágenes iniciales para {Nombre}: {Path}", key, seedDirectory);
                continue;
            }

            var targetDirectory = Path.Combine(storagePath, domainFolderName);
            Directory.CreateDirectory(targetDirectory);
            CopyMissingFiles(seedDirectory, targetDirectory);

            app.Logger.LogInformation("Imágenes iniciales preparadas para {Nombre} en {Path}", key, targetDirectory);
        }
    }

    /// <summary>
    /// Copia recursivamente solo los archivos que aún no existen en su carpeta de destino.
    /// </summary>
    private static void CopyMissingFiles(string sourceDir, string targetDir) {
        foreach (var sourceFile in Directory.GetFiles(sourceDir)) {
            var destinationFile = Path.Combine(targetDir, Path.GetFileName(sourceFile));
            if (!File.Exists(destinationFile)) {
                File.Copy(sourceFile, destinationFile);
            }
        }

        foreach (var subDir in Directory.GetDirectories(sourceDir)) {
            var destSubDir = Path.Combine(targetDir, Path.GetFileName(subDir));
            Directory.CreateDirectory(destSubDir);
            CopyMissingFiles(subDir, destSubDir);
        }
    }
}
