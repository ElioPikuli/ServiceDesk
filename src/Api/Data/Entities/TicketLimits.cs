namespace ServiceDesk.Api.Data.Entities;

/// <summary>Maximum text lengths, shared by the database and the API's validation.</summary>
public static class TicketLimits
{
    public const int CustomerName = 100;
    public const int Email = 254;
    public const int Phone = 30;
    public const int Subject = 200;
    public const int Description = 5000;
    public const int MessageBody = 5000;
}
