# Compiles the Unity project's own C# without Unity: every assembly under Assets, or -Project with the assemblies it references.
# Assemblies are built in reference order against each other. Exit codes: 0 - OK, 1 - red, 2 - could not be checked.
param(
    [string]$Project = "",
    [switch]$Warnings,
    [string]$Only = "",
    [string]$Tag = "",
    [switch]$Quiet,
    [string]$UnityRoot = ""
)

$ErrorActionPreference = "Stop"
trap {
    Write-Output "compile-check could not run: $_"
    exit 2
}

$repo = [string](Resolve-Path (Join-Path (Join-Path $PSScriptRoot "..") ".."))
if (-not $UnityRoot) { $UnityRoot = $env:MW_UNITY_ROOT }
if ($UnityRoot) {
    $root = if ([IO.Path]::IsPathRooted($UnityRoot)) { $UnityRoot } else { Join-Path $repo $UnityRoot }
    if (-not (Test-Path (Join-Path $root "ProjectSettings/ProjectVersion.txt"))) {
        Write-Output "No Unity project at $root (-UnityRoot or MW_UNITY_ROOT)"
        exit 2
    }
    $root = Resolve-Path $root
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
$sep = [string][IO.Path]::DirectorySeparatorChar
$root = ([string]$root).TrimEnd('\', '/')
Set-Location $root
$onWindows = [Environment]::OSVersion.Platform -eq [PlatformID]::Win32NT

$csc = ""
if ($onWindows) {
    $sdk = Get-ChildItem "C:\Program Files\dotnet\sdk" -Directory -ErrorAction SilentlyContinue | Sort-Object { [version]($_.Name -replace '-.*$', '') } -Descending | Select-Object -First 1
    if ($sdk) { $csc = Join-Path $sdk.FullName "Roslyn\bincore\csc.dll" }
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
if (-not $csc -or -not (Test-Path $csc)) {
    Write-Output "csc.dll not found in dotnet SDK"
    exit 2
}

$projects = @{}
$known = New-Object 'System.Collections.Generic.HashSet[string]' ([StringComparer]::OrdinalIgnoreCase)
foreach ($p in Get-ChildItem $root -Filter *.csproj) {
    $xml = [xml](Get-Content $p.FullName -Raw -Encoding UTF8)
    $items = $xml.Project.ItemGroup
    $sources = @($items | ForEach-Object { $_.Compile } | Where-Object { $_ } | ForEach-Object { $_.Include -replace '[\\/]', $sep })
    foreach ($s in $sources) { [void]$known.Add($s) }
    $projects[$p.BaseName] = [pscustomobject]@{
        Props = $xml.Project.PropertyGroup
        Sources = $sources
        Binaries = @($items | ForEach-Object { $_.Reference } | Where-Object { $_ -and $_.HintPath } | ForEach-Object { $_.HintPath })
        Uses = @($items | ForEach-Object { $_.ProjectReference } | Where-Object { $_ } | ForEach-Object { [IO.Path]::GetFileNameWithoutExtension($_.Include) })
    }
}

$asmdefs = @(Get-ChildItem Assets -Recurse -Filter *.asmdef | ForEach-Object {
    [pscustomobject]@{ Dir = $_.DirectoryName + $sep; Name = (Get-Content $_.FullName -Raw -Encoding UTF8 | ConvertFrom-Json).name }
} | Sort-Object { $_.Dir.Length } -Descending)
$owned = @{}
foreach ($f in Get-ChildItem Assets -Recurse -Filter *.cs) {
    $rel = $f.FullName.Substring($root.Length + 1)
    $owner = ($asmdefs | Where-Object { $f.FullName.StartsWith($_.Dir, [StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1).Name
    if (-not $owner) { $owner = if ($rel -match '[\\/]Editor[\\/]') { "Assembly-CSharp-Editor" } else { "Assembly-CSharp" } }
    if (-not $owned.ContainsKey($owner)) { $owned[$owner] = New-Object System.Collections.Generic.List[string] }
    $owned[$owner].Add($rel)
}

$order = New-Object System.Collections.Generic.List[string]
function Add-WithReferences([string]$name) {
    if ($order.Contains($name)) { return }
    if ($projects.ContainsKey($name)) {
        foreach ($used in $projects[$name].Uses) {
            if ($owned.ContainsKey($used)) { Add-WithReferences $used }
        }
    }
    $order.Add($name)
}
$wanted = if ($Project) { @($Project) } else { @($owned.Keys | Sort-Object) }
foreach ($name in $wanted) { Add-WithReferences $name }

$onlyParts = @($Only.Split(',') | ForEach-Object { $_.Trim() -replace '[\\/]', $sep } | Where-Object { $_ })
$outDir = Join-Path (Join-Path $root "obj") ("claude-compile-check" + $(if ($Tag) { "-" + $Tag } else { "" }))
New-Item -ItemType Directory -Force $outDir | Out-Null

$red = $false
$skipped = $false
$notBuilt = @{}
foreach ($name in $order) {
    if (-not $projects.ContainsKey($name)) {
        Write-Output "No $name.csproj: open the project in Unity once to generate it"
        $skipped = $true
        continue
    }
    $p = $projects[$name]
    $blocker = $p.Uses | Where-Object { $notBuilt.ContainsKey($_) } | Select-Object -First 1
    if ($blocker) {
        Write-Output "SKIP: $name, $blocker does not compile"
        $notBuilt[$name] = $true
        $skipped = $true
        continue
    }

    $files = New-Object System.Collections.Generic.List[string]
    foreach ($s in $p.Sources) { if (Test-Path $s) { $files.Add($s) } }
    foreach ($rel in @($owned[$name] | Where-Object { $_ -and -not $known.Contains($_) })) {
        $files.Add($rel)
        if (-not $Quiet) { Write-Output "+ not in csproj yet: $rel" }
    }

    $refs = New-Object System.Collections.Generic.List[string]
    foreach ($b in $p.Binaries) { $refs.Add($b) }
    foreach ($used in $p.Uses) {
        $fresh = Join-Path $outDir "$used.dll"
        $built = Join-Path (Join-Path (Join-Path $root "Library") "ScriptAssemblies") "$used.dll"
        if ($order.Contains($used) -and (Test-Path $fresh)) { $refs.Add($fresh) } elseif (Test-Path $built) { $refs.Add($built) }
    }

    $langVersion = ($p.Props | ForEach-Object { $_.LangVersion } | Where-Object { $_ } | Select-Object -First 1)
    $defines = ($p.Props | ForEach-Object { $_.DefineConstants } | Where-Object { $_ } | Select-Object -First 1)
    $unsafe = ($p.Props | ForEach-Object { $_.AllowUnsafeBlocks } | Where-Object { $_ } | Select-Object -First 1)
    $dll = Join-Path $outDir "$name.dll"
    if (Test-Path $dll) { Remove-Item $dll }

    $lines = New-Object System.Collections.Generic.List[string]
    $lines.Add("-target:library")
    $lines.Add("-nostdlib+")
    $lines.Add("-nologo")
    $lines.Add("-preferreduilang:en-US")
    $lines.Add("-nowarn:0649,0169")
    $lines.Add("-langversion:$langVersion")
    $lines.Add("-out:`"$dll`"")
    if ($unsafe -eq "True") { $lines.Add("-unsafe") }
    if ($defines) { $lines.Add("-define:$defines") }
    foreach ($r in $refs) { $lines.Add("-reference:`"$r`"") }
    foreach ($f in $files) { $lines.Add("`"$f`"") }
    $rsp = Join-Path $outDir "$name.rsp"
    [IO.File]::WriteAllLines($rsp, $lines)

    $sw = [Diagnostics.Stopwatch]::StartNew()
    $ErrorActionPreference = "Continue"
    $output = @(& $dotnet $csc -noconfig "@$rsp" 2>&1 | ForEach-Object { "$_" })
    $code = $LASTEXITCODE
    $ErrorActionPreference = "Stop"
    $sw.Stop()
    if (-not (Test-Path $dll)) { $notBuilt[$name] = $true }

    $errors = @($output | Where-Object { $_ -match 'error CS\d+' })
    $warns = @($output | Where-Object { $_ -match 'warning CS\d+' })
    $hidden = 0
    if ($Only) {
        $match = { param($line) foreach ($n in $onlyParts) { if ($line.Contains($n)) { return $true } }; return $false }
        $shown = @($errors | Where-Object { $_ -match '^error CS' -or (& $match $_) })
        $hidden = $errors.Count - $shown.Count
        $errors = $shown
        $warns = @($warns | Where-Object { & $match $_ })
        if ($hidden -gt 0 -and $errors.Count -eq 0) { $code = 0 }
    }
    $errors | Select-Object -Unique | ForEach-Object { Write-Output $_ }
    if ($Warnings) { $warns | Select-Object -Unique | ForEach-Object { Write-Output $_ } }

    if ($code -ne 0) {
        if ($errors.Count -eq 0) { $output | Select-Object -Last 20 | ForEach-Object { Write-Output $_ } }
        Write-Output "FAIL: $name, errors $($errors.Count)"
        $red = $true
    } elseif ($hidden -gt 0) {
        Write-Output "PARTIAL: $name, no errors in '$Only', $hidden errors elsewhere are hidden"
    } else {
        Write-Output "OK: $name, files $($files.Count), warnings $($warns.Count), $([int]$sw.Elapsed.TotalSeconds)s"
    }
}

if ($red) { exit 1 }
if ($skipped) { exit 2 }
exit 0
