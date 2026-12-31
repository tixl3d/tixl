# Build a complete TiXL release (Player published + Editor with all dependencies)
# Used by: installer.iss (local) and .github/actions/build/action.yml (CI)
#
# Usage:
#   pwsh Installer/Windows/build-release.ps1              # full build
#   pwsh Installer/Windows/build-release.ps1 -SkipRestore # skip dotnet restore (CI may restore separately)
#   -ExtensionVersion 4.4.0.5                              # version for the extension packages (default: Tixl.props)
#
# Optional operator packages (Settings -> Extensions) are packed into Installer/Windows/Output/extensions when
# Python 3 is installed; without it that step is skipped with a warning.

param([switch]$SkipRestore, [string]$ExtensionVersion)

$ErrorActionPreference = "Stop"
# Windows PowerShell's progress bar slows Invoke-WebRequest down by an order of magnitude.
$ProgressPreference = "SilentlyContinue"
$root = Resolve-Path "$PSScriptRoot/../.."

# The Editor ships with its own .NET runtime, as on Linux and macOS, so users install nothing for it.
$editorRuntime = "-p:TixlEditorRuntime=win-x64"

if (-not $SkipRestore) {
    Write-Host "Restoring dependencies..." -ForegroundColor Cyan
    dotnet restore "$root/t3.sln" $editorRuntime
    if ($LASTEXITCODE -ne 0) { throw "dotnet restore failed" }
}

Write-Host "Publishing Player (self-contained, win-x64)..." -ForegroundColor Cyan
dotnet publish "$root/Player/Player.csproj" -c Release -p:PublishProfile=FolderProfile
if ($LASTEXITCODE -ne 0) { throw "dotnet publish Player failed" }

Write-Host "Building solution in Release mode..." -ForegroundColor Cyan
dotnet build "$root/t3.sln" -c Release --no-restore $editorRuntime
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed" }

# Download installer dependencies if missing
$downloadsDir = "$PSScriptRoot/dependencies/downloads"
New-Item -ItemType Directory -Force -Path $downloadsDir | Out-Null

$deps = @(
    @{ File = "VC_redist.x64.exe"; Url = "https://aka.ms/vs/17/release/vc_redist.x64.exe" }
)

# The Vulkan backend compiles shaders with slangc. The version comes from the compiler's pin so the two can't drift.
$slangSource = Get-Content "$root/Core/Resource/ShaderCompiling/SlangShaderCompiler.cs" -Raw
if ($slangSource -notmatch 'PinnedVersion\s*=\s*"([^"]+)"') { throw "Could not read SlangShaderCompiler.PinnedVersion" }
$slangVersion = $Matches[1]
$slangZip = "slang-$slangVersion-windows-x86_64.zip"
$deps += @{ File = $slangZip; Url = "https://github.com/shader-slang/slang/releases/download/v$slangVersion/$slangZip" }

foreach ($dep in $deps) {
    $path = Join-Path $downloadsDir $dep.File
    if (-not (Test-Path $path)) {
        Write-Host "Downloading $($dep.File)..." -ForegroundColor Cyan
        Invoke-WebRequest -Uri $dep.Url -OutFile $path
    } else {
        Write-Host "$($dep.File) already present, skipping download." -ForegroundColor DarkGray
    }
}

# Only what slangc needs for HLSL -> SPIR-V (~33 MB of the release's ~150 MB bin/; slang-llvm alone is 80 MB and
# only serves CPU targets). SlangShaderCompiler.FindCompiler looks for it in <app>/slang/bin.
Write-Host "Bundling slangc $slangVersion..." -ForegroundColor Cyan
$slangStaging = Join-Path ([System.IO.Path]::GetTempPath()) "tixl-slang-$slangVersion"
if (Test-Path $slangStaging) { Remove-Item -Recurse -Force $slangStaging }
# Not Expand-Archive: Windows PowerShell started from PowerShell 7 (iscc's Exec, run from a pwsh prompt) inherits its
# PSModulePath and loads PowerShell 7's archive module, which calls a ZipFile overload .NET Framework lacks.
Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::ExtractToDirectory((Join-Path $downloadsDir $slangZip), $slangStaging)
$slangTarget = "$root/Editor/bin/Release/net10.0/slang"
if (Test-Path $slangTarget) { Remove-Item -Recurse -Force $slangTarget }
New-Item -ItemType Directory -Force -Path "$slangTarget/bin" | Out-Null
foreach ($file in @("slangc.exe", "slang.dll", "slang-compiler.dll", "slang-glslang.dll", "slang-glsl-module.dll")) {
    Copy-Item "$slangStaging/bin/$file" "$slangTarget/bin/"
}
Copy-Item "$slangStaging/LICENSE" "$slangTarget/"
Remove-Item -Recurse -Force $slangStaging
if (-not (Test-Path "$slangTarget/bin/slangc.exe")) { throw "slangc.exe missing after unpacking $slangZip" }

Write-Host "Packing extensions..." -ForegroundColor Cyan
$extensionsDir = "$PSScriptRoot/Output/extensions"
if (Test-Path $extensionsDir) { Remove-Item -Recurse -Force $extensionsDir }

# "python" can be the Microsoft Store placeholder, which exists but doesn't run; only accept one that does.
$python = $null
foreach ($candidate in @("py", "python", "python3")) {
    if (-not (Get-Command $candidate -ErrorAction SilentlyContinue)) { continue }
    # With ErrorActionPreference Stop, Windows PowerShell turns redirected stderr into a terminating error
    try {
        & $candidate --version *> $null
        if ($LASTEXITCODE -eq 0) { $python = $candidate; break }
    } catch { }
}

if ($python) {
    # Next to the Editor, where Help > Third-Party Licenses looks for it.
    $payload = "$root/Editor/bin/Release/net10.0"
    & $python "$root/Installer/check-licences.py" --notices "$payload/THIRD-PARTY-NOTICES.txt" --platform win-x64
    if ($LASTEXITCODE -ne 0) { throw "licence check failed" }
    Copy-Item "$payload/THIRD-PARTY-NOTICES.txt" "$payload/Player/THIRD-PARTY-NOTICES.txt"

    $packArgs = @("$root/Installer/pack-extensions.py", $extensionsDir)
    if ($ExtensionVersion) { $packArgs += @("--version", $ExtensionVersion) }
    & $python @packArgs
    if ($LASTEXITCODE -ne 0) { throw "packing extensions failed" }
} else {
    Write-Warning "Python 3 not found: extensions were not packed and THIRD-PARTY-NOTICES.txt is missing. Install it (e.g. winget install Python.Python.3.12)."
}

Write-Host "Release build complete." -ForegroundColor Green
