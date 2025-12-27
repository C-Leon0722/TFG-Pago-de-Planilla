using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ApiBackend.Utils.OpenApi
{
    public sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
    {
        public Task TransformAsync(OpenApiDocument document, OpenApiDocumentTransformerContext ctx, CancellationToken ct)
        {
            // Components puede seguir siendo clase (OpenApiComponents implementa la interfaz que espera el runtime)
            document.Components ??= new OpenApiComponents();

            // Aquí es donde tronaba: usa el tipo de la propiedad (IDictionary<string, IOpenApiSecurityScheme>)
            if (document.Components.SecuritySchemes is null)
                document.Components.SecuritySchemes = new Dictionary<string, IOpenApiSecurityScheme>();

            if (!document.Components.SecuritySchemes.ContainsKey("BearerAuth"))
            {
                document.Components.SecuritySchemes["BearerAuth"] = new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Name = "Authorization",
                    Description = "Set 'Authorization: Bearer {token}'"
                };
            }

            return Task.CompletedTask;
        }
    }
}
