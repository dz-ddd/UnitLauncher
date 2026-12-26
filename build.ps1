param([string]$FFmpeg)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $output=New-Item -ItemType Directory -Path 'dist' -Force
    $tools=New-Item -ItemType Directory -Path 'build' -Force
    function Build-SequenceProject([string]$Project) {
        dotnet build $Project -c Release "-p:RestoreSources=$($tools.FullName)" -v minimal
        if($LASTEXITCODE -ne 0) { throw "Build failed for $Project" }
    }
    Build-SequenceProject 'tools\Render.csproj'
    $render='.\tools\bin\Release\net48\Render.exe'
    & $render
    if($LASTEXITCODE -ne 0) { throw 'Unable to render keyframes or icon.' }
    Build-SequenceProject 'tests\Verify.csproj'
    & '.\tests\bin\Release\net48\Verify.exe'
    if($LASTEXITCODE -ne 0) { throw 'Player verification failed.' }
    foreach($entry in 'ChatGPT.EVA.exe','预览与设置.exe') {
        Copy-Item -LiteralPath '.\src\bin\Release\net48\ChatGPT.EVA.exe' -Destination (Join-Path $output.FullName $entry) -Force
    }
    Copy-Item -LiteralPath '.\README.md' -Destination $output.FullName -Force
    if($FFmpeg) {
        & $render $FFmpeg
        if($LASTEXITCODE -ne 0) { throw 'Unable to export preview video.' }
    }
    $package=@('dist\ChatGPT.EVA.exe','dist\预览与设置.exe','dist\README.md')
    Compress-Archive -LiteralPath $package -DestinationPath '.\ChatGPT-EVA-Windows.zip' -Force
} finally {
    Pop-Location
}
