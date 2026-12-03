param(
    [Parameter(Mandatory)][string]$Illustration,
    [Parameter(Mandatory)][string]$Output,
    [string]$Browser = "$env:ProgramFiles\Google\Chrome\Application\chrome.exe",
    [ValidateRange(0, 1)][double]$FocusX = 0.5,
    [ValidateRange(0, 1)][double]$FocusY = 0.4,
    [ValidateRange(1, 4)][double]$Zoom = 1
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $Illustration).Path
$destination = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Output)
if (Test-Path -LiteralPath $destination) {
    throw "Output already exists: $destination"
}
if (!(Test-Path -LiteralPath $Browser -PathType Leaf)) {
    throw 'Set -Browser to the path of a Chromium browser executable.'
}

$mime = switch ([IO.Path]::GetExtension($source).ToLowerInvariant()) {
    '.png'  { 'image/png' }
    '.webp' { 'image/webp' }
    '.jpg'  { 'image/jpeg' }
    '.jpeg' { 'image/jpeg' }
    default { throw 'Choose a PNG, WebP or JPEG illustration.' }
}

$renderer = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'portrait-renderer.js'))
$frame = [Convert]::ToBase64String([IO.File]::ReadAllBytes((Join-Path $PSScriptRoot 'portrait-rim.png')))
$art = [Convert]::ToBase64String([IO.File]::ReadAllBytes($source))
$crop = @{ x = $FocusX; y = $FocusY; zoom = $Zoom } | ConvertTo-Json -Compress
$temp = Join-Path ([IO.Path]::GetTempPath()) ('mw-portrait-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $temp | Out-Null

$page = @"
<!doctype html>
<pre id="result"></pre>
<img id="frame" src="data:image/png;base64,$frame">
<img id="art" src="data:${mime};base64,$art">
<script>
$renderer
window.addEventListener('load', () => {
    const art = document.querySelector('#art');
    const frame = document.querySelector('#frame');
    if (!art.naturalWidth || !frame.naturalWidth)
        return;
    const canvas = MW14_BOARD_PORTRAIT.render(document, art, $crop, frame);
    document.querySelector('#result').textContent = canvas.toDataURL();
    art.remove();
    frame.remove();
});
</script>
"@
$inputFile = Join-Path $temp 'portrait.html'
$stdout = Join-Path $temp 'output.txt'
$stderr = Join-Path $temp 'errors.txt'
[IO.File]::WriteAllText($inputFile, $page)
$url = ([uri]::new($inputFile)).AbsoluteUri
$profile = Join-Path $temp 'profile'
$process = Start-Process -FilePath $Browser -WindowStyle Hidden -ArgumentList @(
    '--headless', '--disable-gpu', '--disable-background-networking', '--no-first-run',
    "--user-data-dir=`"$profile`"", '--dump-dom', $url
) -RedirectStandardOutput $stdout -RedirectStandardError $stderr -Wait -PassThru

if ($process.ExitCode -ne 0) { throw "Portrait renderer failed. See $stderr" }
$result = [regex]::Match([IO.File]::ReadAllText($stdout), '<pre id="result">data:image/png;base64,([A-Za-z0-9+/=]+)</pre>')
if (!$result.Success) { throw "Portrait renderer did not produce a PNG. See $stderr" }
$bytes = [Convert]::FromBase64String($result.Groups[1].Value)
[IO.File]::WriteAllBytes($destination, $bytes)
Write-Output $destination
