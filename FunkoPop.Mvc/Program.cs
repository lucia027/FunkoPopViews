using System.Globalization;
using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Services.Email;
using Microsoft.AspNetCore.Localization;
using Serilog;

// Punto de entrada: registra los servicios compartidos, inicializa los datos
// según el entorno y configura el conducto HTTP de MVC y Razor Pages.
Console.OutputEncoding = System.Text.Encoding.UTF8;

// Registrar también los errores que se produzcan antes de cargar la configuración.
Log.Logger = new LoggerConfiguration()
    .MinimumLevel.Information()
    .WriteTo.Console(
        outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}{NewLine}{Exception}")
    .CreateLogger();

try {
    var builder = WebApplication.CreateBuilder(args);

    Log.Logger = new LoggerConfiguration()
        .ReadFrom.Configuration(builder.Configuration)
        .Enrich.FromLogContext()
        .Enrich.WithProperty("Environment", builder.Environment.EnvironmentName)
        .CreateLogger();

    // Los ILogger<T> y las llamadas a Log escriben mediante el mismo proveedor.
    builder.Host.UseSerilog(Log.Logger);

    Log.Information("Iniciando FunkoApp MVC");

    // Evitar que Development limpie los volúmenes del grupo de producción.
    var deploymentProject = builder.Configuration["Deployment:ProjectName"];
    if (!string.IsNullOrEmpty(deploymentProject)
        && !(deploymentProject == "funkoapp-des" && builder.Environment.IsDevelopment())
        && !(deploymentProject == "funkoapp-prod" && builder.Environment.IsProduction())) {
        throw new InvalidOperationException(
            "Configuración incompatible: usa funkoapp-des con Development o funkoapp-prod con Production.");
    }

    // Alojar controladores con vistas MVC y páginas Razor en la misma aplicación.
    builder.Services.AddControllersWithViews();
    builder.Services.AddRazorPages();

    // Usar los formatos españoles de números y fechas en las peticiones.
    var spanishCulture = new CultureInfo("es-ES");
    builder.Services.Configure<RequestLocalizationOptions>(options =>
    {
        options.DefaultRequestCulture = new RequestCulture(spanishCulture);
        options.SupportedCultures = [spanishCulture];
        options.SupportedUICultures = [spanishCulture];
    });

    // Registrar la infraestructura, los servicios compartidos y los datos iniciales.
    builder.Services
        .AddDatabases(builder.Configuration)
        .AddIdentityConfiguration(builder.Configuration, builder.Environment)
        .AddRepositories(builder.Configuration)
        .AddCache(builder.Configuration)
        // Registrar Gzip con nivel Fastest, también para HTTPS.
        .AddResponseCompressionConfig()
        // Registrar la política de caché de salida del catálogo.
        .AddOutputCacheConfig()
        .AddSessionState(".FunkoPop.Session")
        .AddStorage(builder.Configuration)
        .AddServices()
        .AddSeeders(builder.Configuration);

    // Dependencias que ya utiliza el servicio de Funkos.
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<EmailQueueService>();
    // Procesar el correo existente en modo simulado, sin envíos SMTP reales.
    builder.Services.AddScoped<IEmailService, MemoryEmailService>();
    builder.Services.AddHostedService<EmailBackgroundWorker>();

    // Construir la aplicación una vez registrados los servicios.
    var app = builder.Build();

    // La carga inicial de producción es una ejecución puntual, no el servidor web.
    var initializeOnly = builder.Configuration.GetValue<bool>("Database:InitializeOnly");
    if (initializeOnly && !app.Environment.IsProduction()) {
        throw new InvalidOperationException("La carga inicial puntual requiere el entorno Production.");
    }

    app.InitializeStorage(builder.Configuration);
    await app.InitializeDatabaseAsync();

    if (initializeOnly) {
        Log.Information("Carga inicial terminada. No se inicia el servidor web");
        await app.DisposeAsync();
        return;
    }

    // Activar la compresión antes del manejo de errores, los estáticos y las vistas.
    // El navegador indica los formatos admitidos mediante Accept-Encoding.
    app.UseResponseCompressionConfig();

    if (!app.Environment.IsDevelopment()) {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    app.UseRequestLocalization();
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    // Publicar también las imágenes que se añadan a uploads durante la ejecución.
    app.UseStaticFiles();
    // Resolver la ruta, identificar al usuario y comprobar sus permisos.
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();

    // Activar la caché después de comprobar la identidad y los permisos.
    app.UseOutputCacheConfig();

    // Habilitar la sesión antes de ejecutar controladores y páginas.
    app.UseSession();

    app.MapStaticAssets();

    // Publicar el catálogo como ruta inicial y las páginas Razor del proyecto.
    app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Funkos}/{action=Index}/{id?}")
        .WithStaticAssets();
    app.MapRazorPages()
        .WithStaticAssets();

    Log.Information("Configuración completada. Iniciando el servidor web");
    app.Run();
} catch (Exception ex) {
    Log.Fatal(ex, "FunkoApp MVC ha terminado de forma inesperada");
    throw;
} finally {
    Log.CloseAndFlush();
}
