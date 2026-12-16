using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Services.Email;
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
    
    // Registrar la localización y la carpeta de recursos.
    builder.Services.AddAppLocalization();

    // Alojar MVC y Razor Pages con localización de vistas.
    builder.Services.AddControllersWithViews(options => {
            // Textos de los errores automáticos de conversión de campos.
            var mensajes = options.ModelBindingMessageProvider;
            mensajes.SetAttemptedValueIsInvalidAccessor((_, campo) => $"El valor del campo {campo} no es válido.");
            mensajes.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "El valor introducido no es válido.");
            mensajes.SetUnknownValueIsInvalidAccessor(campo => $"El valor del campo {campo} no es válido.");
            mensajes.SetNonPropertyUnknownValueIsInvalidAccessor(() => "El valor introducido no es válido.");
            mensajes.SetValueIsInvalidAccessor(_ => "El valor introducido no es válido.");
            mensajes.SetValueMustNotBeNullAccessor(_ => "Este campo es obligatorio.");
            mensajes.SetValueMustBeANumberAccessor(campo => $"El campo {campo} debe ser un número.");
            mensajes.SetNonPropertyValueMustBeANumberAccessor(() => "Introduce un número válido.");
            mensajes.SetMissingBindRequiredValueAccessor(campo => $"El campo {campo} es obligatorio.");
            mensajes.SetMissingKeyOrValueAccessor(() => "Falta un dato obligatorio.");
            mensajes.SetMissingRequestBodyRequiredValueAccessor(() => "No se han recibido los datos de la solicitud.");
        })
        .AddViewLocalization()
        .AddDataAnnotationsLocalization();
    builder.Services.AddRazorPages()
        .AddViewLocalization()
        .AddDataAnnotationsLocalization();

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

    // Solo sustituye los textos de Identity; conserva sus reglas y códigos de error.
    builder.Services.AddScoped<Microsoft.AspNetCore.Identity.IdentityErrorDescriber,
        FunkoPop.Mvc.Infrastructure.EspanyolIdentityErrorDescriber>();

    // Dependencias que ya utiliza el servicio de Funkos.
    builder.Services.AddSignalR();
    builder.Services.AddSingleton<EmailQueueService>();
    // Procesar el correo existente en modo simulado, sin envíos SMTP reales.
    builder.Services.AddScoped<IEmailService, MemoryEmailService>();
    builder.Services.AddHostedService<EmailBackgroundWorker>();

    // Construir la aplicación una vez registrados los servicios.
    var app = builder.Build();

    app.InitializeStorage(builder.Configuration);
    await app.InitializeDatabaseAsync();
    
    // Activar la compresión antes del manejo de errores, los estáticos y las vistas.
    // El navegador indica los formatos admitidos mediante Accept-Encoding.
    app.UseResponseCompressionConfig();

    if (!app.Environment.IsDevelopment()) {
        app.UseExceptionHandler("/Error");
        app.UseHsts();
    }

    // Fijar la cultura de la petición antes del enrutamiento y las vistas.
    app.UseAppLocalization();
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
