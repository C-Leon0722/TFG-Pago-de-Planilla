using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace ApiBackend.Utils.OpenApi
{
    public sealed class RequireAuthOperationTransformer : IOpenApiOperationTransformer
    {
        public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext ctx, CancellationToken ct)
        {
            var meta = ctx.Description?.ActionDescriptor?.EndpointMetadata;
            if (meta is null) return Task.CompletedTask;

            var requiresAuth = meta.OfType<IAuthorizeData>().Any() && !meta.OfType<IAllowAnonymous>().Any();
            if (!requiresAuth) return Task.CompletedTask;

            operation.Security ??= new List<OpenApiSecurityRequirement>();
            operation.Security.Add(
                new OpenApiSecurityRequirement
                {

                });

            return Task.CompletedTask;
        }
    }
}
