param([ValidateSet('dev','holdout','search')]$Mode='dev')
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$api='src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll'
$url='http://127.0.0.1:18663'

foreach($item in (Get-Content eval/manifest.json -Raw|ConvertFrom-Json)){
    $path=if($item.File -eq 'handbook.md'){'corpus/handbook.md'}else{"eval/$($item.File)"}
    if((Get-FileHash $path).Hash -ne $item.Hash){throw "Changed input $path"}
}
docker compose up -d --wait
dotnet restore --locked-mode
dotnet build -c Release --no-restore
New-Item .local -ItemType Directory -Force | Out-Null
$env:DOCQA_OUTPUT='.local'
dotnet src/DocQa.Eval/bin/Release/net11.0/DocQa.Eval.dll $Mode
./scripts/score.ps1 $Mode
