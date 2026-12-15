param($Mode='dev',$Folder='.local')
$labels=Get-Content "eval/$(if($Mode -eq 'holdout'){'holdout'}else{'dev'}).jsonl"|ConvertFrom-Json
foreach($file in Get-ChildItem "$Folder/$Mode-*.jsonl"){
    $cases=Get-Content $file.FullName|ConvertFrom-Json
    if($cases.Count -ne $labels.Count){throw 'Incomplete evaluation'}
    $thresholds=if($Mode -eq 'dev'){-1,0.8,0.83,0.88,2}else{0.83}
    foreach($gate in $thresholds){
        $ok=$falseAnswers=$miss=$refused=$errors=$hits=$tokens=$ms=$gen=0
        foreach($case in $cases){
            $label=$labels|Where-Object id -eq $case.id
            $hits+=[int]$case.hit
            $ms+=$case.retrievalMs
            if($case.error){$errors++;continue}
            if($Mode -eq 'search'){continue}
            $r=$case.reply
            $tokens+=$r.output.tokens
            if($case.ranks[0].score -ge $gate){$gen+=$r.generationMs}
            $row=$case.ranks|Where-Object id -eq $r.output.claim.id
            if($r.abstained -or $row.score -lt $gate){
                if($label.abstain){$refused++}else{$miss++}
            }elseif($row.section -in $label.sections -and $r.answer.Contains($label.facts[0]) -and $r.answer -ceq $row.excerpt){$ok++}
            else{$falseAnswers++}
        }
        "$($file.BaseName) gate=$gate hit=$hits supported=$ok false=$falseAnswers miss=$miss refused=$refused errors=$errors retrieval=$([math]::Round($ms)) generation=$([math]::Round($gen)) tokens=$tokens"
    }
}
