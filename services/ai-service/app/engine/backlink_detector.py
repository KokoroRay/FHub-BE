import ctypes
import gc
import ipaddress
import logging
import os
import re
import ssl
import threading
import time
import urllib.request
from pathlib import Path
from typing import Any, Dict, List, Optional, Tuple
from urllib.parse import urlparse

try:
    import httpx
except ImportError:
    httpx = None  # type: ignore

logger = logging.getLogger("ai_service.backlink_detector")

_detector_instance = None

# Ánh xạ nhãn 15 lớp của PhoBERT sang 4 nhãn tiếng Việt và metadata kiểm duyệt
MALICIOUS_LABELS: Dict[str, Dict[str, str]] = {
    "gambling": {
        "label_vi": "Cờ bạc",
        "category": "GAMBLING_BACKLINK",
        "severity": "SEVERE",
        "action": "AUTO_REJECT",
        "reason_vi": "Liên kết (backlink) dẫn đến trang web cờ bạc, cá cược trực tuyến trái phép.",
    },
    "movies": {
        "label_vi": "Phim lậu",
        "category": "PIRATED_MOVIE_BACKLINK",
        "severity": "SEVERE",
        "action": "AUTO_REJECT",
        "reason_vi": "Liên kết (backlink) dẫn đến trang web phim lậu hoặc vi phạm bản quyền.",
    },
    "ecommerce": {
        "label_vi": "Bán hàng",
        "category": "SPAM_ECOMMERCE_BACKLINK",
        "severity": "SEVERE",
        "action": "AUTO_REJECT",
        "reason_vi": "Liên kết (backlink) quảng cáo bán hàng, thương mại điện tử hoặc spam.",
    },
}

# Danh sách tên miền tin cậy được miễn kiểm tra độc hại
SAFE_TRUSTED_DOMAINS = {
    "fhub.com.vn",
    "ops.fhub.com.vn",
    "api.fhub.com.vn",
    "cdn.fhub.com.vn",
    "github.com",
    "gitlab.com",
    "stackoverflow.com",
    "learn.microsoft.com",
    "docs.microsoft.com",
    "developer.mozilla.org",
    "wikipedia.org",
    "vi.wikipedia.org",
    "en.wikipedia.org",
    "fpt.edu.vn",
    "coursera.org",
    "leetcode.com",
    "kaggle.com",
    "huggingface.co",
    "youtube.com",
    "youtu.be",
    "google.com",
    "drive.google.com",
    "docs.google.com",
    "fe.edu.vn",
    "udemy.com",
    "vnexpress.net",
    "tuoitre.vn",
    "thanhnien.vn",
    "edu.vn",
    "gov.vn",
}

# Bộ lọc regex heuristic cho URL/văn bản khi không scrape được hoặc cần bổ trợ nhanh
GAMBLING_PATTERNS = re.compile(
    r"(?i)(nhà[\s_-]*cái|nha[\s_-]*cai|cá[\s_-]*cược|ca[\s_-]*cuoc|cá[\s_-]*độ|ca[\s_-]*do|"
    r"xóc[\s_-]*đĩa|xoc[\s_-]*dia|tài[\s_-]*xỉu|tai[\s_-]*xiu|nổ[\s_-]*hũ|no[\s_-]*hu|"
    r"quay[\s_-]*hũ|quay[\s_-]*hu|bắn[\s_-]*cá|ban[\s_-]*ca|đá[\s_-]*gà|da[\s_-]*ga|"
    r"sổ[\s_-]*xố|so[\s_-]*xo|xổ[\s_-]*số|lô[\s_-]*đề|lo[\s_-]*de|casino|bet88|kubet|fun88|"
    r"w88|fb88|m88|188bet|vn88|bk8|jun88|hi88|new88|789bet|f8bet|shbet|go88|sunwin|rikvip|b52)"
)
MOVIE_PATTERNS = re.compile(
    r"(?i)(phim[\s_-]*lậu|phim[\s_-]*lau|phim[\s_-]*mới|phim[\s_-]*moi|phimmoi|motphim|motchill|"
    r"rophim|subnhanh|kkphim|ophim|nguonphim|dongphym|phim1080|xemphim|"
    r"full[\s_-]*hd[\s_-]*vietsub|thuyết[\s_-]*minh[\s_-]*hd)"
)
ECOMMERCE_PATTERNS = re.compile(
    r"(?i)(mua[\s_-]*bán[\s_-]*giá[\s_-]*rẻ|mua[\s_-]*ban[\s_-]*gia[\s_-]*re|"
    r"giảm[\s_-]*giá[\s_-]*sốc|giam[\s_-]*gia[\s_-]*soc|"
    r"cam[\s_-]*kết[\s_-]*chính[\s_-]*hãng|cam[\s_-]*ket[\s_-]*chinh[\s_-]*hang|"
    r"giao[\s_-]*hàng[\s_-]*toàn[\s_-]*quốc|giao[\s_-]*hang[\s_-]*toan[\s_-]*quoc|"
    r"thanh[\s_-]*toán[\s_-]*khi[\s_-]*nhận|thanh[\s_-]*toan[\s_-]*khi[\s_-]*nhan|"
    r"shopee\.vn|lazada\.vn|tiki\.vn|sendo\.vn|chotot\.com|batdongsan\.com\.vn|vatgia\.com)"
)

