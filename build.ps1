param(
    [Parameter(Mandatory = $true)]
    [string]$BeatSaberDir,

    [string]$DotNet = "dotnet",

    [switch]$Install
)

$project = Join-Path $PSScriptRoot "RestartSquatPenalty.csproj"
if (-not (Test-Path -LiteralPath $project)) {
    throw "Project file not found: $project"
}
if (-not (Test-Path -LiteralPath (Join-Path $BeatSaberDir "Beat Saber_Data\Managed\Main.dll"))) {
    throw "Beat Saber managed assemblies were not found in: $BeatSaberDir"
}
if ($Install -and (Get-Process -Name "Beat Saber" -ErrorAction SilentlyContinue)) {
    throw "Close Beat Saber before installing the plugin."
}

$copyToGame = $Install.IsPresent.ToString().ToLowerInvariant()
& $DotNet build $project -c Release "-p:BeatSaberDir=$BeatSaberDir" "-p:CopyToGame=$copyToGame"
exit $LASTEXITCODE
