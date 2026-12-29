import re
from typing import List

_HTML_TAG_RE = re.compile(r"<[^>]+>")
_MULTI_NEWLINE_RE = re.compile(r"\n{3,}")
_MULTI_SPACE_RE = re.compile(r"[ \t]{2,}")


def clean_text(raw: str) -> str:
    """Chuẩn hóa văn bản (loại bỏ thẻ HTML thừa, chuẩn hóa khoảng trắng) trước khi chunking."""
    if not raw:
        return ""
    text = raw.replace("\r\n", "\n").replace("\r", "\n")
    text = _HTML_TAG_RE.sub(" ", text)
    text = _MULTI_SPACE_RE.sub(" ", text)
    text = _MULTI_NEWLINE_RE.sub("\n\n", text)
    return text.strip()


def chunk_text(
    text: str,
    header: str = "",
    chunk_size: int = 1200,
    chunk_overlap: int = 200,
) -> List[str]:
    """Chia văn bản dài thành các chunk có overlap, gắn kèm header ngữ cảnh ở đầu mỗi chunk."""
    cleaned = clean_text(text)
    cleaned_header = clean_text(header)
    if not cleaned and not cleaned_header:
        return []

    prefix = f"{cleaned_header}\n" if cleaned_header else ""
    effective_size = max(200, chunk_size - len(prefix))
    overlap = max(0, min(chunk_overlap, effective_size // 2))

    if len(cleaned) <= effective_size:
        combined = f"{prefix}{cleaned}".strip()
        return [combined] if combined else []

    # Tách ưu tiên theo đoạn văn -> dòng -> câu -> từ để tránh cắt ngang từ
    paragraphs = [p.strip() for p in cleaned.split("\n\n") if p.strip()]
    units: List[str] = []
    for para in paragraphs:
        if len(para) <= effective_size:
            units.append(para)
        else:
            sentences = re.split(r"(?<=[.!?])\s+", para)
            for sent in sentences:
                sent = sent.strip()
                if not sent:
                    continue
                if len(sent) <= effective_size:
                    units.append(sent)
                else:
                    # Fallback cắt theo khoảng trắng nếu câu quá dài
                    start = 0
                    while start < len(sent):
                        end = start + effective_size
                        if end < len(sent):
                            space_idx = sent.rfind(" ", start, end)
                            if space_idx > start + effective_size // 2:
                                end = space_idx
                        piece = sent[start:end].strip()
                        if piece:
                            units.append(piece)
                        start = end

    chunks: List[str] = []
    current = ""
    for unit in units:
        sep = "\n\n" if current else ""
        if len(current) + len(sep) + len(unit) <= effective_size:
            current = f"{current}{sep}{unit}"
        else:
            if current:
                chunks.append(f"{prefix}{current}".strip())
                tail = current[-overlap:].strip() if overlap > 0 else ""
                current = f"{tail}\n{unit}".strip() if tail else unit
            else:
                chunks.append(f"{prefix}{unit[:effective_size]}".strip())
                current = ""

    if current.strip():
        chunks.append(f"{prefix}{current}".strip())

    return chunks