# Biểu thức chính quy trích xuất URL HTTP/HTTPS từ nội dung văn bản
URL_EXTRACT_REGEX = re.compile(
    r"https?://[^\s<>\"'\)\]\}`]+",
    re.IGNORECASE,
)


# Trích xuất danh sách URL HTTP/HTTPS duy nhất từ nội dung Markdown hoặc HTML
def extract_urls_from_text(text: str) -> List[str]:
    if not text:
        return []
    raw_matches = URL_EXTRACT_REGEX.findall(text)
    cleaned_urls: List[str] = []
    seen = set()
    for raw in raw_matches:
        url = raw.rstrip(".,;:!?'\")]}>")
        if url and url not in seen:
            seen.add(url)
            cleaned_urls.append(url)
    return cleaned_urls


# Kiểm tra hostname nội bộ/IP riêng nhằm ngăn chặn tấn công SSRF
def is_private_or_local_host(hostname: str) -> bool:
    if not hostname:
        return True
    lower = hostname.lower()
    # Chặn localhost, tên miền .local/.internal và dải IP nội bộ/loopback
    if lower in ("localhost", "127.0.0.1", "0.0.0.0", "::1") or lower.endswith(".local") or lower.endswith(".internal"):
        return True
    try:
        ip = ipaddress.ip_address(lower)
        return ip.is_private or ip.is_loopback or ip.is_link_local or ip.is_reserved
    except ValueError:
        return False


