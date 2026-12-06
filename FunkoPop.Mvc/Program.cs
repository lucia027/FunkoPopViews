using System.Globalization;
using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Services.Email;
using Microsoft.AspNetCore.Localization;
using Serilog;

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

    builder.Services.AddControllersWithViews();
    builder.Services.AddRazorPages();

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

    if (!app.Environment.IsDevelopment()) {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    app.UseRequestLocalization();
    app.UseSerilogRequestLogging();
    app.UseHttpsRedirection();
    // Publicar también las imágenes que se añadan a uploads durante la ejecución.
    app.UseStaticFiles();
    app.UseRouting();
    app.UseAuthentication();
    app.UseAuthorization();
    app.UseSession();

    app.MapStaticAssets();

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
