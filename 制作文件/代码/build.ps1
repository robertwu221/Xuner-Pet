param([string]$Work, [switch]$Check, [switch]$TestGPU)
$ErrorActionPreference='Stop'
$dev=$PSScriptRoot
$proj=Split-Path -Parent (Split-Path -Parent $dev)
if(-not $Work){$Work=Join-Path (Join-Path $proj 'build') ([DateTime]::Now.ToString('yyyyMMdd-HHmmss-fff'))}
$null=[IO.Directory]::CreateDirectory($Work)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(-not (Test-Path -LiteralPath $csc)){throw "未找到 .NET Framework 编译器 $csc"}
$bin=Join-Path $proj '梵醺儿桌宠V7.exe'
$opt=@('/nologo','/warnaserror+','/utf8output','/codepage:65001','/target:winexe','/platform:x64','/optimize+','/reference:System.Web.Extensions.dll','/reference:System.Security.dll','/reference:System.Drawing.dll','/reference:System.Windows.Forms.dll',('/out:"'+$bin+'"'),('/win32icon:"'+(Join-Path $dev 'pet.ico')+'"'))
$flight=Get-Content -LiteralPath (Join-Path $dev 'Flight.cs') -Raw -Encoding UTF8
$names=([regex]::Match($flight,'Names=\{([^}]+)\}').Groups[1].Value -split ',')|ForEach-Object {$_.Trim().Trim('"')}
$nVoice=(Get-Content -LiteralPath (Join-Path (Split-Path -Parent $dev) '日语对白.json') -Raw -Encoding UTF8 |ConvertFrom-Json).Count
if($names.Count -ne 58 -or $nVoice -ne 80){throw '角色或音频清单不完整'}
foreach($p in 'Q','P'){
    $prefix=if($p -eq 'Q'){'Q版'}else{'像素96'}
    foreach($i in 0..57){
        $file=Join-Path (Join-Path $proj '透明素材') ('{0}-{1}.png' -f $prefix,$names[$i])
        $opt+=('/resource:"'+$file+'",'+$p+$i+'.png')
    }
    foreach($i in 0..($nVoice-1)){
        $res='{0}{1}.wav' -f $p,$i
        $opt+=('/resource:"'+(Join-Path (Join-Path $proj '日语语音') $res)+'",'+$res)
    }
}
$inputs=Get-ChildItem -LiteralPath $dev -File -Filter '*.cs'|Where-Object {$_.Name -ne 'Teaser.cs'}|ForEach-Object {'"'+$_.FullName+'"'}
$rsp=Join-Path $Work 'build.rsp'
[IO.File]::WriteAllLines($rsp,([string[]]($opt+$inputs)),[Text.UTF8Encoding]::new($true))
& $csc ('@'+$rsp)
if($LASTEXITCODE){throw 'V7 编译未通过'}
if($Check){
    $Work=Join-Path $Work ('checks-'+[guid]::NewGuid().ToString('N'))
    $null=[IO.Directory]::CreateDirectory($Work)
    $previous=$env:XUNER_TEST_GPU
    try{
        $env:XUNER_TEST_GPU=if($TestGPU){'1'}else{'0'}
        $process=Start-Process -FilePath $bin -ArgumentList @('--verify',('"{0}"' -f $Work)) -WorkingDirectory $Work -WindowStyle Hidden -Wait -PassThru
        if($process.ExitCode -ne 0){
            $errorLog=Join-Path $Work 'check-error.txt'
            if(Test-Path -LiteralPath $errorLog){Get-Content -LiteralPath $errorLog -Raw -Encoding UTF8}
            throw "自检未通过 $($process.ExitCode)"
        }
        Get-Content -LiteralPath (Join-Path $Work 'check-ok.txt') -Encoding UTF8
    }finally{$env:XUNER_TEST_GPU=$previous}
}
Get-Item -LiteralPath $bin | Select-Object FullName,Length
