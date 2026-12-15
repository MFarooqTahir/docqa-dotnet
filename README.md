# Which policy says so?

A local ASP.NET Core service answers a question with one verbatim handbook passage or declines it. Every accepted answer includes a revision hash, section, passage ID and exact character range. See the [measured results](evidence/report.md) and [terminal recording](evidence/demo.cast).

```mermaid
flowchart LR
  MD[Trusted Markdown CLI] --> Split[Section windows]
  Split --> J[Jina on CPU]
  J --> DB[(PostgreSQL and pgvector)]
  Q[Question] --> J
  DB --> R[Exact cosine top k]
  R --> Gate[Similarity gate]
  Gate --> G[Qwen passage selection]
  G --> V[Validate quote and recheck revision]
  V --> A[Citation or refusal]
```

## Run locally

Use PowerShell 7.4+, Docker Compose v2, Git and .NET SDK 11.0.101. From the repository root run `pwsh -File scripts/check.ps1` for a locked restore, build, format check, tests, database restart and deterministic HTTP demo. This mode requires no weights or AI credentials. The Actions workflow runs this path. Reserve ports 55462 and 18662–18665. The development database trusts connections from its Docker network and local users. Use only on a trusted machine with synthetic data.

With uv and curl installed, run the following in separate terminals. The first command downloads pinned files on first use, imports the handbook and keeps the providers and API running. Use Ctrl+C to stop it. The demo replaces the active handbook with synthetic travel rules. Restart to restore the handbook. Evaluation uses an independent document.

```powershell
pwsh -File scripts/start.ps1
# In another terminal
pwsh -File scripts/demo.ps1
pwsh -File scripts/evaluate.ps1 search
pwsh -File scripts/evaluate.ps1 dev
# Exploratory only after the original holdout
pwsh -File scripts/evaluate.ps1 holdout
# After shutdown, remove only the DocQA database and volume
pwsh -File scripts/clean.ps1
```

New results and recordings go to .local. Keep weights and .venv for reuse. For a fixture-only interactive server use start.ps1 -Fixture and set $env:DOCQA_MODE='fixture' in the demo terminal. The fixture selects the first passage and uses hashed word counts. It measures plumbing only.

```powershell
dotnet src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll import corpus/handbook.md
Invoke-RestMethod http://127.0.0.1:18663/search -Method Post -ContentType application/json -Body '{"question":"Who receives applications for study leave?","k":3}'
Invoke-RestMethod http://127.0.0.1:18663/answer -Method Post -ContentType application/json -Body '{"question":"Who receives applications for study leave?"}'
```

GET /live checks the process. GET /ready checks embedding and populated storage. Test generation separately with /answer. Questions accept 1–400 characters, k accepts 3 or 5 for search. A refusal returns 200 and empty citations. A concurrent replacement returns 409, malformed model JSON 502, unavailable provider 503 and provider timeout 504. The API accepts no file paths. No request body logging is enabled.

## Evidence contract

* A section starts with exactly two hashes, a space and a unique uppercase ASCII ID with optional digits and hyphens. Offsets count UTF-16 code units from zero, end exclusive. Preserve line endings. SHA-256 covers decoded source text encoded as UTF-8. Windows use non-whitespace tokens with 40 overlapping tokens. The embedding tokenizer independently counts WordPieces including special tokens and rejects overflow. Three long station rosters exercise boundary behavior.
* The initial migration creates vector and passages_v1 at import. A transaction advisory lock serializes writers for the document. Embeddings finish before delete and insert. Other sessions see the previous revision until commit. Reimport recomputes vectors with stable IDs. A revision change removes all older configurations. Small tables use exact cosine ranking with ID tie breaking.
* [Jina v2 small](https://huggingface.co/jinaai/jina-embeddings-v2-small-en) uses ONNX Runtime, mean pooling, 512 dimensions and 8,192 WordPieces. [Qwen2.5 0.5B Instruct](https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF) uses embedded Qwen BPE, Q4_K_M and 6,144 of 32,768 context tokens. Both are Apache-2.0. scripts/models.ps1 pins revisions and checksums. Weights total 621,209,046 bytes plus 711,573 tokenizer bytes. Python 3.12 hosts loopback-only CPU inference. Requests use fixed addresses without proxy or redirects.
* Qwen generates one constrained choice from ranked excerpts (first 500 characters each). The adapter expands it into a structured extractive claim. The API requires exact full-passage equality, a retrieved ID, bounded length, term overlap, a price check for monetary questions and a fresh revision. This deliberately excludes long answers. A keyword filter handles simple embedded instructions. These heuristics cannot guarantee relevance or detect every misleading instruction. Never use this demo as a source of real policy decisions.

