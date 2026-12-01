using FunkoPop.Shared.Infrastructure;
using FunkoPop.Shared.Services.Email;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();

// Registrar la infraestructura, los servicios compartidos y los datos iniciales.
builder.Services
    .AddDatabases(builder.Configuration)
    .AddRepositories(builder.Configuration)
    .AddCache(builder.Configuration)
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

// Solo en Development: recrear las bases con los datos iniciales en cada arranque.
await app.InitializeDatabaseAsync();

// Copiar las imágenes iniciales solo si faltan, sin vaciar ni sobrescribir uploads.
var seedImagesPath = Path.Combine(AppContext.BaseDirectory, "SeedImages", "funkos");
var funkoImagesPath = Path.Combine(app.Environment.WebRootPath, "uploads", "funkos");
Directory.CreateDirectory(funkoImagesPath);
if (Directory.Exists(seedImagesPath))
{
    foreach (var source in Directory.GetFiles(seedImagesPath))
    {
        var destination = Path.Combine(funkoImagesPath, Path.GetFileName(source));
        if (!File.Exists(destination)) File.Copy(source, destination);
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
// Publicar también las imágenes que se añadan a uploads durante la ejecución.
app.UseStaticFiles();
app.UseRouting();

app.MapStaticAssets();

app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Funkos}/{action=Index}/{id?}")
    .WithStaticAssets();
app.MapRazorPages()
    .WithStaticAssets();


app.Run();
