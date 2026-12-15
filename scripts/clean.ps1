$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$api='src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll'
$url='http://127.0.0.1:18663'
docker compose -p docqa down --volumes
