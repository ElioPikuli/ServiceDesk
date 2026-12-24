using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace ServiceDesk.Api.Auth;

/// <summary>
/// Stops other websites from sending requests in a logged-in user's name. Every staff request
/// that can change something must carry a token that only our own pages can read.
/// </summary>
public class CsrfFilter(IAntiforgery antiforgery) : IAsyncAuthorizationFilter
{
    public const string HeaderName = "X-CSRF-Token";

    public async Task OnAuthorizationAsync(AuthorizationFilterContext context)
    {
        // Anonymous endpoints don't act on the login cookie, so there is nothing to forge.
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
            return;

        // Always true for requests that only read, such as GET.
        if (await antiforgery.IsRequestValidAsync(context.HttpContext))
            return;

        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "The CSRF token is missing or not valid.",
        })
        {
            StatusCode = StatusCodes.Status400BadRequest,
            ContentTypes = { "application/problem+json" },
        };
    }
}
