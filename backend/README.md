# Backend Milestones 1-4

Skeleton for ASP.NET Core (.NET 8) backend with Clean Architecture layers, PostgreSQL wiring, EF Core model, and initial migration.

## Structure

- `src/Helpdesk.Api` - Web API host
- `src/Helpdesk.Application` - application layer contracts/services
- `src/Helpdesk.Domain` - entities and enums
- `src/Helpdesk.Infrastructure` - EF Core + PostgreSQL integration

## Milestone 2 included

- JWT authentication setup
- Registration and login endpoints
- Role-based authorization policies (`RequesterOnly`, `AgentOnly`, `AdminOnly`)
- Seeded admin account on application start (configurable)

## Milestone 3 included

- Ticket CRUD API
- Ticket assignment endpoint
- Ticket status change endpoint
- Ticket list filters (`status`, `priority`, `overdueOnly`)

## Milestone 4 included

- Comment thread endpoints for tickets
- Comment access checks based on ticket visibility

## Run PostgreSQL

```bash
cd backend
docker compose up -d
```

## Run API

```bash
cd backend/src/Helpdesk.Api
dotnet restore
dotnet run
```

## Apply migration

```bash
cd backend/src/Helpdesk.Api
dotnet ef database update --project ../Helpdesk.Infrastructure --startup-project .
```

## Generate next migrations

```bash
cd backend/src/Helpdesk.Api
dotnet ef migrations add <MigrationName> --project ../Helpdesk.Infrastructure --startup-project . --output-dir Persistence/Migrations
```

Notes:
- `ConnectionStrings:PostgreSql` is set in API appsettings.
- `HelpdeskDbContextFactory` uses `HELPDESK_CONNECTION_STRING` for design-time tooling.
- JWT settings are under `Jwt` section in appsettings.
- Admin seeding settings are under `SeedAdmin` section in appsettings.

## Auth endpoints

- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/users/me` (requires bearer token)
- `GET /api/users` (requires `Admin` role)

## Ticket endpoints

- `GET /api/tickets`
- `GET /api/tickets/{ticketId}`
- `POST /api/tickets` (requires `Requester` role)
- `PUT /api/tickets/{ticketId}`
- `PUT /api/tickets/{ticketId}/assign` (requires `Agent` or `Admin`)
- `PUT /api/tickets/{ticketId}/status`
- `DELETE /api/tickets/{ticketId}`

## Comment endpoints

- `GET /api/tickets/{ticketId}/comments`
- `POST /api/tickets/{ticketId}/comments`

Example register payload:

```json
{
  "email": "requester@helpdesk.local",
  "password": "StrongPass123!"
}
```

Example login payload:

```json
{
  "email": "requester@helpdesk.local",
  "password": "StrongPass123!"
}
```
