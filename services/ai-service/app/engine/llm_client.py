import json
import logging
from typing import Any, AsyncGenerator, Dict, List, Optional
import httpx
from app.core.config import settings

logger = logging.getLogger("ai_service.llm")

_llm_instance = None


class DeepSeekConfigError(RuntimeError):
    """Lỗi khi chưa cấu hình DEEPSEEK_API_KEY."""


class DeepSeekAPIError(RuntimeError):
    """Lỗi khi gọi DeepSeek Chat Completions API."""


def _extract_error_detail(raw_text: str) -> str:
    try:
        parsed = json.loads(raw_text)
        err = parsed.get("error")
        if isinstance(err, dict) and err.get("message"):
            return str(err["message"])
        if parsed.get("message"):
            return str(parsed["message"])
    except Exception:
        pass
    return raw_text.strip()[:200]


class DeepSeekClient:
    """Client bất đồng bộ gọi DeepSeek V4.1-Flash qua giao thức OpenAI-compatible Chat Completions."""

    def __init__(
        self,
        api_key: Optional[str] = None,
        base_url: Optional[str] = None,
        model: Optional[str] = None,
        timeout: Optional[float] = None,
    ):
        self.api_key = (api_key if api_key is not None else settings.DEEPSEEK_API_KEY).strip()
        raw_base = (base_url if base_url is not None else settings.DEEPSEEK_BASE_URL).strip().rstrip("/")
        self.endpoint = (
            f"{raw_base}/chat/completions"
            if raw_base.endswith("/v1")
            else f"{raw_base}/v1/chat/completions"
        )
        self.model = (model if model is not None else settings.DEEPSEEK_MODEL).strip()
        self.timeout = timeout if timeout is not None else settings.DEEPSEEK_TIMEOUT

    @property
    def is_configured(self) -> bool:
        return bool(self.api_key)

    def _headers(self) -> Dict[str, str]:
        if not self.api_key:
            raise DeepSeekConfigError(
                "DEEPSEEK_API_KEY chưa được cấu hình trên server. Vui lòng thêm secret DEEPSEEK_API_KEY."
            )
        return {
            "Authorization": f"Bearer {self.api_key}",
            "Content-Type": "application/json",
            "Accept": "application/json",
        }

    async def chat_completion(
        self,
        messages: List[Dict[str, str]],
        temperature: Optional[float] = None,
        max_tokens: Optional[int] = None,
    ) -> str:
        """Gọi DeepSeek API dạng non-streaming, trả về chuỗi nội dung đầy đủ."""
        payload: Dict[str, Any] = {
            "model": self.model,
            "messages": messages,
            "temperature": settings.DEEPSEEK_TEMPERATURE if temperature is None else temperature,
            "max_tokens": settings.DEEPSEEK_MAX_TOKENS if max_tokens is None else max_tokens,
            "stream": False,
        }

        async with httpx.AsyncClient(timeout=self.timeout) as client:
            resp = await client.post(self.endpoint, headers=self._headers(), json=payload)
            if resp.status_code >= 400:
                detail = _extract_error_detail(resp.text)
                logger.error("DeepSeek API error %d: %s", resp.status_code, detail)
                raise DeepSeekAPIError(f"DeepSeek API trả về lỗi HTTP {resp.status_code}: {detail}")
            data = resp.json()
            choices = data.get("choices") or []
            if not choices:
                return ""
            return (choices[0].get("message") or {}).get("content") or ""

    async def stream_chat_completion(
        self,
        messages: List[Dict[str, str]],
        temperature: Optional[float] = None,
        max_tokens: Optional[int] = None,
    ) -> AsyncGenerator[str, None]:
        """Gọi DeepSeek API dạng SSE streaming, yield từng đoạn text delta."""
        payload: Dict[str, Any] = {
            "model": self.model,
            "messages": messages,
            "temperature": settings.DEEPSEEK_TEMPERATURE if temperature is None else temperature,
            "max_tokens": settings.DEEPSEEK_MAX_TOKENS if max_tokens is None else max_tokens,
            "stream": True,
        }
        headers = self._headers()
        headers["Accept"] = "text/event-stream"

        async with httpx.AsyncClient(timeout=self.timeout) as client:
            async with client.stream("POST", self.endpoint, headers=headers, json=payload) as resp:
                if resp.status_code >= 400:
                    body = (await resp.aread()).decode("utf-8", errors="ignore")
                    detail = _extract_error_detail(body)
                    logger.error("DeepSeek stream error %d: %s", resp.status_code, detail)
                    raise DeepSeekAPIError(f"DeepSeek API trả về lỗi HTTP {resp.status_code}: {detail}")

                async for line in resp.aiter_lines():
                    if not line:
                        continue
                    stripped = line.strip()
                    if not stripped.startswith("data:"):
                        continue
                    data_str = stripped[5:].strip()
                    if not data_str or data_str == "[DONE]":
                        break
                    try:
                        chunk = json.loads(data_str)
                    except json.JSONDecodeError:
                        continue
                    choices = chunk.get("choices") or []
                    if not choices:
                        continue
                    delta = choices[0].get("delta") or {}
                    content = delta.get("content")
                    if content:
                        yield content


def get_llm_client() -> DeepSeekClient:
    global _llm_instance
    if _llm_instance is None:
        _llm_instance = DeepSeekClient()
    return _llm_instance