# Bộ phát hiện backlink độc hại kết hợp PhoBERT Base v9, VnCoreNLP và heuristic
class BacklinkDetector:
    # Khởi tạo cấu hình ngưỡng tin cậy, timeout scrape và đường dẫn mô hình
    def __init__(
        self,
        model_dir: Optional[str] = None,
        vncorenlp_jar_path: Optional[str] = None,
        confidence_threshold: float = 0.55,
        scrape_timeout: float = 6.0,
    ):
        self.confidence_threshold = confidence_threshold
        self.scrape_timeout = scrape_timeout
        self.model_dir = self._resolve_model_dir(model_dir)
        self.vncorenlp_jar_path = self._resolve_vncorenlp_path(vncorenlp_jar_path)

        self._tokenizer = None
        self._model = None
        self._device = None
        self._id2label: Dict[int, str] = {}
        self._rdrsegmenter = None
        self._vocab_compounds: set[str] = set()
        self._model_loaded = False
        self._load_attempted = False
        self._load_error: Optional[str] = None
        self._lock = threading.Lock()
        self._last_used_at: float = 0.0

    # Tìm thư mục chứa trọng số PhoBERT từ cấu hình hoặc vị trí mặc định
    def _resolve_model_dir(self, configured_dir: Optional[str]) -> Optional[Path]:
        candidates = []
        if configured_dir:
            candidates.append(Path(configured_dir))

        # Ưu tiên thư mục models cục bộ hoặc /app/models trong container
        here = Path(__file__).resolve()
        candidates.extend([
            here.parents[2] / "models" / "phobert_base_v9",
            Path("/app/models/phobert_base_v9"),
        ])
        for path in candidates:
            if path.exists() and (path / "config.json").exists():
                return path
        return None

    # Tìm tệp JAR của VnCoreNLP để tách từ tiếng Việt
    def _resolve_vncorenlp_path(self, configured_jar: Optional[str]) -> Optional[Path]:
        candidates = []
        if configured_jar:
            candidates.append(Path(configured_jar))

        here = Path(__file__).resolve()
        candidates.extend([
            here.parents[2] / "models" / "vncorenlp" / "VnCoreNLP-1.2.jar",
            Path("/app/models/vncorenlp/VnCoreNLP-1.2.jar"),
        ])
        for path in candidates:
            if path.exists():
                return path
        return None

    # Nạp danh sách từ ghép tiếng Việt từ vocab.txt của PhoBERT làm phương án tách từ dự phòng
    def _load_vocab_compounds(self):
        if self._vocab_compounds or not self.model_dir:
            return
        vocab_file = self.model_dir / "vocab.txt"
        if not vocab_file.exists():
            return
        try:
            with open(vocab_file, "r", encoding="utf-8") as f:
                for line in f:
                    parts = line.strip().split(" ")
                    if parts and "_" in parts[0] and not parts[0].endswith("@@"):
                        self._vocab_compounds.add(parts[0])
            logger.info("Loaded %d Vietnamese compound words from PhoBERT vocab.txt.", len(self._vocab_compounds))
        except Exception as e:
            logger.warning("Could not load vocab compounds: %s", e)

    # Nạp lazy mô hình PhoBERT, tokenizer và bộ tách từ VnCoreNLP khi cần
    def _ensure_loaded(self):
        self._last_used_at = time.monotonic()
        if self._model_loaded or self._load_attempted:
            return
        with self._lock:
            self._last_used_at = time.monotonic()
            if self._model_loaded or self._load_attempted:
                return
            self._load_attempted = True
            self._load_vocab_compounds()

            if not self.model_dir:
                # Nạp cấu hình từ Hugging Face Hub nếu không có thư mục mô hình cục bộ
                configured_repo = os.getenv("BACKLINK_MODEL_REPO", "").strip()
                if not configured_repo:
                    self._load_error = "PhoBERT model directory not found. Mount weights to /app/models/phobert_base_v9 or set BACKLINK_MODEL_DIR / BACKLINK_MODEL_REPO."
                    logger.warning(self._load_error)
                    return

            # Khởi tạo bộ tách từ Java VnCoreNLP nếu tìm thấy tệp JAR
            if self.vncorenlp_jar_path and self._rdrsegmenter is None:
                try:
                    from vncorenlp import VnCoreNLP
                    self._rdrsegmenter = VnCoreNLP(
                        str(self.vncorenlp_jar_path),
                        annotators="wseg",
                        max_heap_size="-Xmx500m",
                    )
                    logger.info("Initialized VnCoreNLP word segmenter from %s", self.vncorenlp_jar_path)
                except Exception as e:
                    logger.info("VnCoreNLP Java segmenter not active (using PhoBERT vocab compound segmenter): %s", e)

            # Nạp mô hình và tokenizer PhoBERT lên GPU (nếu có) hoặc CPU
            try:
                import torch
                from transformers import AutoModelForSequenceClassification, AutoTokenizer

                if self.model_dir:
                    logger.info("Waking up PhoBERT Malicious Backlink model from local path: %s...", self.model_dir)
                    self._tokenizer = AutoTokenizer.from_pretrained(str(self.model_dir), local_files_only=True)
                    self._model = AutoModelForSequenceClassification.from_pretrained(str(self.model_dir), local_files_only=True)
                else:
                    configured_repo = os.getenv("BACKLINK_MODEL_REPO", "").strip()
                    logger.info("Waking up PhoBERT Malicious Backlink model from Hugging Face Hub: %s...", configured_repo)
                    self._tokenizer = AutoTokenizer.from_pretrained(configured_repo)
                    self._model = AutoModelForSequenceClassification.from_pretrained(configured_repo)
                self._device = torch.device("cuda" if torch.cuda.is_available() else "cpu")
                self._model.to(self._device)
                self._model.eval()

                raw_id2label = getattr(self._model.config, "id2label", {}) or {}
                self._id2label = {int(k): str(v) for k, v in raw_id2label.items()}
                self._model_loaded = True
                self._load_error = None
                logger.info(
                    "PhoBERT Malicious Backlink model loaded on %s with %d labels.",
                    self._device,
                    len(self._id2label),
                )
            except Exception as e:
                self._load_error = str(e)
                logger.warning("PhoBERT model could not be loaded via PyTorch/Transformers (%s). Falling back to heuristic analyzer.", e)

    # Giải phóng mô hình PhoBERT khỏi RAM về chế độ ngủ khi không sử dụng sau idle_seconds
    def unload_if_idle(self, idle_seconds: float) -> bool:
        if idle_seconds <= 0 or not self._model_loaded:
            return False
        with self._lock:
            if not self._model_loaded:
                return False
            if (time.monotonic() - self._last_used_at) < idle_seconds:
                return False
            self._model = None
            self._tokenizer = None
            self._model_loaded = False
            self._load_attempted = False
        gc.collect()
        try:
            ctypes.CDLL("libc.so.6").malloc_trim(0)
        except Exception:
            pass
        logger.info("PhoBERT Malicious Backlink model unloaded to sleep mode after %.0fs idle.", idle_seconds)
        return True

    # Tách từ tiếng Việt cho PhoBERT bằng VnCoreNLP hoặc ghép từ tối đa theo từ điển
    def segment_vietnamese(self, text: str) -> str:
        cleaned = re.sub(r"\s+", " ", (text or "")).strip()
        if not cleaned:
            return ""

        # Ưu tiên tách từ bằng VnCoreNLP nếu đã khởi tạo
        if self._rdrsegmenter is not None:
            try:
                sentences = self._rdrsegmenter.tokenize(cleaned)
                return " ".join(" ".join(words) for words in sentences)
            except Exception:
                pass

        if not self._vocab_compounds:
            self._load_vocab_compounds()

        if not self._vocab_compounds:
            return cleaned

        # Dự phòng tách từ thuần Python bằng khớp cụm từ ghép dài nhất (2-4 âm tiết)
        tokens = cleaned.split(" ")
        segmented: List[str] = []
        i = 0
        n = len(tokens)
        while i < n:
            matched = False
            for span in (4, 3, 2):
                if i + span <= n:
                    candidate = "_".join(tokens[i : i + span])
                    candidate_lower = candidate.lower()
                    if candidate in self._vocab_compounds or candidate_lower in self._vocab_compounds:
                        segmented.append(candidate)
                        i += span
                        matched = True
                        break
            if not matched:
                segmented.append(tokens[i])
                i += 1
        return " ".join(segmented)

    # Tải trang đích và trích xuất tiêu đề, mô tả (có kiểm tra chống SSRF)
    async def scrape_url_metadata(self, url: str) -> Tuple[str, str, Optional[str]]:
        # Kiểm tra giao thức hợp lệ và chặn địa chỉ nội bộ để phòng chống SSRF
        try:
            parsed = urlparse(url)
            if parsed.scheme not in ("http", "https"):
                return "", "", "Unsupported URL scheme"
            hostname = parsed.hostname or ""
            if is_private_or_local_host(hostname):
                return "", "", "Private or local URL blocked"
        except Exception as e:
            return "", "", f"Invalid URL: {e}"

        headers = {
            "User-Agent": (
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) "
                "AppleWebKit/537.36 (KHTML, like Gecko) Chrome/126.0.0.0 Safari/537.36"
            ),
            "Accept": "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8",
            "Accept-Language": "vi-VN,vi;q=0.9,en-US;q=0.8,en;q=0.7",
        }

        # Gửi HTTP GET bằng httpx (hoặc urllib dự phòng) và chỉ phân tích trang HTML
        try:
            if httpx is not None:
                async with httpx.AsyncClient(
                    timeout=self.scrape_timeout,
                    follow_redirects=True,
                    verify=False,
                ) as client:
                    resp = await client.get(url, headers=headers)
                    content_type = resp.headers.get("content-type", "").lower()
                    if "text/html" not in content_type and "application/xhtml" not in content_type:
                        return "", "", None

                    html_text = resp.text[:150_000]
                    return self._parse_html_metadata(html_text)
            else:
                ctx = ssl.create_default_context()
                ctx.check_hostname = False
                ctx.verify_mode = ssl.CERT_NONE
                req = urllib.request.Request(url, headers=headers)
                with urllib.request.urlopen(req, timeout=self.scrape_timeout, context=ctx) as resp:
                    content_type = (resp.headers.get("Content-Type") or "").lower()
                    if "text/html" not in content_type and "application/xhtml" not in content_type:
                        return "", "", None
                    raw_bytes = resp.read(150_000)
                    html_text = raw_bytes.decode("utf-8", errors="ignore")
                    return self._parse_html_metadata(html_text)
        except Exception as e:
            return "", "", str(e)

    # Trích xuất title và meta description từ HTML bằng BeautifulSoup hoặc regex dự phòng
    def _parse_html_metadata(self, html_text: str) -> Tuple[str, str, Optional[str]]:
        title = ""
        description = ""
        # Lấy thẻ title, meta description/og:description/twitter:description hoặc đoạn văn đầu
        try:
            from bs4 import BeautifulSoup

            soup = BeautifulSoup(html_text, "html.parser")
            if soup.title and soup.title.string:
                title = soup.title.string.strip()

            meta_desc = (
                soup.find("meta", attrs={"name": re.compile(r"^description$", re.I)})
                or soup.find("meta", attrs={"property": re.compile(r"^og:description$", re.I)})
                or soup.find("meta", attrs={"name": re.compile(r"^twitter:description$", re.I)})
            )
            if meta_desc and meta_desc.get("content"):
                description = str(meta_desc.get("content")).strip()

            if not title:
                og_title = soup.find("meta", attrs={"property": re.compile(r"^og:title$", re.I)})
                if og_title and og_title.get("content"):
                    title = str(og_title.get("content")).strip()

            if not description:
                for tag in soup(["script", "style", "noscript", "header", "footer", "nav"]):
                    tag.decompose()
                paragraphs = [p.get_text(" ", strip=True) for p in soup.find_all(["h1", "h2", "p"]) if p.get_text(strip=True)]
                description = " ".join(paragraphs)[:600].strip()
        # Dự phòng bằng regex nếu chưa cài đặt BeautifulSoup
        except ImportError:
            title_match = re.search(r"<title[^>]*>(.*?)</title>", html_text, re.I | re.S)
            if title_match:
                title = re.sub(r"\s+", " ", title_match.group(1)).strip()
            desc_match = re.search(
                r'<meta[^>]+(?:name|property)=["\'](?:og:)?description["\'][^>]+content=["\']([^"\']+)["\']',
                html_text,
                re.I,
            )
            if desc_match:
                description = desc_match.group(1).strip()

        return title[:300], description[:600], None

    # Phân loại nhanh dựa trên từ khóa regex cho cờ bạc, phim lậu và bán hàng
    def _heuristic_classify(self, url: str, text: str) -> Optional[Tuple[str, float]]:
        combined = f"{url} {text}".lower()
        if GAMBLING_PATTERNS.search(combined):
            return "gambling", 0.92
        if MOVIE_PATTERNS.search(combined):
            return "movies", 0.90
        if ECOMMERCE_PATTERNS.search(combined):
            return "ecommerce", 0.85
        return None

    # Chạy suy luận PhoBERT Base v9 (kèm whitelist tên miền và fallback heuristic)
    def classify_text(self, text: str, url: str = "") -> Dict[str, Any]:
        self._ensure_loaded()

        parsed_domain = ""
        if url:
            try:
                parsed_domain = (urlparse(url).hostname or "").lower().lstrip("www.")
            except Exception:
                parsed_domain = ""

        # Bỏ qua kiểm tra nếu tên miền nằm trong danh sách tin cậy
        if parsed_domain and any(
            parsed_domain == td or parsed_domain.endswith("." + td) for td in SAFE_TRUSTED_DOMAINS
        ):
            return {
                "url": url,
                "domain": parsed_domain,
                "text": text,
                "raw_label": "education",
                "label": "An toàn",
                "is_malicious": False,
                "confidence": 0.99,
                "category": "CLEAN",
                "severity": "CLEAN",
                "action": "APPROVE",
                "reason_vi": None,
                "model_source": "trusted_domain_whitelist",
            }

        # Kiểm tra trước bằng heuristic URL/từ khóa để bổ trợ khi văn bản ngắn
        heuristic_hit = self._heuristic_classify(url, text)

        raw_label = "education"
        confidence = 0.0
        all_scores: Dict[str, float] = {}
        model_source = "heuristic"

        # Tách từ, tokenize và chạy suy luận PhoBERT để lấy nhãn cùng xác suất
        cleaned_text = (text or "").strip()
        if self._model_loaded and self._model is not None and self._tokenizer is not None and cleaned_text:
            try:
                import torch

                segmented_text = self.segment_vietnamese(cleaned_text)
                inputs = self._tokenizer(
                    segmented_text,
                    padding="max_length",
                    truncation=True,
                    max_length=256,
                    return_tensors="pt",
                )
                inputs = {k: v.to(self._device) for k, v in inputs.items()}
                with torch.no_grad():
                    logits = self._model(**inputs).logits
                    probs = torch.nn.functional.softmax(logits, dim=-1)[0]
                    pred_idx = int(torch.argmax(probs).item())
                    confidence = float(probs[pred_idx].item())
                    raw_label = self._id2label.get(pred_idx, str(pred_idx))
                    all_scores = {
                        self._id2label.get(i, str(i)): round(float(probs[i].item()), 4)
                        for i in range(len(probs))
                    }
                model_source = "phobert_base_v9"
            except Exception as e:
                logger.error("Error during PhoBERT inference: %s", e)

        # Kết hợp heuristic nếu PhoBERT không gắn nhãn độc hại hoặc chưa nạp được mô hình
        if raw_label not in MALICIOUS_LABELS and heuristic_hit is not None:
            raw_label, confidence = heuristic_hit
            model_source = f"{model_source}+heuristic"
        elif not self._model_loaded and heuristic_hit is None:
            raw_label = "education"
            confidence = 0.80

        # Trả về kết quả vi phạm nếu nhãn thuộc nhóm độc hại và đạt ngưỡng tin cậy
        is_malicious = raw_label in MALICIOUS_LABELS and confidence >= self.confidence_threshold
        if is_malicious:
            meta = MALICIOUS_LABELS[raw_label]
            return {
                "url": url,
                "domain": parsed_domain,
                "text": cleaned_text,
                "raw_label": raw_label,
                "label": meta["label_vi"],
                "is_malicious": True,
                "confidence": round(confidence, 4),
                "category": meta["category"],
                "severity": meta["severity"],
                "action": meta["action"],
                "reason_vi": meta["reason_vi"],
                "model_source": model_source,
                "scores": all_scores or None,
            }

        return {
            "url": url,
            "domain": parsed_domain,
            "text": cleaned_text,
            "raw_label": raw_label,
            "label": "An toàn",
            "is_malicious": False,
            "confidence": round(confidence, 4),
            "category": "CLEAN",
            "severity": "CLEAN",
            "action": "APPROVE",
            "reason_vi": None,
            "model_source": model_source,
            "scores": all_scores or None,
        }

    # Phân tích một backlink đơn lẻ: scrape metadata nếu thiếu rồi phân loại
    async def analyze_backlink(
        self,
        url: str,
        title: Optional[str] = None,
        description: Optional[str] = None,
        anchor_text: Optional[str] = None,
        fetch_if_missing: bool = True,
    ) -> Dict[str, Any]:
        scraped_title = (title or "").strip()
        scraped_desc = (description or "").strip()
        scrape_error = None

        # Thu thập title/description từ URL nếu chưa có dữ liệu đầu vào
        if fetch_if_missing and not (scraped_title or scraped_desc) and url:
            scraped_title, scraped_desc, scrape_error = await self.scrape_url_metadata(url)

        # Ghép title, description, anchor_text hoặc tách từ khóa từ URL nếu scrape thất bại
        parts = [p for p in (scraped_title, scraped_desc, (anchor_text or "").strip()) if p]
        if not parts and url:
            parsed = urlparse(url)
            url_words = re.sub(r"[^a-zA-Z0-9\u00C0-\u1EF9]+", " ", f"{parsed.hostname or ''} {parsed.path or ''}").strip()
            parts.append(url_words)

        combined_text = " ".join(parts).strip()
        result = self.classify_text(text=combined_text, url=url)
        result["title"] = scraped_title or None
        result["description"] = scraped_desc or None
        result["scrape_error"] = scrape_error
        return result

    # Quét toàn bộ URL trong nội dung bài viết/câu hỏi và tổng hợp quyết định kiểm duyệt
    async def scan_content_backlinks(
        self,
        title: str,
        content: str,
        urls: Optional[List[str]] = None,
        fetch_metadata: bool = True,
    ) -> Dict[str, Any]:
        extracted_urls = list(urls) if urls else extract_urls_from_text(f"{title or ''}\n{content or ''}")
        # Giới hạn tối đa 15 URL đầu tiên mỗi bài để đảm bảo tốc độ phản hồi
        extracted_urls = extracted_urls[:15]

        results: List[Dict[str, Any]] = []
        malicious_links: List[Dict[str, Any]] = []

        # Phân tích từng URL và gom danh sách liên kết độc hại
        for url in extracted_urls:
            item = await self.analyze_backlink(
                url=url,
                anchor_text=title,
                fetch_if_missing=fetch_metadata,
            )
            results.append(item)
            if item["is_malicious"]:
                malicious_links.append(item)

        # Nếu có liên kết vi phạm, trả về quyết định AUTO_REJECT kèm độ tin cậy cao nhất
        if malicious_links:
            top_violation = max(malicious_links, key=lambda x: x["confidence"])
            unique_labels = list(dict.fromkeys(m["label"] for m in malicious_links))
            labels_text = ", ".join(unique_labels)
            categories = list(dict.fromkeys(m["category"] for m in malicious_links))
            return {
                "is_violation": True,
                "severity": "SEVERE",
                "action": "AUTO_REJECT",
                "confidence": top_violation["confidence"],
                "categories": categories,
                "reason_vi": f"Phát hiện liên kết vi phạm ({labels_text})",
                "total_links_scanned": len(results),
                "malicious_count": len(malicious_links),
                "results": results,
            }

        return {
            "is_violation": False,
            "severity": "CLEAN",
            "action": "APPROVE",
            "confidence": 1.0,
            "categories": [],
            "reason_vi": None,
            "total_links_scanned": len(results),
            "malicious_count": 0,
            "results": results,
        }

    # Trả về thông tin trạng thái mô hình PhoBERT (không tự đánh thức model khi chỉ kiểm tra status)
    def get_status(self, wake: bool = False) -> Dict[str, Any]:
        if wake:
            self._ensure_loaded()
        model_available = self.model_dir is not None or bool(os.getenv("BACKLINK_MODEL_REPO", "").strip())
        return {
            "model_loaded": self._model_loaded,
            "model_available": model_available,
            "sleeping": model_available and not self._model_loaded,
            "model_dir": str(self.model_dir) if self.model_dir else None,
            "vncorenlp_jar": str(self.vncorenlp_jar_path) if self.vncorenlp_jar_path else None,
            "vncorenlp_active": self._rdrsegmenter is not None,
            "vocab_compounds_count": len(self._vocab_compounds),
            "device": str(self._device) if self._device else "cpu",
            "num_labels": len(self._id2label),
            "load_error": self._load_error,
        }


# Lấy instance singleton của BacklinkDetector theo cấu hình hệ thống
def get_backlink_detector() -> BacklinkDetector:
    global _detector_instance
    if _detector_instance is None:
        from app.core.config import settings

        _detector_instance = BacklinkDetector(
            model_dir=settings.BACKLINK_MODEL_DIR or None,
            vncorenlp_jar_path=settings.VNCORENLP_JAR_PATH or None,
            confidence_threshold=settings.BACKLINK_CONFIDENCE_THRESHOLD,
            scrape_timeout=settings.BACKLINK_SCRAPE_TIMEOUT,
        )
    return _detector_instance
