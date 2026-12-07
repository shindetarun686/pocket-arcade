$ErrorActionPreference = 'Stop'
$project = $PSScriptRoot
$gradleProject = Join-Path $project 'Library\Bee\Android\Prj\IL2CPP\Gradle'
$toolchain = [IO.Path]::GetFullPath((Join-Path $project '..\analysis-input\tools\unity-android-build'))
foreach ($abi in @('armeabi-v7a','arm64-v8a')) {
    foreach ($library in @('libunity.so','libil2cpp.so','libmain.so')) {
        if (-not (Test-Path -LiteralPath (Join-Path $gradleProject "unityLibrary\src\main\jniLibs\$abi\$library"))) { throw "Missing native library: $abi/$library" }
    }
}
$java = Join-Path $toolchain 'OpenJDK\bin\java.exe'
$launcher = 'C:\Program Files\Unity\Hub\Editor\6000.3.28f1\Editor\Data\PlaybackEngines\AndroidPlayer\Tools\gradle\lib\gradle-launcher-9.3.1.jar'
$arguments = '-classpath "' + $launcher + '" org.gradle.launcher.GradleMain "-Dorg.gradle.jvmargs=-Xmx1536m" --no-daemon --max-workers=2 --no-parallel --console=plain assembleDebug'
$stdout = Join-Path $project 'Logs\android-package-stdout.log'
$stderr = Join-Path $project 'Logs\android-package-stderr.log'
$started = [DateTime]::UtcNow
$process = Start-Process -FilePath $java -ArgumentList $arguments -WorkingDirectory $gradleProject -WindowStyle Hidden -RedirectStandardOutput $stdout -RedirectStandardError $stderr -PassThru
[pscustomobject]@{processId=$process.Id; startedUtc=$started.ToString('O'); gradleProject=$gradleProject; stdout=$stdout; stderr=$stderr} | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $project 'Logs\android-package-process.json') -Encoding UTF8
Write-Output ('Gradle packaging started: PID ' + $process.Id)
