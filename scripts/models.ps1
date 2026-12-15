$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
New-Item -Force -ItemType Directory weights | Out-Null
function Get-Weight($repo,$name,$hash){
  $path="weights/$name"
  if(!(Test-Path $path)){curl -fLsS --retry 3 "https://huggingface.co/$repo/$name" -o "$path.part"
    if($LASTEXITCODE){throw "download failed"}
    Move-Item "$path.part" $path}
  if((Get-FileHash $path).Hash -ne $hash){throw "Invalid $name"}
}
$j='jinaai/jina-embeddings-v2-small-en/resolve/44e7d1d6caec8c883c2d4b207588504d519788d0'
Get-Weight $j tokenizer.json e9f999ac74497843ed9f4303246a8f43d9f100ee8aab8e133667903f447ceb48
Get-Weight $j model.onnx 974fdefe71fc9889258f569132b35acae6278874c8d09dbdf7806d23ad0b4497
Get-Weight Qwen/Qwen2.5-0.5B-Instruct-GGUF/resolve/9217f5db79a29953eb74d5343926648285ec7e67 qwen2.5-0.5b-instruct-q4_k_m.gguf 74a4da8c9fdbcd15bd1f6d01d621410d31c6fc00986f5eb687824e7b93d7a9db
