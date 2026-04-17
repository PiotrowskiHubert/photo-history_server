using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace photo_history_server.Infrastructure.Swagger;

/// <summary>
/// Swagger operation filter that adds the Bearer security requirement
/// only to endpoints that actually require authorization, and marks
/// anonymous endpoints with a visible note in the description.
/// </summary>
public class AuthorizationOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // Collect [Authorize] / [AllowAnonymous] from method + controller
        var methodAttributes = context.MethodInfo
            .GetCustomAttributes(true);
        var controllerAttributes = context.MethodInfo.DeclaringType?
            .GetCustomAttributes(true) ?? Array.Empty<object>();

        var hasAllowAnonymous = methodAttributes.OfType<AllowAnonymousAttribute>().Any()
                                || controllerAttributes.OfType<AllowAnonymousAttribute>().Any();

        var hasAuthorize = methodAttributes.OfType<AuthorizeAttribute>().Any()
                           || controllerAttributes.OfType<AuthorizeAttribute>().Any();

        // If method is explicitly [AllowAnonymous] → no lock, add 🔓 note
        if (hasAllowAnonymous)
        {
            operation.Security = new List<OpenApiSecurityRequirement>();
            operation.Description = PrependBadge("🌐 **Public** – no authentication required.", operation.Description);
            return;
        }

        // If [Authorize] is present → add lock + note with roles if specified
        if (hasAuthorize)
        {
            var roles = methodAttributes.OfType<AuthorizeAttribute>()
                .Concat(controllerAttributes.OfType<AuthorizeAttribute>())
                .Where(a => !string.IsNullOrEmpty(a.Roles))
                .SelectMany(a => a.Roles!.Split(','))
                .Select(r => r.Trim())
                .Distinct()
                .ToList();

            operation.Security = new List<OpenApiSecurityRequirement>
            {
                new()
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference
                            {
                                Type = ReferenceType.SecurityScheme,
                                Id = "Bearer"
                            }
                        },
                        roles
                    }
                }
            };

            var badge = roles.Count > 0
                ? $"🔒 **Requires authentication** (roles: {string.Join(", ", roles)})."
                : "🔒 **Requires authentication**.";

            operation.Description = PrependBadge(badge, operation.Description);
        }
    }

    private static string PrependBadge(string badge, string? existingDescription)
    {
        return string.IsNullOrWhiteSpace(existingDescription)
            ? badge
            : $"{badge}\n\n{existingDescription}";
    }
}

