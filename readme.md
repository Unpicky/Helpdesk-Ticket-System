# AI-Assisted Helpdesk Ticket System

A full-stack internal helpdesk platform with role-based workflows, SLA tracking, file attachments, and optional AI assistance.

## Overview

This project provides a company-style support system where:

- Requesters create and track tickets
- Agents process and resolve tickets
- Admins manage users, categories, and SLA settings
- AI features can assist with classification and drafting (optional)

If the AI service is down, core ticket workflows continue to work.

## Architecture

```text
React + TypeScript (Frontend)
            |
            v
ASP.NET Core Web API (.NET 8)
      |                 |
      v                 v
PostgreSQL         Python FastAPI AI Service
                          |
                          v
                        Ollama
```

## Repository Structure

```text
.
├── frontend/      # React + Vite app
├── backend/       # ASP.NET Core API + EF Core + PostgreSQL
├── ai-service/    # FastAPI service for optional AI features
├── TESTING.md     # Manual testing checklist
└── readme.md
```

## Tech Stack

### Backend

- ASP.NET Core Web API (.NET 8)
- Entity Framework Core
- PostgreSQL
- JWT Authentication

### Frontend

- React
- TypeScript
- Vite
- Axios

### AI Service

- Python
- FastAPI
- HTTPX
- Ollama API

## Core Features

### Authentication and Roles

- JWT-based login and registration
- Role-based authorization
- Roles: `Requester`, `Agent`, `Admin`

### Ticket Management

- Create, view, update, and delete tickets
- Assignment to agents
- Status workflow (`New`, `InProgress`, `Resolved`, `Closed`)
- Category and priority support

### Collaboration

- Threaded comments per ticket
- File attachments (upload, list, download, delete)

### SLA

- SLA settings by priority
- Due-date tracking
- Overdue filtering

### Admin Panel

- User role management
- Category management
- SLA settings management
- Global ticket queue view

### Optional AI Assistant

- Ticket classification (`category`, `priority`, `tags`, `confidence`)
- Draft reply generation
- Thread summarization

## Quick Start

### 1. Start PostgreSQL

```bash
cd backend
docker compose up -d
```

### 2. Run Backend API

```bash
cd backend/src/Helpdesk.Api
dotnet restore
dotnet ef database update --project ../Helpdesk.Infrastructure --startup-project .
dotnet run
```

Backend URLs (default):

- `https://localhost:7204/swagger`
- `http://localhost:5204/health`

### 3. Run Frontend

```bash
cd frontend
npm install
npm run dev
```

Frontend URL (default):

- `http://localhost:5173`

### 4. Run AI Service (optional)

```bash
cd ai-service
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env
uvicorn app.main:app --host 0.0.0.0 --port 8000 --reload
```

AI service URL:

- `http://localhost:8000/health`

## Default Admin Account

When admin seeding is enabled (default dev config):

- Email: `admin@helpdesk.local`
- Password: `Admin123!`

Change this for non-local environments.

## Environment Variables

### Backend (`backend/.env.example`)

Key settings include:

- `ConnectionStrings__PostgreSql`
- `Jwt__Issuer`, `Jwt__Audience`, `Jwt__SigningKey`
- `SeedAdmin__Enabled`, `SeedAdmin__Email`, `SeedAdmin__Password`
- `AiService__Enabled`, `AiService__BaseUrl`, `AiService__TimeoutSeconds`
- `Cors__AllowedOrigins__0`

### Frontend (`frontend/.env.example`)

- `VITE_API_BASE_URL` (default: `http://localhost:5204`)

### AI Service (`ai-service/.env.example`)

- `AI_ENABLED`
- `OLLAMA_BASE_URL`
- `OLLAMA_MODEL`
- `REQUEST_TIMEOUT_SECONDS`
- `MAX_CONTEXT_MESSAGES`

## API Summary

### Auth

- `POST /api/auth/register`
- `POST /api/auth/login`

### Users

- `GET /api/users/me`
- `GET /api/users` (Admin)

### Tickets

- `GET /api/tickets`
- `GET /api/tickets/categories`
- `GET /api/tickets/{ticketId}`
- `POST /api/tickets`
- `PUT /api/tickets/{ticketId}`
- `PUT /api/tickets/{ticketId}/assign`
- `PUT /api/tickets/{ticketId}/status`
- `DELETE /api/tickets/{ticketId}`

### Comments

- `GET /api/tickets/{ticketId}/comments`
- `POST /api/tickets/{ticketId}/comments`

### Attachments

- `GET /api/tickets/{ticketId}/attachments`
- `POST /api/tickets/{ticketId}/attachments`
- `GET /api/tickets/{ticketId}/attachments/{attachmentId}`
- `DELETE /api/tickets/{ticketId}/attachments/{attachmentId}`

### Admin

- `GET /api/admin/users`
- `PUT /api/admin/users/{userId}/role`
- `GET /api/admin/categories`
- `POST /api/admin/categories`
- `PUT /api/admin/categories/{categoryId}`
- `DELETE /api/admin/categories/{categoryId}`
- `GET /api/admin/tickets`
- `GET /api/admin/sla-settings`
- `PUT /api/admin/sla-settings/{priority}`

### AI

- `POST /api/ai/classify`
- `POST /api/ai/tickets/{ticketId}/draft-reply`
- `POST /api/ai/tickets/{ticketId}/summarize`

## Testing

### Backend integration tests

```bash
cd backend/tests/Helpdesk.Api.IntegrationTests
dotnet test
```

Expected baseline: `total: 5, failed: 0, succeeded: 5`

### Manual smoke test

See [TESTING.md](./TESTING.md) for a short checklist.

## Troubleshooting

- If `dotnet test` reports a lock on `Helpdesk.Api.exe`, stop any running API process and retry.
- If browser preflight/CORS issues appear after config changes, restart API and hard refresh (`Ctrl+F5`).
- If frontend install fails with `ERESOLVE` peer dependency conflict, use a temporary workaround:

```bash
npm install --legacy-peer-deps
```

## Notes

- AI is optional by design.
- Production hardening should include secure secrets management, stricter CORS, and replacing default seeded admin credentials.
