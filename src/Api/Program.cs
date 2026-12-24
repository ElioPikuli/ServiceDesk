using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Auth;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;

var builder = WebApplication.CreateBuilder(args);

// These logs contain request addresses, and a customer's address contains their private token.
// "None" also removes the address from the scope attached to every other log line.
builder.Logging.AddFilter("Microsoft.AspNetCore.Hosting.Diagnostics", LogLevel.None);

builder.Services
    .AddControllers(options =>
    {
        options.Filters.Add<CsrfFilter>();
        // Validation errors use the same field names as the JSON, such as "customerName".
        options.ModelMetadataDetailsProviders.Add(new SystemTextJsonValidationMetadataProvider());
    })
    .AddJsonOptions(options =>
    {
        UseEnumNames(options.JsonSerializerOptions);
        // Keeps internal type names out of error responses.
        options.AllowInputFormatterExceptionMessages = false;
    });
// The OpenAPI document reads these options rather than the controllers' options.
builder.Services.ConfigureHttpJsonOptions(options => UseEnumNames(options.SerializerOptions));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddRateLimits();
builder.Services.AddStaffLogin(builder.Environment);

// The connection string is read when the context is first used, not at startup,
// so tests can replace it with their own database.
builder.Services.AddDbContext<AppDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("Database")));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", timeout: TimeSpan.FromSeconds(5));

var app = builder.Build();

// "dotnet run --project src/Api -- --seed" prepares a local database and exits.
if (args.Contains("--seed"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var seeded = await DevSeed.RunAsync(
        scope.ServiceProvider.GetRequiredService<AppDbContext>(), app.Environment);
    Console.WriteLine(seeded ? "Seed data added." : "The database already has data. Nothing changed.");
    return;
}

// "dotnet run --project src/Api -- --create-admin EMAIL NAME" creates the first admin and exits.
var createAdmin = Array.IndexOf(args, "--create-admin");
if (createAdmin >= 0)
{
    await using var scope = app.Services.CreateAsyncScope();
    var (password, error) = await FirstAdmin.CreateAsync(
        scope.ServiceProvider.GetRequiredService<UserManager<User>>(),
        args.ElementAtOrDefault(createAdmin + 1) ?? "",
        string.Join(' ', args.Skip(createAdmin + 2)));
    Console.WriteLine(error ?? $"Admin created. Temporary password, shown only now: {password}");
    Environment.ExitCode = error is null ? 0 : 1;
    return;
}

// Errors and empty 4xx/5xx responses are returned as problem details.
app.UseExceptionHandler(new ExceptionHandlerOptions
{
    // A request the server cannot accept, such as one that is too large, is the sender's error.
    StatusCodeSelector = exception => exception is BadHttpRequestException badRequest
        ? badRequest.StatusCode
        : StatusCodes.Status500InternalServerError,
});
app.UseStatusCodePages();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapOpenApi();
// Every controller needs a login unless it is marked [AllowAnonymous].
app.MapControllers().RequireAuthorization();
app.MapHealthChecks("/health");

app.Run();

static void UseEnumNames(JsonSerializerOptions options) =>
    options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
