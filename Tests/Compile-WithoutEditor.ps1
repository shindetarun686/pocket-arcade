param([string]$EditorData = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Data')
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$outputDir = Join-Path $projectRoot 'Temp\CompileCheck'
New-Item -ItemType Directory -Path $outputDir -Force | Out-Null
$compiler = Join-Path $EditorData 'DotNetSdkRoslyn\csc.dll'
$runtime = Join-Path $EditorData 'NetCoreRuntime\dotnet.exe'
$framework = Join-Path $EditorData 'MonoBleedingEdge\lib\mono\unityjit-win32'
$engine = Join-Path $EditorData 'Managed\UnityEngine'
$ugui = Join-Path $EditorData 'Resources\PackageManager\BuiltInPackages\com.unity.ugui\Runtime\UGUI'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'Unity C# compiler was not found.' }
$references = @(
    Get-ChildItem -LiteralPath $engine -Filter '*.dll' -File
    foreach ($name in @('mscorlib.dll','System.dll','System.Core.dll')) { Get-Item -LiteralPath (Join-Path $framework $name) }
    Get-Item -LiteralPath (Join-Path $framework 'Facades\netstandard.dll')
)
$baseArgs = @('-nologo','-target:library','-nostdlib+','-langversion:latest')
$baseArgs += $references | ForEach-Object { '-r:"' + $_.FullName + '"' }
$uiOutput = Join-Path $outputDir 'UnityEngine.UI.dll'
$uiArgs = $baseArgs + @('-out:"' + $uiOutput + '"')
$uiArgs += Get-ChildItem -LiteralPath $ugui -Recurse -File -Filter '*.cs' | ForEach-Object { '"' + $_.FullName + '"' }
$uiResponse = Join-Path $outputDir 'ugui.rsp'
[IO.File]::WriteAllLines($uiResponse, $uiArgs)
& $runtime $compiler "@$uiResponse"
if ($LASTEXITCODE -ne 0) { throw 'Unity UI reference compilation failed.' }
$gameArgs = $baseArgs + @(
    ('-r:"' + $uiOutput + '"')
    ('-out:"' + (Join-Path $outputDir 'PocketArcade.dll') + '"')
)
$gameArgs += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\Scripts') -Filter '*.cs' -File | ForEach-Object { '"' + $_.FullName + '"' }
$gameResponse = Join-Path $outputDir 'game.rsp'
[IO.File]::WriteAllLines($gameResponse, $gameArgs)
& $runtime $compiler "@$gameResponse"
if ($LASTEXITCODE -ne 0) { throw 'Game script compilation failed.' }
$editorArgs = $baseArgs + @(
    '-define:UNITY_EDITOR'
    ('-r:"' + (Join-Path $outputDir 'PocketArcade.dll') + '"')
    ('-r:"' + $uiOutput + '"')
    ('-out:"' + (Join-Path $outputDir 'PocketArcade.Editor.dll') + '"')
)
$editorArgs += Get-ChildItem -LiteralPath (Join-Path $EditorData 'Managed') -Recurse -Filter 'UnityEditor*.dll' -File | ForEach-Object { '-r:"' + $_.FullName + '"' }
$editorArgs += '-r:"' + (Join-Path $EditorData 'PlaybackEngines\AndroidPlayer\UnityEditor.Android.Extensions.dll') + '"'
$editorArgs += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Assets\Editor') -Filter '*.cs' -File | ForEach-Object { '"' + $_.FullName + '"' }
$editorResponse = Join-Path $outputDir 'editor.rsp'
[IO.File]::WriteAllLines($editorResponse, $editorArgs)
& $runtime $compiler "@$editorResponse"
if ($LASTEXITCODE -ne 0) { throw 'Editor build script compilation failed.' }
Write-Output 'PASS: game and Editor build scripts compile against installed Unity assemblies. This does not run Unity or produce a player build.'
