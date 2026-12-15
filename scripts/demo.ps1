$ErrorActionPreference='Stop'
$PSNativeCommandUseErrorActionPreference=$true
Set-Location "$PSScriptRoot/.."
$api='src/DocQa.Api/bin/Release/net11.0/DocQa.Api.dll'
$url='http://127.0.0.1:18663'
if(!$env:DOCQA_MODE){$env:DOCQA_MODE='local'}
$clock=[Diagnostics.Stopwatch]::StartNew()
$cast=@{version=2;width=100;height=26;title="DocQA $env:DOCQA_MODE"}|ConvertTo-Json -Compress
function Show-Step($message){
    Write-Host $message
    $script:cast+="`n"+(ConvertTo-Json -InputObject @($clock.Elapsed.TotalSeconds,'o',"$message`r`n") -Compress)
}
function Ask-Policy($question,$endpoint='answer'){
    Invoke-RestMethod "$url/$endpoint" -Method Post -ContentType application/json -Body (@{question=$question;k=3}|ConvertTo-Json)
}
$q="How long do I have to submit my hotel receipt?"
$gap="What is the maximum reimbursable hotel room rate in Tokyo?"
Show-Step "DocQA | $env:DOCQA_MODE | local PostgreSQL"
foreach($i in 1,2){
    $ids=dotnet $api import "fixtures/revisions/$i.md"
    if($i -eq 2){
        $again=dotnet $api import fixtures/revisions/2.md
        if($again -ne $ids){throw 'IDs changed'}
        Show-Step 'Revision 2 imported twice | 1 passage each | identical IDs'
    }
    $r=Ask-Policy $q
    $p=$r.citations[0]
    $rows=@(Ask-Policy $q search | ForEach-Object {$_})
    if($r.abstained -or $p.quote -notmatch "$($i*7+7) calendar days" -or $rows.Count -ne 1 -or $rows[0].revision -ne $p.revision){throw ($r|ConvertTo-Json -Depth 5)}
    Show-Step "$q`r`n$($p.quote)`r`n$($p.section) | revision $($p.revision)"
    if($i -eq 1){
        $old=$p.revision
        $r=Ask-Policy $gap
        if(!$r.abstained -or $r.citations.Count){throw 'Unsupported claim'}
        Show-Step "$gap`r`n$($r.answer) | 0 citations"
    }elseif($old -eq $p.revision){throw 'Stale revision'}
}
Show-Step 'Superseded hits = 0'
New-Item -Force -Type Directory .local | Out-Null
$cast | Set-Content .local/demo.cast
