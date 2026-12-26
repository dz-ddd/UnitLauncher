param([string]$FFmpeg)

$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath (Split-Path -Parent $PSScriptRoot)
try {
    $tools = New-Item -ItemType Directory -Path 'build' -Force
    $folder = New-Item -ItemType Directory -Path 'dist\UnitLauncher' -Force
    $project = 'launcher-checks\LauncherChecks.csproj'
    dotnet build $project -c Release "-p:RestoreSources=$($tools.FullName)" -p:NuGetAudit=false --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Cannot build UnitLauncher' }
    $checks = '.\launcher-checks\bin\Release\net48\LauncherChecks.exe'
    & $checks test
    if ($LASTEXITCODE -ne 0) { throw 'Launcher verification failed' }

    $package = @()
    foreach ($file in 'UnitLauncher.exe','UnitLauncher.exe.config') {
        $source = Join-Path 'launcher\bin\Release\net48' $file
        $target = Join-Path $folder.FullName $file
        Copy-Item -LiteralPath $source -Destination $target -Force
        $package += $target
    }
    $readme = Join-Path $folder.FullName 'README.md'
    Copy-Item -LiteralPath 'launcher\README.md' -Destination $readme -Force
    $package += $readme
    # Portable templates and native client imports. Do not enumerate the user's personal themes.
    Copy-Item -LiteralPath 'launcher\Themes' -Destination $folder.FullName -Recurse -Force
    $package += (Get-Item -LiteralPath 'launcher\Themes').FullName
    $native = Join-Path $folder.FullName 'NativeThemes'
    & $checks export-ui $native
    if ($LASTEXITCODE -ne 0) { throw 'Cannot export native themes' }
    $package += $native
    Compress-Archive -LiteralPath $package -DestinationPath 'dist\UnitLauncher-Windows.zip' -Force

    # Workspace-only launch links. Keep absolute paths out of the portable package.
    $shell = New-Object -ComObject WScript.Shell
    $names = [ordered]@{
        'Windows-Preview'='--launch windows'; 'ChatGPT'='--launch gpt'
        'Gemini'='--launch gemini'; 'Antigravity'='--launch antigravity'
        'ChatGPT-Themes'='--themes gpt'; 'Antigravity-Themes'='--themes antigravity'
    }
    foreach ($item in $names.GetEnumerator()) {
        $file = Join-Path $folder.FullName ($item.Key+'.lnk')
        $link = $shell.CreateShortcut($file)
        if (Test-Path -LiteralPath $file) {
            if ($link.TargetPath -ne $package[0]) { throw "Existing unrelated link: $file" }
        }
        $link.TargetPath = $package[0]
        $link.WorkingDirectory = $folder.FullName
        $link.Arguments = $item.Value
        $link.IconLocation = $package[0]+',0'
        $link.Save()
    }
    Write-Output "Ready $($package[0])"

    if ($FFmpeg) {
        & $checks $FFmpeg windows gemini antigravity gpt
        if ($LASTEXITCODE -ne 0) { throw 'Cannot export MP4 previews' }
    }
}
finally {
    Pop-Location
}
