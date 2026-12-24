using Microsoft.AspNetCore.Authorization;

namespace ServiceDesk.Api.Auth;

/// <summary>Marks the few endpoints that work before a temporary password is replaced.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class AllowTemporaryPasswordAttribute : Attribute;

/// <summary>Requires the user to have replaced the temporary password an admin gave them.</summary>
public class OwnPasswordRequirement : IAuthorizationRequirement;

public class OwnPasswordHandler : AuthorizationHandler<OwnPasswordRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context, OwnPasswordRequirement requirement)
    {
        var endpoint = (context.Resource as HttpContext)?.GetEndpoint();
        if (!context.User.HasClaim(claim => claim.Type == StaffClaimsFactory.MustChangePassword)
            || endpoint?.Metadata.GetMetadata<AllowTemporaryPasswordAttribute>() is not null)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
