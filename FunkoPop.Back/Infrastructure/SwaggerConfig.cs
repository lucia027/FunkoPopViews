using FunkoApi.Back.Swagger;
using Microsoft.OpenApi;

namespace FunkoApi.Back.Infrastructure;

/// <summary>Configura la documentación OpenAPI y Swagger UI sin cambiar el contrato HTTP.</summary>
public static class SwaggerConfig {
    /// <summary>Registra metadatos, comentarios XML y anotaciones de la API pública.</summary>
    public static IServiceCollection AddSwaggerConfiguration(this IServiceCollection services) {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options => {
            options.SwaggerDoc("v1", new OpenApiInfo {
                Title = "Funko API",
                Version = "v1",
                Description = "API REST pública de categorías, funkos y proveedores. " +
                    "Todas las operaciones están disponibles sin iniciar sesión ni enviar tokens. " +
                    "Los errores de dominio usan message, la validación automática usa ValidationProblemDetails " +
                    "y las excepciones usan errorId/status/message/timestamp/path/method; path es un objeto con value y hasValue. " +
                    "La creación y el borrado de Funkos encolan un email: una respuesta correcta no garantiza su entrega. " +
                    "Consultar Doc/Auditoria-Endpoints-OpenAPI.md para las limitaciones detectadas."
            });

            var xmlFile = $"{typeof(SwaggerConfig).Assembly.GetName().Name}.xml";
            var xmlPath = System.IO.Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath)) options.IncludeXmlComments(xmlPath);

            options.EnableAnnotations();
            options.OperationFilter<EndpointDocumentationFilter>();
        });
        return services;
    }
}
