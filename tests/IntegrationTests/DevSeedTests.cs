using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Hosting.Internal;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data;
using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Tickets;

namespace ServiceDesk.IntegrationTests;

public class DevSeedTests(DatabaseFixture database) : IClassFixture<DatabaseFixture>
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public async Task Seed_refuses_to_run_outside_development(string environment)
    {
        await using var db = database.CreateContext();

        await Assert.ThrowsAsync<InvalidOperationException>(() => DevSeed.RunAsync(db, In(environment)));
    }

    [Fact]
    public async Task Seed_fills_an_empty_database_once_with_consistent_tickets()
    {
        await using var db = database.CreateContext();

        Assert.True(await DevSeed.RunAsync(db, In(Environments.Development)));
        Assert.False(await DevSeed.RunAsync(db, In(Environments.Development)));

        var tickets = await db.Tickets.AsNoTracking().OrderBy(t => t.Number)
            .Include(t => t.Messages).Include(t => t.Events).ToListAsync();
        Assert.Equal(8, tickets.Count);
        Assert.Equal(Enumerable.Range(1001, 8), tickets.Select(t => t.Number));
        Assert.Equal(AccessToken.Hash("dev-ticket-1"), tickets[0].TokenHash);
        Assert.Equal(Enum.GetValues<TicketStatus>(), tickets.Select(t => t.Status).Distinct().Order());
        Assert.Equal(Enum.GetValues<TicketCategory>(), tickets.Select(t => t.Category).Distinct().Order());
        Assert.Equal(Enum.GetValues<TicketPriority>(), tickets.Select(t => t.Priority).Distinct().Order());

        Assert.All(tickets, ticket =>
        {
            // Replaying the history from New must follow the rules and end at the current status.
            var status = TicketStatus.New;
            foreach (var change in ticket.Events.Where(e => e.Type == TicketEventType.StatusChanged)
                .OrderBy(e => e.CreatedAt))
            {
                var next = Enum.Parse<TicketStatus>(change.NewValue!);
                Assert.Equal(status.ToString(), change.OldValue);
                Assert.True(StatusRules.CanChange(status, next));
                status = next;
            }
            Assert.Equal(ticket.Status, status);

            var lastPublic = ticket.Messages.Where(m => !m.IsInternal).MaxBy(m => m.CreatedAt);
            Assert.Equal(lastPublic?.AuthorType != AuthorType.Agent, ticket.UnansweredSince is not null);

            Assert.True(ticket.UpdatedAt <= DateTimeOffset.UtcNow);
        });
    }

    private static HostingEnvironment In(string name) => new() { EnvironmentName = name };
}
