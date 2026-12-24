using System.Globalization;
using System.Net;
using System.Net.Sockets;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;

namespace ServiceDesk.Api.Common;

/// <summary>
/// Limits how many requests one address can send. Many phones can share an address on a
/// mobile network, so the limits are well above what one person needs.
/// </summary>
public static class RateLimits
{
    public const string OpenTicket = "open-ticket";
    public const string ViewTicket = "view-ticket";
    public const string Reply = "reply";

    /// <summary>For everything that checks a password.</summary>
    public const string Password = "password";

    public static IServiceCollection AddRateLimits(this IServiceCollection services) =>
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        Math.Ceiling(wait.TotalSeconds).ToString(CultureInfo.InvariantCulture);
                }
                return ValueTask.CompletedTask;
            };

            AddLimit(options, OpenTicket, requests: 10, TimeSpan.FromMinutes(10));
            AddLimit(options, ViewTicket, requests: 60, TimeSpan.FromMinutes(1));
            AddLimit(options, Reply, requests: 10, TimeSpan.FromMinutes(1));
            AddLimit(options, Password, requests: 10, TimeSpan.FromMinutes(1));
        });

    /// <summary>The part of an address that identifies one connection to the internet.</summary>
    public static string AddressKey(IPAddress? address)
    {
        if (address is null)
            return "unknown";
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        // One IPv6 customer usually has a whole /64 range, so counting single addresses
        // would let them avoid the limit.
        return address.AddressFamily == AddressFamily.InterNetworkV6
            ? Convert.ToHexString(address.GetAddressBytes().AsSpan(0, 8))
            : address.ToString();
    }

    private static void AddLimit(RateLimiterOptions options, string policy, int requests, TimeSpan window) =>
        options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            AddressKey(context.Connection.RemoteIpAddress),
            _ => new FixedWindowRateLimiterOptions { PermitLimit = requests, Window = window }));
}
