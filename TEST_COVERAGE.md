# Test coverage verification — 2026-10-30

## Results

Baseline below was collected again at the start of this work, using the same report filters as the final run. It includes the new shared `FHub.Messaging` assembly, which was absent from the older HTML reports. No additional production code was excluded to increase coverage. The identity seeder also changed in the workspace during verification, reducing its final coverable-line count.

| Service | Line baseline → final | Branch baseline → final | Final tests |
| --- | --- | --- | --- |
| identity | 65.0% → 78.7% | 42.9% → 58.0% | 181 passed |
| content | 56.5% → 77.4% | 47.3% → 61.8% | 558 passed |
| governance | 58.7% → 81.6% | 33.9% → 59.3% | 394 passed |
| ai-service (Python 3.12) | 0.0% → 76.0% | N/A (`pytest-cov`) | 15 passed |

All three final runs completed without skipped tests, including PostgreSQL integration cases. There are 190 additional test cases compared with the starting suites. Profile and taxonomy tests were not changed.

Go suites also pass. Their HTML reports now show aggregate **statement** coverage above the source selector: interaction **56.6%**, communication **55.2%**. Go's native coverage tool does not provide branch coverage. `#file0` selects `cmd/api/main.go`, whose 0% is a per-file figure rather than the service total. Both runners now write Go reports to `coverage-report-<service>/index.html`.

## What is exercised

- Identity: refresh-token rotation, invalid/revoked/expired sessions, inactive account rejection, staff/user password recovery and reset, token ownership, password reuse, session revocation, staff status guards, Google token validation with a stub HTTP handler, offline SMTP behavior, device/session/token repositories and idempotent seeding that preserves existing security state. Password recovery, reset and refresh handlers reach 100% line and branch coverage.
- Content: domain and infrastructure error-to-HTTP mapping, safe error responses, cancellation, publishing validators, PostgreSQL repository reads/writes for reviews, questions, answers, comments, workflows, series and study materials. Cases cover literal wildcard search, filters, sorting, pagination, anonymous authors, soft deletion, step/tag replacement, downloads and series item management.
- Governance: report previews from local read projections, moderation query mapping, missing content, report filtering, audit export filtering, student ticket privacy, duplicate replies, verification submission and controller identity resolution. A regression test exposed duplicate validation errors; each validator now receives its own `ValidationContext`.

Branch coverage still has gaps, especially in shared messaging, external AWS S3/SMTP delivery, cross-service moderation commands and remaining controller/authentication paths. The percentages above retain those gaps. No real email is sent and the Google/OpenAI/S3 unit tests use mocked HTTP/SDK clients.

## Run again

PowerShell can invoke the script from any working directory. From the backend directory:

```powershell
.\run-test.ps1 identity
.\run-test.ps1 content -WithPostgres
.\run-test.ps1 governance -WithPostgres
.\run-test.ps1 interaction
.\run-test.ps1 communication
```

Add `-OpenReport` to open the generated HTML. Without that flag, reports are generated without launching browser windows.

`-WithPostgres` uses `TEST_POSTGRES_ADMIN` if already supplied. Otherwise it reads local PostgreSQL credentials from the backend `.env` and connects to `localhost`. Fixtures create uniquely named test databases and remove only those databases afterward. Without PostgreSQL configuration, integration tests are explicitly skipped and coverage will be lower. Bash users can supply `TEST_POSTGRES_ADMIN` and run `bash run-test.sh <service>`.

Each .NET invocation uses a fresh results subdirectory and reports only that invocation's Cobertura files. Failed tests or report generation return an error instead of reporting success. Generated XML/HTML remain ignored by Git.

Content and governance limit xUnit collection concurrency to two. This prevents the observed 250ms compiled-regex timeouts under coverage instrumentation without changing application validation timeouts. Content was rerun after this adjustment to check stability. The Bash runner was syntax-checked and used to regenerate the interaction report from outside the backend directory; both Go services were also verified through the PowerShell runner.
