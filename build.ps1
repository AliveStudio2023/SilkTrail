$ErrorActionPreference='Stop'
$c='C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path $c)){throw 'Requires Windows .NET Framework 4.x, x64, with built-in C# compiler.'}
$all=@(Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot 'src') -Filter '*.cs' | % FullName)
& $c /nologo /platform:x64 /optimize+ /target:winexe ('/out:'+(Join-Path $PSScriptRoot 'SilkTrail-local-build.exe')) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll @all
exit $LASTEXITCODE