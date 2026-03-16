# Backend Milestones 1-9 (API Side)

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

## Milestone 5 included

- Local filesystem attachment storage
- Attachment upload, list, download and delete endpoints
- File type and file size validation via configuration

## Milestone 6 included

- Admin endpoints for user role management
- Admin category management
- Admin all-tickets view with filters
- SLA settings management
- Ticket auto-fill of SLA due dates based on priority defaults

## Milestone 9 included

- AI integration endpoints in API (`AIController`)
- HTTP integration with external FastAPI AI service
- Graceful fallback (`available=false`) when AI service is disabled/unavailable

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

## Run tests

```bash
cd backend/tests/Helpdesk.Api.IntegrationTests
dotnet test
```

## Runtime note (.NET)

If you see an error like "Framework: Microsoft.NETCore.App, version 8.0.xx" not found,
clean and rebuild after setting project runtime patch behavior:

```bash
cd backend/src/Helpdesk.Api
dotnet clean
dotnet build
```

## Run AI service (optional)

```bash
cd ai-service
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env
uvicorn app.main:app --host 0.0.0.0 --port 8000 --reload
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
- Attachment storage settings are under `Attachments` section in appsettings.
- AI integration settings are under `AiService` section in appsettings.
- Frontend CORS origins are under `Cors:AllowedOrigins` section.

## Auth endpoints

- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/users/me` (requires bearer token)
- `GET /api/users` (requires `Admin` role)

## Ticket endpoints

- `GET /api/tickets`
- `GET /api/tickets/categories`
- `GET /api/tickets/{ticketId}`
- `POST /api/tickets` (requires `Requester` role)
- `PUT /api/tickets/{ticketId}`
- `PUT /api/tickets/{ticketId}/assign` (requires `Agent` or `Admin`)
- `PUT /api/tickets/{ticketId}/status`
- `DELETE /api/tickets/{ticketId}`

## Comment endpoints

- `GET /api/tickets/{ticketId}/comments`
- `POST /api/tickets/{ticketId}/comments`

## Attachment endpoints

- `GET /api/tickets/{ticketId}/attachments`
- `POST /api/tickets/{ticketId}/attachments` (multipart/form-data, field: `file`)
- `GET /api/tickets/{ticketId}/attachments/{attachmentId}`
- `DELETE /api/tickets/{ticketId}/attachments/{attachmentId}`

## Admin endpoints (Admin role)

- `GET /api/admin/users`
- `PUT /api/admin/users/{userId}/role`
- `GET /api/admin/categories`
- `POST /api/admin/categories`
- `PUT /api/admin/categories/{categoryId}`
- `DELETE /api/admin/categories/{categoryId}`
- `GET /api/admin/tickets`
- `GET /api/admin/sla-settings`
- `PUT /api/admin/sla-settings/{priority}`

## AI endpoints

- `POST /api/ai/classify`
- `POST /api/ai/tickets/{ticketId}/draft-reply`
- `POST /api/ai/tickets/{ticketId}/summarize`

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
