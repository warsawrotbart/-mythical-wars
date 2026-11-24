param(
    [string]$Project = "Assembly-CSharp",
    [switch]$Warnings,
    [string]$Only = "",
    [string]$Tag = "",
    [switch]$Quiet,
    [string]$UnityRoot = ""
)

$ErrorActionPreference = "Stop"
$repo = Resolve-Path (Join-Path (Join-Path $PSScriptRoot "..") "..")
if (-not $UnityRoot) { $UnityRoot = $env:MW_UNITY_ROOT }
if ($UnityRoot) {
    $root = Resolve-Path (Join-Path $repo $UnityRoot)
} elseif (Test-Path (Join-Path $repo "ProjectSettings/ProjectVersion.txt")) {
    $root = $repo
} else {
    $found = @(Get-ChildItem $repo -Directory | Where-Object { Test-Path (Join-Path $_.FullName "ProjectSettings/ProjectVersion.txt") })
    if ($found.Count -eq 0) {
        Write-Output "No Unity project yet: no ProjectSettings/ProjectVersion.txt in the repository root or its first-level folders (use -UnityRoot or MW_UNITY_ROOT)"
        exit 2
    }
    if ($found.Count -gt 1) {
        Write-Output "Several Unity projects found: $($found.Name -join ', ') - pass -UnityRoot"
        exit 2
    }
    $root = $found[0].FullName
}
$root = [string]$root
Set-Location $root
$sep = [string][IO.Path]::DirectorySeparatorChar
$onWindows = [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT

$csprojPath = Join-Path $root "$Project.csproj"
if (-not (Test-Path $csprojPath)) {
    Write-Output "No $Project.csproj: open the project in Unity once to generate it"
    exit 2
}

if ($onWindows) {
    $sdk = Get-ChildItem "C:\Program Files\dotnet\sdk" -Directory | Sort-Object { [version]($_.Name -replace '-.*$', '') } -Descending | Select-Object -First 1
    $csc = Join-Path $sdk.FullName "Roslyn\bincore\csc.dll"
    $dotnet = "dotnet"
} else {
    $editorVersion = ((Get-Content (Join-Path $root "ProjectSettings/ProjectVersion.txt") | Where-Object { $_ -match '^m_EditorVersion:' }) -replace '^m_EditorVersion:\s*', '').Trim()
    $editorApp = if ($env:UNITY_EDITOR_APP) { $env:UNITY_EDITOR_APP } else { "/Applications/Unity/Hub/Editor/$editorVersion/Unity.app" }
    $scripting = Join-Path $editorApp "Contents/Resources/Scripting"
    if (-not (Test-Path $scripting)) {
        Write-Output "Unity $editorVersion not found at $editorApp (set UNITY_EDITOR_APP to override)"
        exit 2
    }
    $csc = Join-Path $scripting "DotNetSdkRoslyn/csc.dll"
    $dotnet = Join-Path $scripting "NetCoreRuntime/dotnet"
    if (-not (Test-Path $csc)) {
        $sdk = Get-ChildItem (Join-Path $scripting "DotNetSdk/sdk") -Directory -ErrorAction SilentlyContinue | Sort-Object { [version]($_.Name -replace '-.*$', '') } -Descending | Select-Object -First 1
        if ($sdk) { $csc = Join-Path $sdk.FullName "Roslyn/bincore/csc.dll" }
        $dotnet = Join-Path $scripting "DotNetSdk/dotnet"
    }
}
if (-not (Test-Path $csc)) {
    Write-Output "csc.dll not found in dotnet SDK"
    exit 2
}

$xml = [xml](Get-Content $csprojPath -Raw -Encoding UTF8)
$props = $xml.Project.PropertyGroup
$defines = ($props | ForEach-Object { $_.DefineConstants } | Where-Object { $_ } | Select-Object -First 1)
$langVersion = ($props | ForEach-Object { $_.LangVersion } | Where-Object { $_ } | Select-Object -First 1)
$unsafe = ($props | ForEach-Object { $_.AllowUnsafeBlocks } | Where-Object { $_ } | Select-Object -First 1)

$items = $xml.Project.ItemGroup
$files = New-Object System.Collections.Generic.List[string]
foreach ($c in ($items | ForEach-Object { $_.Compile } | Where-Object { $_ })) {
    $inc = $c.Include -replace '[\\/]', $sep
    if (Test-Path $inc) { $files.Add($inc) }
}

$known = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($p in Get-ChildItem $root -Filter *.csproj) {
    $px = [xml](Get-Content $p.FullName -Raw -Encoding UTF8)
    foreach ($c in ($px.Project.ItemGroup | ForEach-Object { $_.Compile } | Where-Object { $_ })) {
        [void]$known.Add(($c.Include -replace '[\\/]', $sep))
    }
}

$asmdefDirs = Get-ChildItem Assets -Recurse -Filter *.asmdef | ForEach-Object { $_.DirectoryName + $sep }
$wantEditor = $Project -like "*-Editor"
$rootPrefix = "$root$sep"
foreach ($f in Get-ChildItem Assets -Recurse -Filter *.cs) {
    $rel = $f.FullName.Substring($rootPrefix.Length)
    if ($known.Contains($rel)) { continue }
    if ($asmdefDirs | Where-Object { $f.FullName.StartsWith($_, [StringComparison]::OrdinalIgnoreCase) }) { continue }
    $isEditor = $rel -match '[\\/]Editor[\\/]'
    if ($isEditor -ne $wantEditor) { continue }
    $files.Add($rel)
    if (-not $Quiet) { Write-Output "+ not in csproj yet: $rel" }
}

$onlyParts = @($Only.Split(',') | ForEach-Object { $_.Trim() -replace '[\\/]', $sep } | Where-Object { $_ })
$refs = New-Object System.Collections.Generic.List[string]
foreach ($r in ($items | ForEach-Object { $_.Reference } | Where-Object { $_ })) {
    if ($r.HintPath) { $refs.Add($r.HintPath) }
}
foreach ($pr in ($items | ForEach-Object { $_.ProjectReference } | Where-Object { $_ })) {
    $name = [IO.Path]::GetFileNameWithoutExtension($pr.Include)
    $dll = Join-Path (Join-Path (Join-Path $root "Library") "ScriptAssemblies") "$name.dll"
    if (Test-Path $dll) { $refs.Add($dll) }
}

$outDir = Join-Path (Join-Path $root "obj") ("claude-compile-check" + $(if ($Tag) { "-" + $Tag } else { "" }))
New-Item -ItemType Directory -Force $outDir | Out-Null
$rsp = Join-Path $outDir "$Project.rsp"

$lines = New-Object System.Collections.Generic.List[string]
$lines.Add("-target:library")
$lines.Add("-nostdlib+")
$lines.Add("-noconfig")
$lines.Add("-nologo")
$lines.Add("-preferreduilang:en-US")
$lines.Add("-nowarn:0649,0169")
$lines.Add("-langversion:$langVersion")
$lines.Add("-out:`"$(Join-Path $outDir "$Project.dll")`"")
if ($unsafe -eq "True") { $lines.Add("-unsafe") }
if ($defines) { $lines.Add("-define:$defines") }
foreach ($r in $refs) { $lines.Add("-reference:`"$r`"") }
foreach ($f in $files) { $lines.Add("`"$f`"") }
[IO.File]::WriteAllLines($rsp, $lines)

$sw = [Diagnostics.Stopwatch]::StartNew()
$output = & $dotnet $csc "@$rsp" 2>&1 | ForEach-Object { "$_" }
$code = $LASTEXITCODE
$sw.Stop()

$errors = @($output | Where-Object { $_ -match 'error CS\d+' })
$warns = @($output | Where-Object { $_ -match 'warning CS\d+' })
if ($Only) {
    $match = { param($line) foreach ($n in $onlyParts) { if ($line.Contains($n)) { return $true } }; return $false }
    $other = @($errors | Where-Object { -not (& $match $_) })
    $errors = @($errors | Where-Object { & $match $_ })
    $warns = @($warns | Where-Object { & $match $_ })
    if ($other.Count -gt 0) { Write-Output "note: $($other.Count) errors outside '$Only' are hidden" }
    $code = if ($errors.Count -gt 0) { 1 } else { 0 }
}
$errors | Select-Object -Unique | ForEach-Object { Write-Output $_ }
if ($Warnings) { $warns | Select-Object -Unique | ForEach-Object { Write-Output $_ } }

if ($code -eq 0) {
    Write-Output "OK: $Project, files $($files.Count), warnings $($warns.Count), $([int]$sw.Elapsed.TotalSeconds)s"
    exit 0
}
if ($errors.Count -eq 0) { $output | Select-Object -Last 20 | ForEach-Object { Write-Output $_ } }
Write-Output "FAIL: $Project, errors $($errors.Count)"
exit 1
