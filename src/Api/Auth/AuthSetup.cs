using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;

namespace ServiceDesk.Api.Auth;

public static class AuthSetup
{
    public static IServiceCollection AddStaffLogin(this IServiceCollection services, IHostEnvironment environment)
    {
        // Safari refuses secure cookies on http://localhost, so only development allows plain HTTP.
        var securePolicy = environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        services.AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // The user name is always the email, which has its own check.
                options.User.AllowedUserNameCharacters = "";

                options.Password.RequiredLength = PasswordRules.MinLength;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;

                options.Lockout.MaxFailedAccessAttempts = 10;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddSignInManager()
            .AddClaimsPrincipalFactory<StaffClaimsFactory>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme)
            .AddCookie(IdentityConstants.ApplicationScheme, options =>
            {
                options.Cookie.Name = "servicedesk-login";
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = securePolicy;
                options.ExpireTimeSpan = TimeSpan.FromHours(12);
                options.SlidingExpiration = true;

                // This is an API, so it answers with a status code instead of a login page.
                options.Events.OnRedirectToLogin = context => Refuse(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Refuse(context, StatusCodes.Status403Forbidden);
                options.Events.OnValidatePrincipal = CheckUserAsync;
            });

        // The default policy covers every controller, see MapControllers in Program.cs.
        services.AddAuthorizationBuilder().SetDefaultPolicy(new AuthorizationPolicyBuilder()
            .RequireAuthenticatedUser()
            .AddRequirements(new OwnPasswordRequirement())
            .Build());
        services.AddSingleton<IAuthorizationHandler, OwnPasswordHandler>();

        services.AddAntiforgery(options =>
        {
            options.HeaderName = CsrfFilter.HeaderName;
            options.Cookie.Name = "servicedesk-csrf";
            options.Cookie.SecurePolicy = securePolicy;
        });

        services.AddDataProtection()
            .SetApplicationName("ServiceDesk")
            .PersistKeysToDbContext<AppDbContext>();

        return services;
    }

    // Runs on every request that has a login cookie. Reading the user each time means that
    // disabling an agent or changing a role or password takes effect at once.
    private static async Task CheckUserAsync(CookieValidatePrincipalContext context)
    {
        var signIn = context.HttpContext.RequestServices.GetRequiredService<SignInManager<User>>();
        var user = await signIn.ValidateSecurityStampAsync(context.Principal);
        if (user is { Active: true })
        {
            context.ReplacePrincipal(await signIn.CreateUserPrincipalAsync(user));
            return;
        }

        context.RejectPrincipal();
        await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
    }

    private static Task Refuse(RedirectContext<CookieAuthenticationOptions> context, int statusCode)
    {
        context.Response.StatusCode = statusCode;
        return Task.CompletedTask;
    }
}
