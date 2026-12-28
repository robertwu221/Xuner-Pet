#requires -Version 7.0
# Restore only pinned runtime files. This script never installs a language model.
[CmdletBinding()]
param([string]$Package)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$manifest=Get-Content -LiteralPath (Join-Path $PSScriptRoot 'components.json') -Encoding utf8 -Raw | ConvertFrom-Json -AsHashtable
$checksums=@{
    runtime='6ddc1b22f4d41c191097cb1474e6ccc64d76f006c2b178cb04c61e64cddc103f'
    vulkan='77549767d85ad0fa04d8c5823394baad7b24ee032e2f444b065c65d51e125a07'
}
$platforms=@{runtime='cpu'; vulkan='vulkan'}
$cache=Join-Path $project 'build' 'llama-b13368'
$null=[IO.Directory]::CreateDirectory($cache)
if($Package){$zip=(Resolve-Path -LiteralPath $Package).Path}
foreach($mode in 'runtime','vulkan'){
    if(!$Package){
        $file='llama-b13368-bin-win-'+$platforms[$mode]+'-x64.zip'
        $zip=Join-Path $cache $file
        if(!(Test-Path -LiteralPath $zip)){
            $link=[Uri]::new([Uri]'https://github.com/ggml-org/llama.cpp/releases/download/b13368/',$file)
            Invoke-WebRequest -Uri $link -OutFile $zip
        }
        if((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash -ne $checksums[$mode]){
            throw "SHA-256 不符，请移走下载文件后重试 $zip"
        }
    }
    $targetDir=Join-Path $project '本地对话' $mode
    $null=[IO.Directory]::CreateDirectory($targetDir)
    $archive=[IO.Compression.ZipFile]::OpenRead($zip)
    try{
        $files=@($manifest.Keys | Where-Object { $_.StartsWith("本地对话/$mode/") })
        foreach($key in $files){
            $baseName=[IO.Path]::GetFileName($key)
            $dest=Join-Path $targetDir $baseName
            $hash=$manifest[$key].sha256
            if(Test-Path -LiteralPath $dest){
                if((Get-FileHash -LiteralPath $dest -Algorithm SHA256).Hash -ne $hash){throw "已存在不同版本，请先移走 $dest"}
                continue
            }
            if($Package){$entry=$archive.GetEntry("Xuner-Pet/$key")}
            else{$entry=$archive.Entries | Where-Object {$_.Name -ceq $baseName -and $_.Length -eq $manifest[$key].bytes} | Select-Object -First 1}
            if(!$entry -or $entry.Length -ne $manifest[$key].bytes){throw "归档内没有所需组件 $key"}
            $tmp=Join-Path $cache ([guid]::NewGuid().ToString('N')+'.part')
            [IO.Compression.ZipFileExtensions]::ExtractToFile($entry,$tmp,$false)
            if((Get-FileHash -LiteralPath $tmp -Algorithm SHA256).Hash -ne $hash){throw "组件校验失败 $key"}
            [IO.File]::Move($tmp,$dest)
        }
        Write-Output "$mode verified $($files.Count)"
    }finally{$archive.Dispose()}
}
