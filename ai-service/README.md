# AI Service (Milestone 8)

FastAPI service that provides optional AI helper endpoints for the helpdesk system.

Endpoints:

- `POST /classify`
- `POST /draft-reply`
- `POST /summarize`
- `GET /health`

If Ollama is unavailable, endpoints return `available=false` and an explanatory message.

## Setup

```bash
cd ai-service
python -m venv .venv
source .venv/bin/activate
pip install -r requirements.txt
cp .env.example .env
uvicorn app.main:app --host 0.0.0.0 --port 8000 --reload
```

## Environment

- `AI_ENABLED` - enables/disables AI calls
- `OLLAMA_BASE_URL` - Ollama API URL (default: `http://localhost:11434`)
- `OLLAMA_MODEL` - Ollama model name (default: `llama3`)
- `REQUEST_TIMEOUT_SECONDS` - timeout for Ollama requests
- `MAX_CONTEXT_MESSAGES` - max conversation messages sent to the model
