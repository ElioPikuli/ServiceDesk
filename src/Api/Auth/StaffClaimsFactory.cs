using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Auth;

/// <summary>Turns a user into the identity that authorization checks look at.</summary>
public class StaffClaimsFactory(IOptions<IdentityOptions> options) : IUserClaimsPrincipalFactory<User>
{
    public const string MustChangePassword = "must-change-password";

    public Task<ClaimsPrincipal> CreateAsync(User user)
    {
        var names = options.Value.ClaimsIdentity;
        var identity = new ClaimsIdentity(
            IdentityConstants.ApplicationScheme, names.UserNameClaimType, names.RoleClaimType);
        identity.AddClaim(new Claim(names.UserIdClaimType, user.Id.ToString()));
        identity.AddClaim(new Claim(names.RoleClaimType, user.Role.ToString()));
        identity.AddClaim(new Claim(names.SecurityStampClaimType, user.SecurityStamp ?? ""));
        if (user.MustChangePassword)
            identity.AddClaim(new Claim(MustChangePassword, "true"));

        return Task.FromResult(new ClaimsPrincipal(identity));
    }
}
