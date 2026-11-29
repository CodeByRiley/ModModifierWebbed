param(
    [Parameter(Mandatory = $true)]
    [string]$GamePath
)

$ErrorActionPreference = "Stop"

$Managed = Join-Path $GamePath "SpiderHeckApp_Data\Managed"
$Silk = Join-Path $GamePath "Silk"
$Lib = Join-Path (Split-Path -Parent $PSScriptRoot) "lib"

if (!(Test-Path $Managed -PathType Container))
{
    throw "Invalid SpiderHeck installation: $GamePath"
}

if (!(Test-Path $Silk -PathType Container))
{
    throw "Silk is not installed."
}

New-Item -ItemType Directory -Force -Path $Lib | Out-Null

Write-Host "Copying game assemblies..."
Copy-Item "$Managed\*.dll" $Lib -Force

Write-Host "Copying Silk assemblies..."

foreach ($Name in @("Silk.dll", "0Harmony.dll"))
{
    $Assembly = Get-ChildItem $Silk -Filter $Name -Recurse -File |
            Select-Object -First 1

    if (!$Assembly)
    {
        throw "Could not locate $Name in $Silk"
    }

    Copy-Item $Assembly.FullName $Lib -Force
}

Write-Host "Game references copied successfully." -ForegroundColor Green
