#requires -Version 7.0
param([string]$LocalModel,[switch]$Download)
$ErrorActionPreference='Stop'
$project=Split-Path -Parent $PSScriptRoot
$dev=Join-Path $project '制作文件\代码'
$root=Join-Path $project 'build' ('transfer-'+[guid]::NewGuid().ToString('N'))
$null=[IO.Directory]::CreateDirectory($root)
$csc=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$bin=Join-Path $root 'TransferTests.exe'
& $csc /nologo /warnaserror+ /codepage:65001 /platform:x64 "/out:$bin" /reference:System.Security.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll (Join-Path $dev 'ChatSettings.cs') (Join-Path $dev 'ModelInstaller.cs') (Join-Path $PSScriptRoot 'TransferTests.cs')
if($LASTEXITCODE){throw "编译测试失败"}
$params=@((Join-Path $root 'data'))
if($LocalModel){$params+=(Resolve-Path -LiteralPath $LocalModel).Path}
elseif($Download){$params+='download'}
& $bin @params
if($LASTEXITCODE){throw "传输测试失败"}
$root
