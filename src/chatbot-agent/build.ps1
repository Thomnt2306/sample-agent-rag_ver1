# build.ps1 for chatbot-agent

$appName = "chatbot-agent"
$publishDir = "./publish"
$timestamp = Get-Date -Format "yyyyMMddHHmm"
$targetFolder = "D:/cw_publish/AXChatBot" # use to store zip file

# Determine version
$version = "1.0.0"
if (Test-Path "./main.py") {
    $mainContent = Get-Content "./main.py" -Raw
    if ($mainContent -match 'version\s*=\s*"([^"]+)"') {
        $version = $Matches[1]
    }
}

$IsWinPlatform = [System.Runtime.InteropServices.RuntimeInformation]::IsOSPlatform(
    [System.Runtime.InteropServices.OSPlatform]::Windows
)

Write-Host "📌 Version: $version"
Write-Host "📌 Timestamp: $timestamp"
Write-Host "📁 Publish Output: $publishDir"
Write-Host "📌 Is-WindowOS: $IsWinPlatform"

# Prepare ZIP info
$zipFileName = "$appName-$version.zip"
$zipPath = Join-Path $publishDir $zipFileName

# Determine 7-Zip path
if ($IsWinPlatform) {
    $sevenZip = "C:/Program Files/7-Zip/7z.exe"
} else {
    $sevenZip = "7z"  # assumes p7zip-full installed on Linux
}

# Reset publish folder to avoid nesting
if (Test-Path $publishDir) {
    Write-Host "🧹 Cleaning old publish directory: $publishDir"
    Remove-Item -Recurse -Force $publishDir
}
New-Item -ItemType Directory -Path $publishDir | Out-Null

# Copy necessary files & folders
Write-Host "`n🚀 Copying project files to publish directory..."
$itemsToCopy = @("main.py", "config.py", "requirements.txt", "__init__.py",".env.example", "agent", "api")
foreach ($item in $itemsToCopy) {
    if (Test-Path $item) {
        $dest = Join-Path $publishDir $item
        Write-Host "  Copying $item -> $dest"
        Copy-Item -Path $item -Destination $dest -Recurse -Force
    }
}

# Copy .venv if exists
$venvPath = "./.venv"
if (Test-Path $venvPath) {
    Write-Host "`n📦 Copying .venv environment..."
    $destVenv = Join-Path $publishDir ".venv"
    Copy-Item -Path $venvPath -Destination $destVenv -Recurse -Force
} else {
    Write-Warning "⚠️ .venv not found. Deployment will not include virtual environment."
}

# Clean __pycache__ in publish directory
Write-Host "🧹 Cleaning __pycache__ files in publish directory..."
Get-ChildItem -Path $publishDir -Filter "__pycache__" -Recurse -ErrorAction SilentlyContinue | Remove-Item -Recurse -Force

# Rename config for safety
$envExamplePath = Join-Path $publishDir ".env example"
$envPublishPath = Join-Path $publishDir ".env.publish"
if (Test-Path $envExamplePath) {
    Write-Host "🔐 Renaming .env example → .env.publish"
    Move-Item $envExamplePath $envPublishPath -Force
} else {
    # Try with .env.example
    $envExamplePath2 = Join-Path $publishDir ".env.example"
    if (Test-Path $envExamplePath2) {
        Write-Host "🔐 Renaming .env.example → .env.publish"
        Move-Item $envExamplePath2 $envPublishPath -Force
    } else {
        Write-Warning "⚠️ .env example file not found"
    }
}

# ZIP using 7-Zip
Write-Host "`n📦 Creating ZIP file: $zipPath"

if (-not (Get-Command $sevenZip -ErrorAction SilentlyContinue)) {
    Write-Warning "⚠️  7-Zip not found: $sevenZip. Skipping zip step."
} else {
    $args = @(
        'a',
        '-tzip',
        $zipPath,
        "$publishDir/*",
        '-xr!*.zip',
        '-xr!*.rar',
        "-xr!$zipFileName"
    )

    Write-Host "▶️ Running: $sevenZip $($args -join ' ')"
    Start-Process -FilePath $sevenZip -ArgumentList $args -Wait -NoNewWindow

    if (Test-Path $zipPath) {
        Write-Host "✅ ZIP created: $zipPath"
    } else {
        Write-Warning "❌ ZIP was not created."
    }
}

# Optionally copy ZIP to local target folder (only on Windows)
if ($IsWinPlatform) {
    if (-not (Test-Path $targetFolder)) {
        Write-Host "📂 Creating target folder: $targetFolder"
        New-Item -Path $targetFolder -ItemType Directory | Out-Null
    }

    if (Test-Path $zipPath) {
        $targetZipPath = Join-Path $targetFolder (Split-Path $zipPath -Leaf)
        Copy-Item $zipPath -Destination $targetZipPath -Force
        Write-Host "📥 Copied ZIP to: $targetZipPath"
    } else {
        Write-Warning "⚠️ ZIP file not found, cannot copy to local target folder."
    }
}
