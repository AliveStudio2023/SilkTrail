$ErrorActionPreference='Stop'
function Get-Sha256([string]$Path){
 $h=[Security.Cryptography.SHA256]::Create()
 $stream=[IO.File]::OpenRead($Path)
 try{return [BitConverter]::ToString($h.ComputeHash($stream)).Replace('-','')}
 finally{$stream.Dispose();$h.Dispose()}
}

$v=Join-Path $PSScriptRoot 'CommunityHD.html'
$p=Join-Path $PSScriptRoot 'src\PrivateOriginalViewer.cs'
$pin=[regex]::Match([IO.File]::ReadAllText($p),'SeedSha="([0-9A-F]{64})"')
if(!$pin.Success -or (Get-Sha256 $v) -cne $pin.Groups[1].Value){
  throw 'Template pin is obsolete. Verify the final CommunityHD.html and update PrivateOriginalViewer.SeedSha before building.'
}
$c=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $c)){throw 'Requires Windows .NET Framework 4.x, x64, with built-in C# compiler.'}
$all=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | % FullName)
& $c /nologo /platform:x64 /optimize+ /target:winexe ('/out:'+(Join-Path $PSScriptRoot 'SilkTrail-local-build.exe')) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll @all
exit $LASTEXITCODE