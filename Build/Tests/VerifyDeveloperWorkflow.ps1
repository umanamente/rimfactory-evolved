param(
    [switch]$Art
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$target = Join-Path ([System.IO.Path]::GetTempPath()) ('rfe-workflow-' + [guid]::NewGuid().ToString('N'))

function Invoke-CheckedCommand {
    param([string]$Executable, [string[]]$Arguments)
    & $Executable @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Executable failed with exit code $LASTEXITCODE" }
}

# Include staged and unstaged source files, including a newly created module.
Invoke-CheckedCommand git @('clone', '--shared', '--no-checkout', $root, $target)
$paths = & git -C $root -c core.quotepath=false ls-files -co --exclude-standard
if ($LASTEXITCODE -ne 0) { throw 'Could not enumerate project files.' }
$checkedPaths = [System.Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
foreach ($path in ($paths | Sort-Object -Unique)) {
    $source = Join-Path $root $path
    if (-not (Test-Path -LiteralPath $source -PathType Leaf)) { continue }
    $source = [System.IO.Path]::GetFullPath($source)
    if (-not $source.StartsWith($root + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path escapes source checkout: $path"
    }
    for ($entry = $source; $checkedPaths.Add($entry); $entry = Split-Path $entry -Parent) {
        if ((Get-Item -LiteralPath $entry -Force).Attributes -band [IO.FileAttributes]::ReparsePoint) {
            throw "Linked source path: $entry"
        }
        if ($entry -eq $root) { break }
    }
    $destination = [System.IO.Path]::GetFullPath((Join-Path $target $path))
    if (-not $destination.StartsWith($target + [System.IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
        throw "Path escapes test checkout: $path"
    }
    New-Item -ItemType Directory -Force (Split-Path $destination -Parent) | Out-Null
    Copy-Item -LiteralPath $source -Destination $destination
}

Write-Output "Test checkout and logs: $target"
Push-Location $target
try {
    $project = 'Build/ProjectRimFactory.csproj'
    $package = 'artifacts/package/RimFactoryEvolved'
    $dll = 'artifacts/build/Main/ProjectRimFactory.dll'
    Invoke-CheckedCommand dotnet @('build', 'RimFactoryEvolved.sln', '-c', 'Release', '-m:4', '-bl:solution.binlog')
    Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release', '-t:Package')

    # An SDK artifacts build must leave the standard compilation outputs intact.
    $normalFiles = @($dll, 'artifacts/build/Conflict/RimFactoryEvolved.Conflict.dll')
    $normalState = @($normalFiles | ForEach-Object {
        "$( (Get-FileHash -LiteralPath $_).Hash )|$((Get-Item -LiteralPath $_).LastWriteTimeUtc.Ticks)"
    })
    $alternative = Join-Path $target 'artifacts/alternative'
    Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release', '--artifacts-path', $alternative)
    $afterAlternative = @($normalFiles | ForEach-Object {
        "$( (Get-FileHash -LiteralPath $_).Hash )|$((Get-Item -LiteralPath $_).LastWriteTimeUtc.Ticks)"
    })
    if (Compare-Object $normalState $afterAlternative) { throw 'Alternative build changed standard binaries.' }
    foreach ($projectName in @('ProjectRimFactory', 'RimFactoryEvolved.Conflict', 'Packager')) {
        $assembly = @(Get-ChildItem -LiteralPath "$alternative/bin/$projectName" -Filter "$projectName.dll" -File -Recurse)
        if ($assembly.Count -ne 1) { throw "Expected isolated assembly: $projectName" }
    }

    # Adding and renaming an embedded resource must invalidate ordinary Build.
    $probe = 'Modules/BuildWorkflowProbe'
    if (Test-Path -LiteralPath $probe) { throw "Probe path already exists: $probe" }
    $model = Get-ChildItem Modules -Recurse -File -Filter '*.mesh' | Select-Object -First 1
    New-Item -ItemType Directory "$probe/Graphics/Models" -Force | Out-Null
    Copy-Item -LiteralPath $model.FullName "$probe/Graphics/Models/Probe.mesh"
    $manifest = "$probe/Module.xml"
    $previous = (Get-FileHash $dll -Algorithm SHA256).Hash
    foreach ($name in @('A', 'B', 'A')) {
        "<Module Schema=`"1`" Id=`"BuildWorkflowProbe`"><Embed From=`"Graphics/Models/Probe.mesh`" LogicalName=`"RFE.Workflow$name.mesh`"/></Module>" |
            Set-Content -LiteralPath $manifest
        Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release')
        $actual = (Get-FileHash $dll -Algorithm SHA256).Hash
        if ($actual -eq $previous) { throw "Ordinary Build retained the previous resource set ($name)." }
        Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release', '-t:Package')
        if ((Get-FileHash $dll -Algorithm SHA256).Hash -ne $actual) {
            throw 'Package changed the assembly produced by ordinary Build.'
        }
        $previous = $actual
    }
    # Remove only the two files created by this probe.
    Remove-Item -LiteralPath $manifest
    Remove-Item -LiteralPath "$probe/Graphics/Models/Probe.mesh"
    Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release')
    $actual = (Get-FileHash $dll -Algorithm SHA256).Hash
    if ($actual -eq $previous) { throw 'Ordinary Build retained the removed resource.' }
    Invoke-CheckedCommand dotnet @('build', $project, '-c', 'Release', '-t:Package')
    if ((Get-FileHash $dll -Algorithm SHA256).Hash -ne $actual) { throw 'Package changed the assembly.' }

    function Get-CatalogReport {
        param([string[]]$Arguments)
        $lines = @(& dotnet @Arguments)
        if ($LASTEXITCODE -ne 0) { throw 'Catalog audit failed.' }
        $lines | ForEach-Object { Write-Host $_ }
        $runLine = @($lines | Where-Object { $_ -match '^Run: ' })
        if ($runLine.Count -ne 1) { throw 'Missing catalog run path.' }
        $report = Get-Content -LiteralPath (Join-Path $runLine[0].Substring(5) 'catalogs.json') -Raw | ConvertFrom-Json
        if ($report.SourceScan -ne 'CurrentCheckout' -or $report.SourceRoot -ne $target -or [IO.Path]::GetFullPath($report.PackageInput) -ne (Resolve-Path $package).Path -or
            $report.Errors.Count -ne 0 -or $report.Catalogs.Count -eq 0 -or @($report.References.PSObject.Properties).Count -eq 0 -or
            @($report.References.PSObject.Properties.Value | Where-Object { $_ -eq 'Direct' }).Count -eq 0) {
            throw 'Catalog audit returned incomplete source or package information.'
        }
        foreach ($field in @('PackageInput', 'SourceRoot', 'SourceScan')) { $report.PSObject.Properties.Remove($field) }
        return (ConvertTo-Json -InputObject $report -Depth 100 -Compress)
    }
    $catalogArgs = @('run', '--project', 'Tests/Runner', '-c', 'Release', '--', '--catalogs')
    $usual = Get-CatalogReport $catalogArgs
    $external = Get-CatalogReport ($catalogArgs + @('--package', $package))
    if ($usual -cne $external) { throw 'External catalog differs from the normal audit.' }
    if ($Art) {
        Invoke-CheckedCommand node @('--test', 'Build/Tests/ArtSnapshot.test.cjs', 'Build/Tests/ArtManifest.test.cjs')
        Invoke-CheckedCommand node @('Build/Tests/VerifyArtExports.cjs')
    }
    Write-Output 'Developer workflow PASS'
}
finally {
    Pop-Location
}
