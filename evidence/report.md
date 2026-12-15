# What the citations establish

15 December 2026 · Local Windows run · [Recorded terminal output](demo.cast)

## Frozen evaluation

D1 commit 4739b29 stored the original split and retrieval runs. Before D2 scoring, the working copies were normalized from Windows line endings to match the LF files already in Git. The [manifest](../eval/manifest.json) was regenerated without changing any wording or split. D1 revision and passage hashes therefore differ from D2. The [selection](../eval/frozen.json), prompt assignment hash (UTF-8 Python source), exact weights and answer implementation were frozen at 2563ed5ceb97260380323e626f5e5b71990592a8 before the single holdout run.

**6/6 retrieval hits at three, 6/6 grounded answers, 2/2 correct refusals** (100% each). Zero errors, timeouts, false answers or false refusals. Always refusing would give 0/6 and 2/2. The same coding agent authored and assessed this small synthetic split. Agent inspection and direct substring checks support these counts. Independent human review remains pending. Eight cases cannot establish production accuracy.

[Raw holdout](holdout-300-3.jsonl) · [Questions and labels](../eval/holdout.jsonl)

| ID | Top score | Evidence reviewed | UTF-16 range | Retrieval / generation ms | Qwen tokens |
|---|---:|---|---|---:|---:|
|17|.879|PRINT requires a copper token for colour|736–776|37 / 1553|299|
|18|.844|POST collects outgoing parcels at 16:40|786–826|19 / 1617|311|
|19|.853|POOL explicitly charges nine crowns on Sundays|836–909|36 / 845|197|
|20|.882|MUSIC places choir rehearsals in the cedar hall|920–966|32 / 1248|283|
|21|.883|KEY names the archive clerk for missing cabinet keys|975–1034|38 / 1474|300|
|22|.856|PHONE requires return within eight days|1045–1092|27 / 405|96|
|23|.755|No pool dimensions, declined|—|8 / bypassed|—|
|24|.824|No piano lesson policy, declined|—|12 / bypassed|—|

Each of the six quotes matched the entire source slice and revision. The generator chose rank one each time. Only 0.006 separated the final refusal from acceptance. All eight questions took a combined 209 ms of retrieval and 7,142 ms in generation including adapter overhead. These are stage totals, excluding import and the final consistency lookup. Qwen reported 1,486 prompt plus completion tokens. Embedding token usage was not recorded. No generation call occurred on either refusal.

## Development

[Raw threshold comparison](development.txt) · The search files contain all D1 ranks, the dev files contain all D2 ranks, selected quotes, raw digits, usage and timing. No retrieval misses or provider failures occurred in the completed matrix. Run order was 300 then 600, k=3 then 5. Providers stayed resident after startup. Imports warmed the embedder. Earlier development calls warmed the generator. No timed request was discarded.

| Window / k | Hits / 12 | Supported / 12 | False answers | False refusals | Correct refusals / 4 | Retrieval ms | Generation ms |
|---|---:|---:|---:|---:|---:|---:|---:|
|300 / 3|12|10|0|2|4|568|31965|
|300 / 5|12|6|2|4|4|609|63833|
|600 / 3|12|10|0|2|4|519|36414|
|600 / 5|12|8|1|3|4|654|80593|

Development generated all candidates once and replayed the gate offline. Generation totals above sum measured calls that would survive the initial 0.83 gate. The score script also applies the gate to the selected citation. Token totals in development.txt cover the entire ungated run. The always-refuse baseline has 12 misses and four correct refusals. At 300/3, ungated selection answered two unsupported questions. Both 0.80 and 0.83 removed these, while 0.88 lost four additional supported answers. The best two settings tied on quality and 300/3 at 0.83 had the lowest combined stage time. Latencies vary with CPU and memory pressure.

**Real miss.** Question 5 asks about guide dogs. PET ranked first and contains the exception. Qwen selected GUEST instead. The validator declined the unrelated quote. For question 6 the selector picked COSTUME over DESK. These are failures even though neither produced a fabricated policy. A development pilot allowing a zero digit also declined the supported travel example. The final design constrains generation to selecting a passage and gives refusal responsibility to the API.

## Reproduction

Windows, RTX 5050 Laptop GPU (8,151 MiB reported, unused), CPU inference, initially about 3.4 GiB free system RAM. SDK 11.0.101, Npgsql 11.0.0, PostgreSQL 17.12, pgvector 1.0.0, xUnit 2.9.3, Python 3.12.16, ONNX Runtime 1.32.0 and llama-cpp-python 0.3.2. Version 0.3.38 failed CPU initialization on this machine. Model digests and prompt settings are pinned. Azure, cloud infrastructure and AI API charges were $0. Hardware, bandwidth and electricity costs were not measured.

The [recording](demo.cast) captures the real local API demo in asciicast v2 format. Play with `asciinema play evidence/demo.cast` or read the timestamped JSON. TRAVEL-04 changed from 14 to 21 calendar days. Tokyo price returned no citations. The repeated revision produced identical IDs and one passage, with zero older hits.

## Verification commands

Run from the repository root under PowerShell 7. The consolidated check script executes the following sequence and then launches a fixture API and asserts the demo. Both the working tree and a clean local clone passed 15 tests, zero failed, zero skipped. Roslynk open_solution and get_diagnostics returned zero errors and warnings in both solutions. The two working trees used the same isolated database volume and loopback model processes. The restart test checks readiness against the imported document before running the demo.

```powershell
docker compose config -q
docker compose up -d --wait
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet format --verify-no-changes --no-restore
dotnet test -c Release --no-build
$env:DOCQA_MODE='fixture'
dotnet src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll import fixtures/revisions/1.md
docker compose restart db
docker compose up -d --wait
# Or execute the sequence, including the HTTP checks
./scripts/check.ps1
```

During development, the local Python processes ran in separate shells after downloading and verifying weights. The recorded live demo used a third shell for the API and a fourth for the script.

```powershell
./scripts/models.ps1
.venv/Scripts/python scripts/local.py
.venv/Scripts/python scripts/generate.py
$env:DOCQA_MODE='local'
dotnet src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll
./scripts/demo.ps1
```

At D1 the runner defaulted to retrieval only. During D2 development it defaulted to all four answer configurations. Results now go to .local so that repeats cannot overwrite tracked evidence. The holdout ran only once. The clean clone repeated development only.

```powershell
dotnet run --project src/DocQa.Eval -c Release --no-restore
dotnet src/DocQa.Eval/bin/Release/net11.0/DocQa.Eval.dll
./scripts/score.ps1 dev evidence
# Original frozen evaluation only
./scripts/evaluate.ps1 holdout
# Clean clone verification
$clone=Join-Path $env:TEMP ('docqa-'+[guid]::NewGuid())
git clone --no-local . $clone
Set-Location $clone
./scripts/check.ps1
./scripts/evaluate.ps1 search
# Repeat live demo with the clone's API and original providers
./scripts/evaluate.ps1 dev
```

GitHub Actions, Linux execution, public access and independent human review remain unverified. No remote was created.


The [clean-clone development replay](clone-development.txt) reproduced the four score sets with zero operational errors. Timing varied. The 8.35-second recording comes from the LF checkout. The initial Windows demo used CRLF travel files and consequently had different revision hashes. A separate smoke test launched the complete stack with cached weights via `pwsh -NoProfile -File scripts/start.ps1` and passed `./scripts/demo.ps1`.
