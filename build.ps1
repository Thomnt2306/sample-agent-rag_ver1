param(
    [Parameter(Position=0, Mandatory=$false)]
    [ValidateSet("webapp", "agent", "dms-mcp", "all")]
    [string]$project
)

function Build-Project {
    param(
        [string]$Path
    )
    Write-Host "Building project at $Path..." -ForegroundColor Cyan
    Push-Location $Path
    try {
        if (Test-Path './build.ps1') {
            & ./build.ps1
        } else {
            Write-Error "No build.ps1 found in $Path"
        }
    } finally {
        Pop-Location
    }
    Write-Host "Finished building project at $Path." -ForegroundColor Green
    Write-Host "==============================" -ForegroundColor Green

}


function Show-Help {
    Write-Host "Usage: .\\build.ps1 <project>" -ForegroundColor Yellow
    Write-Host "  <project>: webapp | agent | dms-mcp | all" -ForegroundColor Yellow
    Write-Host "Examples:" -ForegroundColor Yellow
    Write-Host "  .\\build.ps1 webapp" -ForegroundColor Yellow
    Write-Host "  .\\build.ps1 agent" -ForegroundColor Yellow
    Write-Host "  .\\build.ps1 dms-mcp" -ForegroundColor Yellow
    Write-Host "  .\\build.ps1 all" -ForegroundColor Yellow
}
   

if (-not $project) {
    Show-Help
    exit 1
}

switch ($project) {
    "webapp" {
        Build-Project -Path "src/chatbot-man/AXChatbot.Web"
    }
    "agent" {
        Build-Project -Path "src/chatbot-agent"
    }
    "dms-mcp" {
        Build-Project -Path "src/dms-mcp"
    }
    "all" {
        Build-Project -Path "src/chatbot-man/AXChatbot.Web"
        Build-Project -Path "src/chatbot-agent"
        Build-Project -Path "src/dms-mcp"
    }
    default {
        Show-Help
        exit 1
    }
}
