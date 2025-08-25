using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System;

public class RoleAuthorizeAttribute : Attribute, IAuthorizationFilter
{
    private readonly string[] _roles;

    public RoleAuthorizeAttribute(params string[] roles)
    {
        _roles = roles;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // Récupère l'utilisateur connecté depuis le contexte (exemple : JWT claims, session, etc.)
        var user = context.HttpContext.User;

        if (!user.Identity?.IsAuthenticated ?? true)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        // Vérifier si l'utilisateur a un rôle parmi ceux autorisés
        var hasRole = false;
        foreach (var role in _roles)
        {
            if (user.IsInRole(role))
            {
                hasRole = true;
                break;
            }
        }

        if (!hasRole)
        {
            context.Result = new ForbidResult();
        }
    }
}
