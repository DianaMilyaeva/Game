# Windows x64, Visual Studio с компонентами C++ и .NET SDK 10
$ErrorActionPreference = 'Stop'
$vswhere = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
$msbuild = & $vswhere -latest -products '*' -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -find 'MSBuild\Current\Bin\amd64\MSBuild.exe' | Select-Object -First 1
if (!$msbuild) { throw 'MSBuild with C++ x64 support is required.' }

& $msbuild "$PSScriptRoot\..\CharacterCore\CharacterCore.vcxproj" -p:Configuration=Release -p:Platform=x64 -nologo -verbosity:minimal -nr:false
if ($LASTEXITCODE) { throw 'CharacterCore build failed.' }
Copy-Item "$PSScriptRoot\..\bin\x64\Release\CharacterCore.dll" "$PSScriptRoot\..\.native\CharacterCore.dll"

dotnet build "$PSScriptRoot\Grove.csproj" --nologo
if ($LASTEXITCODE) { throw 'Grove build failed.' }
