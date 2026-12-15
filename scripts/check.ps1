$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$api='src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll'
$url='http://127.0.0.1:18663'
docker compose config -q
docker compose up -d --wait
dotnet restore --locked-mode
dotnet build -c Release --no-restore
dotnet format --verify-no-changes --no-restore
dotnet test -c Release --no-build
$env:DOCQA_MODE='fixture'
dotnet $api import fixtures/revisions/1.md
docker compose restart db
docker compose up -d --wait
$params=@{FilePath='dotnet';ArgumentList=$api;PassThru=$true}
if($IsWindows){$params.WindowStyle='Hidden'}
$worker=Start-Process @params
try{
    for($i=0;$i -lt 45;$i++){
        if($worker.HasExited){throw 'API stopped'}
        try{Invoke-RestMethod "$url/ready" | Out-Null;break}catch{Start-Sleep 1}
    }
    if($i -eq 45){throw 'Persistence check failed'}
    ./scripts/demo.ps1
}finally{if(!$worker.HasExited){$worker.Kill($true)}}
