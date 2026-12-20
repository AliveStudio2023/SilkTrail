$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$node=(Get-Command node -ErrorAction Stop).Source
$files=@(Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Filter '*.test.cjs' -File | Sort-Object Name)
$files+=Get-Item -LiteralPath (Join-Path $root 'viewer.test.cjs')
foreach($f in $files){
 & $node $f.FullName
 if($LASTEXITCODE -ne 0){throw "Node test failed: $($f.Name)"}
}
$c=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if(!(Test-Path -LiteralPath $c)){throw 'Requires Windows .NET Framework 4.x compiler.'}
$tmp=Join-Path ([IO.Path]::GetTempPath()) ('SilkTrail-Public-Tests-'+[Guid]::NewGuid().ToString('N'))
[IO.Directory]::CreateDirectory($tmp)|Out-Null
$all=@(Get-ChildItem -LiteralPath (Join-Path $root 'src') -Filter '*.cs' -File | ForEach-Object FullName)
foreach($f in (Get-ChildItem -LiteralPath (Join-Path $root 'tests') -Filter '*.cs' -File | Sort-Object Name)){
 $exe=Join-Path $tmp ($f.BaseName+'.exe')
 $entry=if($f.BaseName -eq 'RecorderTests'){'Tests'}else{$f.BaseName}
 & $c /nologo /platform:x64 /target:exe ("/main:"+$entry) ("/out:"+$exe) /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /reference:System.Web.Extensions.dll @all $f.FullName
 if($LASTEXITCODE -ne 0){throw "C# compile failed: $($f.Name)"}
 $case=Join-Path $tmp $f.BaseName
 if($f.BaseName -eq 'LatestTrailPathTests'){
  $target=Join-Path $case 'trails'
  $alias=Join-Path $case 'alias'
  [IO.Directory]::CreateDirectory($target)|Out-Null
  New-Item -ItemType Junction -Path $alias -Target $target|Out-Null
  [IO.Directory]::Delete($target)
  & $exe $target $alias (Join-Path $case 'neighbor') $root
 }elseif($f.BaseName -in @('TrailFolderTests','PublicLauncherTests')){
  & $exe $root $case
 }else{
  & $exe $case
 }
 if($LASTEXITCODE -ne 0){throw "C# test failed: $($f.Name)"}
}
Write-Host "Tests passed. Local compiled test files: $tmp"
