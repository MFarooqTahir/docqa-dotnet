param([switch]$Fixture,[switch]$ExistingModels)
$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$api='src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll'
$url='http://127.0.0.1:18663'

$env:DOCQA_MODE=if($Fixture){'fixture'}else{'local'}
docker compose up -d --wait
dotnet restore --locked-mode
dotnet build -c Release --no-restore
$workers=@()
try {
    if(!$Fixture -and !$ExistingModels){
        ./scripts/models.ps1
        if(!(Test-Path .venv)){uv venv --python 3.12}
        uv pip install --only-binary :all: --extra-index-url https://abetlen.github.io/llama-cpp-python/whl/cpu -r requirements.txt
        $python=if($IsWindows){'.venv/Scripts/python.exe'}else{'.venv/bin/python'}
        foreach($script in 'local','generate'){
            $params=@{FilePath=$python;ArgumentList="scripts/$script.py";PassThru=$true}
            if($IsWindows){$params.WindowStyle='Hidden'}
            $workers+=Start-Process @params
        }
        foreach($port in 18662,18664){
            for($i=0;$i -lt 60;$i++){
                if($workers.HasExited -contains $true){throw 'Local provider exited'}
                try{$client=[Net.Sockets.TcpClient]::new('127.0.0.1',$port);$client.Dispose();break}catch{Start-Sleep 1}
            }
            if($i -eq 60){throw 'Provider startup timed out'}
        }
    }
    dotnet $api import corpus/handbook.md
    dotnet $api
}finally{foreach($worker in $workers){if(!$worker.HasExited){$worker.Kill($true)}}}
