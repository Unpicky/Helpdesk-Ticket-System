# Frontend Milestone 7

React + TypeScript + Vite frontend for the Helpdesk system.

## Features

- JWT login and requester registration
- Role-based routing and navigation
- Dashboard with ticket groups and filters
- AI-assisted ticket classification on create form
- Ticket details page with:
  - edit (role-dependent)
  - status changes
  - assignment
  - comments
  - attachments (upload/download/delete)
  - AI thread summary
  - AI draft reply generation
- Create ticket page
- Admin panel:
  - users/roles
  - categories
  - SLA settings
  - all tickets view

## Setup

```bash
cd frontend
cp .env.example .env
npm install
npm run dev
```

Default dev URL: `http://localhost:5173`

Ensure backend is running and `VITE_API_BASE_URL` points to API base URL.
AI features also require the FastAPI service from `../ai-service` to be running.
