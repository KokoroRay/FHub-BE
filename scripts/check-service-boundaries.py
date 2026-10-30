"""CI guard: services use only their own schema and Kafka, never FDW/central workers."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[1]
owners = {name.lower() + "-service": name for name in (
    "Identity", "Profile", "Governance", "Taxonomy", "Content", "Interaction", "Communication")}
pattern = re.compile(r'"{1,2}(Identity|Profile|Governance|Taxonomy|Content|Interaction|Communication)"{1,2}\."{1,2}')
errors = []
for service, owner in owners.items():
    deployment = (root / "k8s/services" / (service + ".yaml")).read_text(encoding="utf-8-sig")
    if f"name: fhub-{service.removesuffix('-service')}-db" not in deployment or "KAFKA_BOOTSTRAP_SERVERS" not in deployment:
        errors.append(f"{service}: missing scoped DB secret or Kafka configuration")
    if re.search(r"key: DB_(HIGH_THROUGHPUT|IAM_MASTER)_(USER|PASSWORD)", deployment):
        errors.append(f"{service}: deployment exposes the shared admin DB login")
    for path in (root / "services" / service).rglob("*"):
        if path.suffix not in (".cs", ".go") or any(p in ("obj", "bin") or p.endswith(".Tests") for p in path.parts) or path.name.endswith("_test.go"):
            continue
        text = path.read_text(encoding="utf-8-sig")
        for match in pattern.finditer(text):
            if match[1] != owner:
                errors.append(f"{path.relative_to(root)}: foreign schema {match[1]}")
        if any(term in text.lower() for term in ("postgres_fdw", "dblink", "db_iam_master_password", "db_high_throughput_password")):
            errors.append(f"{path.relative_to(root)}: cross-DB access")
if (root / "services/data-sync").exists():
    errors.append("central data-sync service must be removed")
if errors:
    raise SystemExit("\n".join(errors))
print("PASS: seven services access only their own schema; no central data-sync/FDW")
