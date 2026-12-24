# Without a public client ID the output is always the practice installer.
param([string]$PublicClientId = '', [switch]$EmbedId)
$ErrorActionPreference='Stop'
$nsis=(Get-Command makensis.exe -ErrorAction SilentlyContinue).Source
if (!$nsis) { $nsis=Join-Path ${env:ProgramFiles(x86)} 'NSIS\makensis.exe' }
if (!(Test-Path $nsis)) { throw 'Install NSIS 3 before packaging.' }
foreach ($name in 'PredictShift.dll','PredictShift.Runtime.dll') {
    if (!(Test-Path "$PSScriptRoot\out\$name")) { throw "Build $name first." }
}
$options=@('/V3')
if ($PublicClientId) {
    $id=$PublicClientId.Trim()
    if ($id -notmatch '^[a-zA-Z0-9]{10,64}$') { throw 'Expected a public Twitch app Client ID.' }
    [IO.File]::WriteAllText("$PSScriptRoot\out\publisher.id",$id,[Text.Encoding]::ASCII)
    $options+='/DPUBLISH'
}
try {
    if ($EmbedId) {
        if (!$PublicClientId) { throw 'A public Client ID is required for embedding.' }
        & "$PSScriptRoot\build.ps1" -Publisher
        $options+='/DEMBED_ID'
    }
    & $nsis @options "$PSScriptRoot\installer\PredictShift.nsi"
    if ($LASTEXITCODE) { throw 'Setup packaging failed.' }
} finally {
    if ($PublicClientId) { Remove-Item -LiteralPath "$PSScriptRoot\out\publisher.id" -ErrorAction SilentlyContinue }
}
