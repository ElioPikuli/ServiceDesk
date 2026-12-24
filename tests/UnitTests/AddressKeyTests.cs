using System.Net;
using ServiceDesk.Api.Common;

namespace ServiceDesk.UnitTests;

public class AddressKeyTests
{
    [Theory]
    [InlineData("203.0.113.1", "203.0.113.2", false)]
    [InlineData("203.0.113.1", "::ffff:203.0.113.1", true)]
    [InlineData("2001:db8:0:1::1", "2001:db8:0:1:ffff::9", true)]
    [InlineData("2001:db8:0:1::1", "2001:db8:0:2::1", false)]
    public void Addresses_of_one_connection_share_a_limit(string first, string second, bool same) =>
        Assert.Equal(same, Key(first) == Key(second));

    private static string Key(string address) => PublicRateLimits.AddressKey(IPAddress.Parse(address));
}
