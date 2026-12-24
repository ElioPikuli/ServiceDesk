# ServiceDesk

A support ticket system for small businesses. Customers send requests, and staff handle them until they are closed.

> **Status: planning.** There is no working code yet. The list below describes what the first version will do.

## Planned for the first version

- **Customers** open a ticket through a public form, without an account, and follow it through a private link.
- **Agents** log in, reply, write internal notes, assign tickets, and change status and priority.
- **Admins** also manage agent accounts and can permanently delete tickets.
- The interface is in Hebrew, right to left, and works on a phone.

## Planned stack

| Part | Choice |
| --- | --- |
| API | C#, ASP.NET Core on .NET 10, Entity Framework Core |
| Database | PostgreSQL |
| Front end | React, TypeScript, Vite |
| Tests | xUnit, integration tests against a real PostgreSQL container |
| CI | GitHub Actions |

Setup instructions, screenshots and an architecture overview will be added as the app is built.
