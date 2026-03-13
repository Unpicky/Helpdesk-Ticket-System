# AI-Assisted Helpdesk Ticket System

## Project Goal

This project implements a web-based Helpdesk Ticket System for internal company support.

Employees can create support tickets, and support agents can process them. The system includes ticket lifecycle management, roles, SLA tracking, and optional AI assistance.

The goal is to build a clean, enterprise-style architecture suitable for a professional software project.

## Important for AI Agents (Codex)

You are helping implement this system under human supervision. Follow these rules strictly:

- Do **not** generate the entire project at once.
- Work step-by-step.
- Wait for confirmation before moving to the next module.
- Prefer clean architecture and maintainable code.
- Ask when requirements are unclear.
- Development should proceed in incremental milestones.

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
- Ollama API

### Database

- PostgreSQL

## Architecture Style

Clean Architecture / Layered

## System Architecture

```text
React Frontend
      │
      ▼
ASP.NET Core Web API
      │
      ├── PostgreSQL
      │
      └── AI Service (Python FastAPI)
              │
              └── Ollama
```

AI must be optional. If the AI service is unavailable, the system must continue working.

## Core Features

### Authentication

- JWT login
- User registration
- Role-based access

Roles:

- Requester
- Agent
- Admin

### Ticket Management

- Create ticket
- Edit ticket
- Assign ticket
- Change status
- Add comments
- Upload attachments

Ticket statuses:

- New
- InProgress
- Resolved
- Closed

### Ticket Fields

Each ticket must contain:

- Title
- Description
- Category
- Priority
- Status
- CreatedAt
- UpdatedAt
- RequesterId
- AssignedAgentId

### Ticket Categories

Example categories:

- IT Support
- Software
- Hardware
- Access Request
- Other

### Priority Levels

- Low
- Medium
- High
- Critical

### SLA Tracking

Each ticket can have SLA parameters:

- First response time
- Resolution deadline

System must track:

- Overdue tickets
- Response times

### Ticket Conversation Thread

Each ticket supports comments.

Comment fields:

- Author
- Message
- Timestamp
- Optional attachment

### File Attachments

Tickets can include attachments.

Allowed examples:

- Images
- PDF
- Logs

Storage can initially be local filesystem.

### Admin Panel

Admin must be able to:

- Manage users
- Manage categories
- View all tickets
- Adjust SLA settings

## AI Features (Optional)

AI is **not** core functionality. It acts as a helper.

### AI Capabilities

1. Ticket Classification

Input:

- ticket title
- ticket description

Output:

- category
- priority
- tags
- confidence score

2. Draft Reply

Input:

- ticket text
- conversation thread

Output:

- suggested reply draft

Agent must approve before sending.

3. Thread Summary

Input:

- full ticket conversation

Output:

- short summary

Useful for long tickets.

## AI Service (Python)

Use FastAPI.

Endpoints:

- `POST /classify`
- `POST /draft-reply`
- `POST /summarize`

The AI service communicates with Ollama.

Example models:

- mistral
- llama3
- phi

## Backend Modules

ASP.NET project structure should be organized.

Example:

```text
backend/
├── Controllers
├── Services
├── Repositories
├── Models
├── DTOs
├── Middleware
├── Auth
└── AIIntegration
```

Important controllers:

- AuthController
- TicketsController
- CommentsController
- UsersController
- AdminController
- AIController

## Database Schema (Initial)

Tables:

- Users
- Tickets
- Comments
- Attachments
- Categories

### Users table

- Id
- Email
- PasswordHash
- Role
- CreatedAt

### Tickets table

- Id
- Title
- Description
- CategoryId
- Priority
- Status
- RequesterId
- AssignedAgentId
- CreatedAt
- UpdatedAt

### Comments table

- Id
- TicketId
- AuthorId
- Message
- CreatedAt

### Attachments table

- Id
- TicketId
- FilePath
- UploadedAt

## Frontend Pages

React app should contain:

- Login page
- Ticket dashboard
- Ticket details page
- Create ticket page
- Admin panel

### Ticket Dashboard

Shows:

- My Tickets
- Assigned Tickets
- Overdue Tickets
- Filters

## Development Roadmap

Codex must follow this development order.

1. Create backend skeleton.
   - ASP.NET project
   - basic folders
   - PostgreSQL connection
   - EF migrations
2. Implement authentication.
   - JWT
   - user login
   - role middleware
3. Ticket CRUD API.
4. Comments system.
5. Attachments.
6. Admin features.
7. React frontend.
8. AI service.
9. AI integration.

## Coding Guidelines

Follow these rules:

- Clean code
- Small controllers
- Use services for logic
- Use DTOs
- Validate input
- Use async methods
- Log important events

## Testing

Basic tests should include:

- authentication
- ticket creation
- ticket assignment
- comment posting

## Important

AI features must never break the main system.

If AI service fails:

- system must continue normally
- AI simply returns unavailable

## Project Goal Summary

The system should simulate a real internal helpdesk platform used by companies.

Key goals:

- clear architecture
- clean backend
- role system
- ticket workflow
- optional AI support
