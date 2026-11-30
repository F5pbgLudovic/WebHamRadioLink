# Compile WebHamRadioLink en un exe autonome avec le compilateur fourni avec Windows (.NET Framework 4.x, C# 5). Rien à installer.
# Usage : .\build.ps1   (sortie : dist\WebHamRadioLink.exe ; l'exe précédent est renommé WebHamRadioLink-<ancienne version>.exe)
param([string]$Out = 'dist')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$csc  = Join-Path $env:WINDIR 'Microsoft.NET\Framework\v4.0.30319\csc.exe'
$bin  = [IO.Path]::Combine($root, $Out)
New-Item -ItemType Directory -Force $bin | Out-Null
$ver = ([regex]::Match((Get-Content (Join-Path $root 'src\Program.cs') -Raw), 'Version = "([^"]+)"')).Groups[1].Value
$exe = "$bin\WebHamRadioLink.exe"; $new = "$bin\WebHamRadioLink.new"; $vf = "$bin\version.txt"
$src = Get-ChildItem (Join-Path $root 'src') -Filter *.cs -Recurse | ForEach-Object { $_.FullName }
$a = @('/nologo', '/target:winexe', '/optimize+', '/platform:anycpu', '/codepage:65001', "/out:$new",
  '/r:System.dll', '/r:System.Core.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:System.Security.dll', '/r:System.Web.Extensions.dll')
$ico = Join-Path $root 'src\WebHamRadioLink.ico'
if (Test-Path $ico) { $a += "/win32icon:$ico" }
& $csc @a @src
if ($LASTEXITCODE -ne 0) { throw 'Compilation échouée' }
if (Test-Path $exe) {
  $old = if (Test-Path $vf) { (Get-Content $vf -Raw).Trim() } else { (Get-Item $exe).LastWriteTime.ToString('yyyyMMdd_HHmm') }
  $dst = "$bin\WebHamRadioLink-$old.exe"; if (Test-Path $dst) { $dst = "$bin\WebHamRadioLink-$old-" + (Get-Date).ToString('HHmmss') + '.exe' }
  Move-Item $exe $dst
}
Move-Item $new $exe
$ver | Set-Content $vf
"OK -> $exe ($ver)"
