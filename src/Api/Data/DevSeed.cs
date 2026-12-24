using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ServiceDesk.Api.Common;
using ServiceDesk.Api.Data.Entities;
using ServiceDesk.Api.Tickets;

namespace ServiceDesk.Api.Data;

/// <summary>
/// Invented data for local development. Its password and link tokens are public,
/// so it refuses to run in any other environment.
/// </summary>
public static class DevSeed
{
    public const string Password = "local-dev-only";

    /// <summary>Creates the tables if needed and fills an empty database.</summary>
    /// <returns>False if the database already had data and was left unchanged.</returns>
    public static async Task<bool> RunAsync(AppDbContext db, IHostEnvironment environment)
    {
        if (!environment.IsDevelopment())
            throw new InvalidOperationException("Seed data is only for the Development environment.");

        await db.Database.MigrateAsync();
        if (await db.Users.AnyAsync() || await db.Tickets.AnyAsync())
            return false;

        var admin = CreateUser("מיכל אדמון", "admin@example.com", UserRole.Admin);
        var dana = CreateUser("דנה לביא", "dana@example.com", UserRole.Agent);
        var yossi = CreateUser("יוסי ברק", "yossi@example.com", UserRole.Agent);
        var former = CreateUser("רון שגב", "ron@example.com", UserRole.Agent, active: false);
        db.Users.AddRange(admin, dana, yossi, former);

        // Saved one by one so ticket numbers follow this order.
        foreach (var ticket in CreateTickets(admin, dana, yossi, former))
        {
            db.Tickets.Add(ticket);
            await db.SaveChangesAsync();
        }

        return true;
    }

    private static User CreateUser(string name, string email, UserRole role, bool active = true)
    {
        var user = new User
        {
            Id = Guid.NewGuid(),
            Name = name,
            Role = role,
            Active = active,
            UserName = email,
            NormalizedUserName = email.ToUpperInvariant(),
            Email = email,
            NormalizedEmail = email.ToUpperInvariant(),
            LockoutEnabled = true,
            SecurityStamp = Guid.NewGuid().ToString(),
        };
        user.PasswordHash = new PasswordHasher<User>().HashPassword(user, Password);
        return user;
    }

    private static IEnumerable<Ticket> CreateTickets(User admin, User dana, User yossi, User former)
    {
        yield return new Story(1, daysAgo: 12, "נועה כהן", TicketCategory.Repair,
                "תיקון הליכון שעוצר באמצע אימון",
                "ההליכון נעצר אחרי כעשר דקות ומציג הודעת שגיאה. קניתי אותו לפני שנה בערך.")
            .Assign(former, dana)
            .Status(dana, TicketStatus.InProgress)
            .Reply(dana, "שלום נועה, איזו הודעה מופיעה על המסך?")
            .Status(dana, TicketStatus.WaitingForCustomer)
            .CustomerReply("כתוב E05.")
            .Note(dana, "E05 זו בעיה בחיישן המהירות. יש חיישן במלאי.")
            .Reply(dana, "מדובר בחיישן המהירות. הטכנאי החליף אותו וההליכון מוכן לאיסוף.")
            .Status(dana, TicketStatus.Resolved)
            .Status(dana, TicketStatus.Closed)
            .Ticket;

        yield return new Story(2, daysAgo: 9, "אורי מזרחי", TicketCategory.Return,
                "החזרת נעלי ריצה במידה לא נכונה",
                "הזמנתי מידה 43 והיא קטנה עליי. הנעליים לא היו בשימוש. אפשר להחליף ל-44?")
            .Assign(yossi, yossi)
            .Status(yossi, TicketStatus.InProgress)
            .Reply(yossi, "בטח. מידה 44 במלאי ושמורה עבורך בחנות.")
            .Status(yossi, TicketStatus.Resolved)
            .Ticket;

        yield return new Story(3, daysAgo: 7, "תמר פרץ", TicketCategory.Warranty,
                "אחריות על אופניים: סדק במסגרת",
                "גיליתי סדק ליד צינור הכיסא. האופניים בני שמונה חודשים. האם זה מכוסה באחריות?")
            .Priority(dana, TicketPriority.High)
            .Assign(dana, dana)
            .Status(dana, TicketStatus.InProgress)
            .Note(dana, "לבקש מהלקוחה להפסיק לרכוב עד לבדיקה.")
            .Reply(dana, "שלום תמר, בבקשה לא לרכוב על האופניים עד שנבדוק אותם. מתי נוח לך להביא אותם?")
            .Status(dana, TicketStatus.WaitingForCustomer)
            .Ticket;

        yield return new Story(4, daysAgo: 5, "איתי גולן", TicketCategory.Delivery,
                "המשלוח לא הגיע",
                "המשלוח היה אמור להגיע ביום ראשון ועדיין לא קיבלתי עדכון.")
            .Assign(admin, yossi)
            .Status(yossi, TicketStatus.InProgress)
            .Reply(yossi, "אנחנו בודקים מול חברת המשלוחים ונעדכן.")
            .CustomerReply("יש חדש? אני צריך את הציוד לסוף השבוע.")
            .Ticket;

        yield return new Story(5, daysAgo: 4, "ליאור דהן", TicketCategory.Order,
                "שינוי כתובת בהזמנה",
                "עברתי דירה אחרי שהזמנתי. אפשר לעדכן את הכתובת לפני שהמשלוח יוצא?")
            .Assign(dana, dana)
            .Status(dana, TicketStatus.InProgress)
            .Reply(dana, "הכתובת עודכנה. המשלוח ייצא מחר.")
            .Status(dana, TicketStatus.Resolved)
            .CustomerReply("תודה, אבל מספר הדירה שגוי. צריך להיות 7.")
            .Ticket;

        yield return new Story(6, daysAgo: 3, "שירה אלון", TicketCategory.Repair,
                "החלפת גידים במחבט טניס",
                "נקרע גיד במחבט. כמה עולה החלפה וכמה זמן היא לוקחת?")
            .Ticket;

        yield return new Story(7, daysAgo: 2, "עומר נחום", TicketCategory.Other,
                "שעות פתיחה בחג",
                "האם החנות פתוחה בערב החג?")
            .Priority(yossi, TicketPriority.Low)
            .Ticket;

        yield return new Story(8, daysAgo: 1, "גל שמש", TicketCategory.Warranty,
                "משקולת מתכווננת שלא ננעלת",
                "אחת המשקולות לא ננעלת והפלטות נופלות. זה נראה לי מסוכן.")
            .Priority(admin, TicketPriority.High)
            .Assign(admin, dana)
            .Ticket;
    }

