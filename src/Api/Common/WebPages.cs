using Microsoft.AspNetCore.StaticFiles;

namespace ServiceDesk.Api.Common;

/// <summary>
/// Serves the built front end from the wwwroot folder, so the app has one address. The folder
/// exists only in the Docker image. In development, Vite serves the pages.
/// </summary>
public static class WebPages
{
    // Pages may load scripts, styles and images only from this app, and no other site may show
    // them in a frame. If text from a customer ever ended up in a page as code, it would not run.
    private const string ContentSecurityPolicy =
        "default-src 'self'; base-uri 'none'; object-src 'none'; form-action 'self'; frame-ancestors 'none'";

    private static readonly StaticFileOptions Files = new() { OnPrepareResponse = SetCaching };

    public static void UseWebPages(this WebApplication app)
    {
        app.Use((context, next) =>
        {
            // Set at the last moment, because an error clears headers that were set earlier.
            context.Response.OnStarting(() =>
            {
                var headers = context.Response.Headers;
                headers.ContentSecurityPolicy = ContentSecurityPolicy;
                headers.XContentTypeOptions = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                return Task.CompletedTask;
            });
            return next(context);
        });
        app.UseStaticFiles(Files);
    }

    public static void MapWebPages(this WebApplication app)
    {
        // An unknown API address is an error, not a page.
        app.MapFallback("/api/{**path}", () => Results.NotFound());

        // Every other address without a file extension belongs to the front end, which decides
        // what to show, including its own "page not found".
        app.MapFallbackToFile("index.html", Files);
    }

    private static void SetCaching(StaticFileResponseContext file)
    {
        // Vite puts a hash of the content in the names under /assets, so a new version is a new
        // file. Everything else must be checked each time, or users would keep an old version.
        file.Context.Response.Headers.CacheControl = file.Context.Request.Path.StartsWithSegments("/assets")
            ? "public, max-age=31536000, immutable"
            : "no-cache";
    }
}
