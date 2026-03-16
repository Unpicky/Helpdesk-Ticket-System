from fastapi import FastAPI

from app.config import settings
from app.models import (
    ClassifyRequest,
    ClassifyResponse,
    DraftReplyRequest,
    DraftReplyResponse,
    SummarizeRequest,
    SummarizeResponse,
)
from app.ollama_client import OllamaClient, OllamaUnavailableError

app = FastAPI(title="Helpdesk AI Service", version="0.1.0")
ollama_client = OllamaClient(settings)
PRIORITY_VALUES = {"Low", "Medium", "High", "Critical"}


@app.get("/health")
async def health() -> dict[str, str]:
    return {"status": "ok"}


@app.post("/classify", response_model=ClassifyResponse)
async def classify_ticket(payload: ClassifyRequest) -> ClassifyResponse:
    if not settings.ai_enabled:
        return ClassifyResponse(available=False, message="AI service is disabled.")

    categories = [x.strip() for x in payload.categories if x.strip()]
    category_prompt = ", ".join(categories) if categories else "IT Support, Software, Hardware, Access Request, Other"

    system_prompt = (
        "You classify helpdesk tickets.\n"
        "Return strict JSON with keys: category, priority, tags, confidence.\n"
        "priority must be one of: Low, Medium, High, Critical.\n"
        "confidence must be between 0 and 1.\n"
        "tags must be a short list of 1-5 words."
    )

    user_prompt = (
        f"Allowed categories: {category_prompt}\n"
        f"Ticket title: {payload.title}\n"
        f"Ticket description: {payload.description}"
    )

    try:
        result = await ollama_client.generate_json(system_prompt=system_prompt, user_prompt=user_prompt)
    except OllamaUnavailableError as exc:
        return ClassifyResponse(available=False, message=str(exc))

    category = normalize_category(result.get("category"), categories)
    priority = normalize_priority(result.get("priority"))
    tags = normalize_tags(result.get("tags"))
    confidence = normalize_confidence(result.get("confidence"))

    return ClassifyResponse(
        available=True,
        category=category,
        priority=priority,
        tags=tags,
        confidence=confidence,
        message=None,
    )


@app.post("/draft-reply", response_model=DraftReplyResponse)
async def draft_reply(payload: DraftReplyRequest) -> DraftReplyResponse:
    if not settings.ai_enabled:
        return DraftReplyResponse(available=False, message="AI service is disabled.")

    conversation = build_conversation(payload.conversation)
    system_prompt = (
        "You write a draft support reply in English for an internal helpdesk agent.\n"
        "Be concise, actionable, and professional.\n"
        "Include next steps and request missing details if needed."
    )

    user_prompt = (
        f"Ticket title: {payload.ticketTitle}\n"
        f"Ticket description: {payload.ticketDescription}\n"
        f"Conversation:\n{conversation}"
    )

    try:
        draft = await ollama_client.generate_text(system_prompt=system_prompt, user_prompt=user_prompt, temperature=0.3)
    except OllamaUnavailableError as exc:
        return DraftReplyResponse(available=False, message=str(exc))

    return DraftReplyResponse(
        available=True,
        draft=draft,
        confidence=0.65,
        message=None,
    )


@app.post("/summarize", response_model=SummarizeResponse)
async def summarize_thread(payload: SummarizeRequest) -> SummarizeResponse:
    if not settings.ai_enabled:
        return SummarizeResponse(available=False, message="AI service is disabled.")

    conversation = build_conversation(payload.conversation)
    system_prompt = (
        "You summarize helpdesk ticket threads.\n"
        "Return one concise paragraph plus 2-4 bullet points with important facts."
    )

    user_prompt = (
        f"Ticket title: {payload.ticketTitle}\n"
        f"Conversation:\n{conversation}"
    )

    try:
        summary = await ollama_client.generate_text(system_prompt=system_prompt, user_prompt=user_prompt, temperature=0.2)
    except OllamaUnavailableError as exc:
        return SummarizeResponse(available=False, message=str(exc))

    return SummarizeResponse(
        available=True,
        summary=summary,
        message=None,
    )


def normalize_category(raw_value: object, allowed_categories: list[str]) -> str | None:
    if not isinstance(raw_value, str):
        return None

    value = raw_value.strip()
    if not value:
        return None

    if not allowed_categories:
        return value

    by_lower = {item.lower(): item for item in allowed_categories}
    return by_lower.get(value.lower())


def normalize_priority(raw_value: object) -> str | None:
    if not isinstance(raw_value, str):
        return None

    value = raw_value.strip()
    if not value:
        return None

    normalized = value[0].upper() + value[1:].lower()
    return normalized if normalized in PRIORITY_VALUES else None


def normalize_tags(raw_value: object) -> list[str]:
    if not isinstance(raw_value, list):
        return []

    result: list[str] = []
    seen: set[str] = set()

    for item in raw_value:
        if not isinstance(item, str):
            continue

        cleaned = item.strip()
        if not cleaned:
            continue

        key = cleaned.lower()
        if key in seen:
            continue

        seen.add(key)
        result.append(cleaned)

        if len(result) >= 8:
            break

    return result


def normalize_confidence(raw_value: object) -> float | None:
    if isinstance(raw_value, int):
        value = float(raw_value)
    elif isinstance(raw_value, float):
        value = raw_value
    elif isinstance(raw_value, str):
        try:
            value = float(raw_value.strip())
        except ValueError:
            return None
    else:
        return None

    if value < 0:
        return 0.0
    if value > 1:
        return 1.0
    return round(value, 4)


def build_conversation(items: list) -> str:
    if not items:
        return "(no conversation yet)"

    limited = items[-settings.max_context_messages:]
    lines: list[str] = []

    for item in limited:
        role = item.authorRole.strip() if item.authorRole else "Unknown"
        message = item.message.strip() if item.message else ""
        if not message:
            continue

        created_at = f" [{item.createdAt}]" if item.createdAt else ""
        lines.append(f"{role}{created_at}: {message}")

    return "\n".join(lines) if lines else "(no conversation yet)"