    /// <summary>Builds one ticket's history, a few hours per step, with matching events.</summary>
    private sealed class Story
    {
        private DateTimeOffset _now;

        public Ticket Ticket { get; }

        public Story(int index, int daysAgo, string customer, TicketCategory category,
            string subject, string description)
        {
            _now = DateTimeOffset.UtcNow.AddDays(-daysAgo);
            Ticket = new Ticket
            {
                Id = Guid.NewGuid(),
                TokenHash = AccessToken.Hash($"dev-ticket-{index}"),
                CustomerName = customer,
                Email = $"customer{index}@example.com",
                Phone = $"050-000000{index}",
                Category = category,
                Subject = subject,
                Description = description,
                CreatedAt = _now,
                UpdatedAt = _now,
                UnansweredSince = _now,
            };
        }

        public Story Status(User actor, TicketStatus status)
        {
            Tick();
            ChangeStatus(actor, status);
            return this;
        }

        public Story Priority(User actor, TicketPriority priority)
        {
            Tick();
            AddEvent(actor, TicketEventType.PriorityChanged, Ticket.Priority.ToString(), priority.ToString());
            Ticket.Priority = priority;
            return this;
        }

        public Story Assign(User actor, User agent)
        {
            Tick();
            AddEvent(actor, TicketEventType.AssigneeChanged, Ticket.AssignedAgentId?.ToString(), agent.Id.ToString());
            Ticket.AssignedAgentId = agent.Id;
            return this;
        }

        public Story Reply(User agent, string body)
        {
            AddMessage(agent, body, isInternal: false);
            Ticket.UnansweredSince = null;
            return this;
        }

        public Story Note(User agent, string body)
        {
            AddMessage(agent, body, isInternal: true);
            return this;
        }

        public Story CustomerReply(string body)
        {
            AddMessage(null, body, isInternal: false);
            Ticket.UnansweredSince ??= _now;
            var next = StatusRules.AfterCustomerReply(Ticket.Status);
            if (next != Ticket.Status)
                ChangeStatus(null, next);
            return this;
        }

        private void ChangeStatus(User? actor, TicketStatus status)
        {
            AddEvent(actor, TicketEventType.StatusChanged, Ticket.Status.ToString(), status.ToString());
            Ticket.Status = status;
            Ticket.ClosedAt = status == TicketStatus.Closed ? _now : null;
        }

        private void AddMessage(User? author, string body, bool isInternal)
        {
            Tick();
            Ticket.Messages.Add(new Message
            {
                Id = Guid.NewGuid(),
                AuthorType = author is null ? AuthorType.Customer : AuthorType.Agent,
                AuthorId = author?.Id,
                Body = body,
                IsInternal = isInternal,
                CreatedAt = _now,
            });
        }

        private void AddEvent(User? actor, TicketEventType type, string? oldValue, string? newValue) =>
            Ticket.Events.Add(new TicketEvent
            {
                Id = Guid.NewGuid(),
                ActorId = actor?.Id,
                Type = type,
                OldValue = oldValue,
                NewValue = newValue,
                CreatedAt = _now,
            });

        private void Tick()
        {
            _now = _now.AddHours(2);
            Ticket.UpdatedAt = _now;
        }
    }
}
