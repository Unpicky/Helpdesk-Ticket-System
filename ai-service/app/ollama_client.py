import json
from typing import Any

import httpx

from app.config import Settings


class OllamaUnavailableError(Exception):
    pass


class OllamaClient:
    def __init__(self, settings: Settings) -> None:
        self._settings = settings
        self._base_url = settings.ollama_base_url.rstrip("/")
        self._model = settings.ollama_model
        self._timeout = max(5.0, settings.request_timeout_seconds)

    async def generate_json(self, system_prompt: str, user_prompt: str) -> dict[str, Any]:
        prompt = f"{system_prompt}\n\n{user_prompt}"

        payload = {
            "model": self._model,
            "prompt": prompt,
            "stream": False,
            "format": "json",
            "options": {
                "temperature": 0.2
            }
        }

        data = await self._post_generate(payload)
        raw = str(data.get("response", "")).strip()

        if not raw:
            raise OllamaUnavailableError("Ollama returned an empty response.")

        parsed = self._safe_json_parse(raw)
        if not isinstance(parsed, dict):
            raise OllamaUnavailableError("Ollama JSON response is invalid.")

        return parsed

    async def generate_text(self, system_prompt: str, user_prompt: str, temperature: float = 0.2) -> str:
        prompt = f"{system_prompt}\n\n{user_prompt}"

        payload = {
            "model": self._model,
            "prompt": prompt,
            "stream": False,
            "options": {
                "temperature": temperature
            }
        }

        data = await self._post_generate(payload)
        text = str(data.get("response", "")).strip()

        if not text:
            raise OllamaUnavailableError("Ollama returned an empty response.")

        return text

    async def _post_generate(self, payload: dict[str, Any]) -> dict[str, Any]:
        url = f"{self._base_url}/api/generate"

        try:
            async with httpx.AsyncClient(timeout=self._timeout) as client:
                response = await client.post(url, json=payload)
                response.raise_for_status()
                data = response.json()
        except (httpx.HTTPError, ValueError) as exc:
            raise OllamaUnavailableError("Cannot reach Ollama.") from exc

        if not isinstance(data, dict):
            raise OllamaUnavailableError("Unexpected Ollama response format.")

        return data

    @staticmethod
    def _safe_json_parse(raw: str) -> Any:
        try:
            return json.loads(raw)
        except json.JSONDecodeError:
            start = raw.find("{")
            end = raw.rfind("}")
            if start == -1 or end == -1 or end <= start:
                raise OllamaUnavailableError("Invalid JSON payload.")

            fragment = raw[start:end + 1]

            try:
                return json.loads(fragment)
            except json.JSONDecodeError as exc:
                raise OllamaUnavailableError("Invalid JSON payload.") from exc
