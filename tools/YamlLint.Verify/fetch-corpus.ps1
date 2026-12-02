<#
.SYNOPSIS
    Fetches the curated verification corpus into .corpus/ for the YamlLint verifier.

.DESCRIPTION
    Reads corpus-sources.json (next to this script) and, for every source, makes a shallow, blob-less clone
    (--depth 1 --filter=blob:none) with a sparse checkout that downloads only the files that are used. The files
    that are used are chosen from the tree listing before any blob is downloaded: the per-source cap is applied
    deterministically (sorted, evenly spread), so a capped source costs only its cap in downloads.

    The result of a source is written to .corpus/<category>/<name>/ (and below a <owner>__<repo> folder for
    sources that have several members):

        files/      the selected files, below their repository-relative path (a file whose name does not end
                    in .yaml or .yml gets '.yaml' appended when the source says appendExtension)
        SOURCE.txt  the repository, branch, resolved commit SHA and the counts

    The clones themselves are kept in .corpus/.clones/ (a folder the verifier never searches) so that a source can
    be processed again, with other caps, without the network (-Reprocess).

    Files that are larger than 2 MB, that contain NUL characters or that are not valid UTF-8 are skipped (an empty
    file is kept: it is a valid, interesting document). Text is copied byte for byte, so line endings (CRLF
    included) and BOMs are preserved. A source that fails is reported and skipped; the others go on.

    The corpus is read-only test input and is never committed (.corpus/ is ignored by Git, LintMark, the spell
    checker and yamllint). The 'dema' source is not fetched: the verifier reads those repositories in place with
    its --dema option.

.PARAMETER Root
    The folder that receives the corpus. Default: .corpus in the root of this repository.

.PARAMETER Manifest
    The manifest. Default: corpus-sources.json next to this script.

.PARAMETER Only
    Names of the sources to process; default: all.

.PARAMETER Force
    Delete and fetch again the sources that are already there.

.PARAMETER Reprocess
    Rebuild the output of the sources from their existing clones (for example after a cap changed); sources
    without a clone are cloned.

.EXAMPLE
    pwsh tools/YamlLint.Verify/fetch-corpus.ps1

.EXAMPLE
    pwsh tools/YamlLint.Verify/fetch-corpus.ps1 -Only yaml-test-suite, kubernetes -Force

.EXAMPLE
    dotnet run --project tools/YamlLint.Verify -- lint-diff .corpus --dema
#>
[CmdletBinding()]
param(
    [string]$Root = (Join-Path $PSScriptRoot '..\..\.corpus'),
    [string]$Manifest = (Join-Path $PSScriptRoot 'corpus-sources.json'),
    [string[]]$Only,
    [switch]$Force,
    [switch]$Reprocess
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

# Git output and the file names it lists are UTF-8
[Console]::OutputEncoding = [System.Text.UTF8Encoding]::new($false)
$OutputEncoding = [System.Text.UTF8Encoding]::new($false)

$script:StrictUtf8 = [System.Text.UTF8Encoding]::new($false, $true)
$script:MaxFileBytes = 2MB

# --- Git ---------------------------------------------------------------------------------------------------------

function Invoke-Git {
    # Runs git (in a folder when given) and returns its standard output; throws when git fails.
    param([string]$Directory, [string[]]$Arguments, [string[]]$InputLines)
    $all = @('-c', 'core.autocrlf=false', '-c', 'core.longpaths=true', '-c', 'core.quotepath=false')
    if ($Directory) { $all += @('-C', $Directory) }
    $all += $Arguments
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        if ($InputLines) { $output = $InputLines | & git @all 2>&1 } else { $output = & git @all 2>&1 }
        $code = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $previous }
    if ($code -ne 0) {
        throw "git $($Arguments -join ' ') failed ($code): $(($output | Out-String).Trim())"
    }
    return @($output | Where-Object { $_ -isnot [System.Management.Automation.ErrorRecord] })
}

function Get-EscapedSparsePath {
    # Escapes a path for a gitignore-style sparse-checkout pattern and anchors it at the root.
    param([string]$Path)
    $escaped = $Path -replace '([\\*?\[\]!#])', '\$1'
    $escaped = $escaped -replace '^ ', '\ ' -replace ' $', '\ '
    return "/$escaped"
}

# --- Selection ---------------------------------------------------------------------------------------------------

function Test-PathPrefix {
    # True when the path is below one of the prefixes (a prefix ending in '/') or is one of the exact files.
    param([string]$Path, [string[]]$Prefixes)
    foreach ($prefix in $Prefixes) {
        if ($prefix -eq '' -or $Path -ceq $prefix -or ($prefix.EndsWith('/') -and $Path.StartsWith($prefix, [StringComparison]::Ordinal))) {
            return $true
        }
    }
    return $false
}

function Select-Evenly {
    # Picks at most $Cap items, evenly spread over the (already ordered) list; the same input gives the same pick.
    param([object[]]$Items, [int]$Cap)
    $list = @($Items)
    if ($Cap -le 0 -or $list.Count -le $Cap) { return $list }
    $picked = for ($i = 0; $i -lt $Cap; $i++) { $list[[int][Math]::Floor($i * $list.Count / $Cap)] }
    return @($picked)
}

function Get-Property {
    # Reads an optional property of a manifest object.
    param($Object, [string]$Name, $Default = $null)
    if ($Object.PSObject.Properties.Name -contains $Name) { return $Object.$Name }
    return $Default
}

function Test-Readable {
    # True when the file is small enough, has no NUL characters and is valid UTF-8 (an empty file is fine).
    param([string]$Path)
    $info = [System.IO.FileInfo]::new($Path)
    if (-not $info.Exists -or $info.Length -gt $script:MaxFileBytes) { return $false }
    $bytes = [System.IO.File]::ReadAllBytes($Path)
    if ([Array]::IndexOf($bytes, [byte]0) -ge 0) { return $false }
    try { [void]$script:StrictUtf8.GetString($bytes); return $true } catch { return $false }
}

# --- Sources -----------------------------------------------------------------------------------------------------

function Get-Members {
    # Expands a source into its members: one repository each, with the fields of the source as defaults.
    param($Source)
    $members = Get-Property $Source 'members'
    if (-not $members) {
        return @([pscustomobject]@{ Folder = ''; Settings = $Source })
    }

    foreach ($member in $members) {
        $merged = [ordered]@{}
        foreach ($property in $Source.PSObject.Properties) { if ($property.Name -ne 'members') { $merged[$property.Name] = $property.Value } }
        foreach ($property in $member.PSObject.Properties) { $merged[$property.Name] = $property.Value }
        [pscustomobject]@{ Folder = ($member.repo -replace '/', '__'); Settings = [pscustomobject]$merged }
    }
}

function Invoke-Member {
    # Fetches and processes one repository of a source; returns the count of files.
    param($Source, $Member, [string]$CorpusRoot)
    $settings = $Member.Settings
    $repo = $settings.repo
    $category = $Source.category
    $ref = Get-Property $settings 'ref'
    $paths = @(Get-Property $settings 'paths' @(''))
    $include = Get-Property $settings 'include' '\.ya?ml$'
    $exclude = @(Get-Property $settings 'exclude' @())
    $cap = [int](Get-Property $settings 'cap' 0)
    $appendExtension = [bool](Get-Property $settings 'appendExtension' $false)
    $suffix = if ($Member.Folder) { "/$($Member.Folder)" } else { '' }

    $output = Join-Path $CorpusRoot "$category/$($Source.name)$suffix"
    $clone = Join-Path $CorpusRoot ".clones/$($Source.name)$suffix"

    # Clone: shallow, without blobs, without a checkout
    if (-not (Test-Path (Join-Path $clone '.git'))) {
        if (Test-Path $clone) { Remove-Item $clone -Recurse -Force }
        [void][System.IO.Directory]::CreateDirectory((Split-Path $clone))
        $cloneArguments = @('clone', '--depth', '1', '--filter=blob:none', '--no-checkout', '--quiet')
        if ($ref) { $cloneArguments += @('--branch', $ref) }
        Invoke-Git -Arguments ($cloneArguments + @("https://github.com/$repo.git", $clone)) | Out-Null
        Invoke-Git -Directory $clone -Arguments @('config', 'core.autocrlf', 'false') | Out-Null
        Invoke-Git -Directory $clone -Arguments @('config', 'core.longpaths', 'true') | Out-Null
    }

    $sha = (Invoke-Git -Directory $clone -Arguments @('rev-parse', 'HEAD') | Select-Object -First 1).Trim()
    $branch = (Invoke-Git -Directory $clone -Arguments @('rev-parse', '--abbrev-ref', 'HEAD') | Select-Object -First 1).Trim()

    # List the tree (no blobs needed) and choose the files before anything is downloaded
    $listing = (Invoke-Git -Directory $clone -Arguments @('ls-tree', '-r', '-z', '--name-only', 'HEAD')) -join ''
    $names = [string[]]@($listing -split "`0" | Where-Object { $_ -and $_ -notmatch '[<>:"|?*\x00-\x1f]|[. ]$|[. ]/' })
    [Array]::Sort($names, [StringComparer]::Ordinal)
    $candidates = @($names | Where-Object { Test-PathPrefix $_ $paths })
    foreach ($pattern in $exclude) { $candidates = @($candidates | Where-Object { $_ -notmatch $pattern }) }
    $whole = @(Select-Evenly @($candidates | Where-Object { $_ -match $include }) $cap)

    # Download exactly those files
    if ($whole.Count -eq 0) { throw "no files of $repo match the manifest (paths: $($paths -join ', '))" }
    $patterns = @($whole | ForEach-Object { Get-EscapedSparsePath $_ })
    Invoke-Git -Directory $clone -Arguments @('sparse-checkout', 'set', '--no-cone', '--stdin') -InputLines $patterns | Out-Null
    Invoke-Git -Directory $clone -Arguments @('checkout', '--quiet', $branch) | Out-Null

    # Build the output from scratch
    if (Test-Path $output) { Remove-Item $output -Recurse -Force }
    [void][System.IO.Directory]::CreateDirectory($output)

    $files = 0
    $skipped = 0
    foreach ($relative in $whole) {
        $sourceFile = Join-Path $clone $relative
        if (-not (Test-Readable $sourceFile)) { $skipped++; continue }
        $target = if ($appendExtension -and $relative -notmatch '\.ya?ml$') { "$relative.yaml" } else { $relative }

        # The bytes are copied unchanged: no re-encoding, no line ending conversion
        $destination = Join-Path $output "files/$target"
        [void][System.IO.Directory]::CreateDirectory([System.IO.Path]::GetDirectoryName($destination))
        [System.IO.File]::WriteAllBytes($destination, [System.IO.File]::ReadAllBytes($sourceFile))
        $files++
    }

    @(
        "source:     $($Source.name)"
        "category:   $category"
        "repository: https://github.com/$repo"
        "branch:     $branch"
        "commit:     $sha"
        "fetched:    $([DateTime]::UtcNow.ToString('yyyy-MM-ddTHH:mm:ssZ'))"
        "license:    $(Get-Property $settings 'license' 'unknown')"
        "files:      $files (skipped unreadable: $skipped)"
    ) | Set-Content -Path (Join-Path $output 'SOURCE.txt') -Encoding utf8NoBOM

    return $files
}

# --- Main --------------------------------------------------------------------------------------------------------

if (-not (Get-Command git -ErrorAction SilentlyContinue)) { throw 'git is required.' }
$corpusRoot = [System.IO.Path]::GetFullPath($Root)
$manifestData = Get-Content -Raw -Path $Manifest -Encoding utf8 | ConvertFrom-Json
$sources = @($manifestData.sources)
[void][System.IO.Directory]::CreateDirectory($corpusRoot)

$report = [System.Collections.Generic.List[object]]::new()
foreach ($source in $sources) {
    if ($Only -and $source.name -notin $Only) { continue }
    if ($source.category -eq 'dema') {
        Write-Host ('{0,-10} {1,-24} verified in place with --dema; not fetched' -f $source.category, $source.name)
        continue
    }

    $category = $source.category
    $existing = Join-Path $corpusRoot "$category/$($source.name)"
    $isDone = (Test-Path $existing) -and @(Get-ChildItem -Path $existing -Recurse -Filter SOURCE.txt -File).Count -gt 0
    if ($isDone -and -not $Force -and -not $Reprocess) {
        $count = @(Get-ChildItem -Path $existing -Recurse -File | Where-Object Name -ne 'SOURCE.txt').Count
        Write-Host ('{0,-10} {1,-24} {2,6} files (exists; -Force fetches again)' -f $category, $source.name, $count)
        $report.Add([pscustomobject]@{ Category = $category; Name = $source.name; Files = $count; Failed = $false })
        continue
    }

    try {
        if ($Force) {
            foreach ($path in @($existing, (Join-Path $corpusRoot ".clones/$($source.name)"))) {
                if (Test-Path $path) { Remove-Item $path -Recurse -Force }
            }
        }

        $total = 0
        $failedMembers = 0
        foreach ($member in @(Get-Members $source)) {
            try {
                $total += Invoke-Member $source $member $corpusRoot
            }
            catch {
                # A failing member does not stop the others
                Write-Warning "$($source.name): $($member.Settings.repo): $($_.Exception.Message)"
                $failedMembers++
            }
        }

        $note = if ($failedMembers -gt 0) { " ($failedMembers member(s) FAILED)" } else { '' }
        Write-Host ('{0,-10} {1,-24} {2,6} files{3}' -f $category, $source.name, $total, $note)
        $report.Add([pscustomobject]@{ Category = $category; Name = $source.name; Files = $total; Failed = ($total -eq 0 -or $failedMembers -gt 0) })
    }
    catch {
        Write-Warning "$($source.name): $($_.Exception.Message)"
        $report.Add([pscustomobject]@{ Category = $category; Name = $source.name; Files = 0; Failed = $true })
    }
}

# Totals
Write-Host ''
foreach ($group in ($report | Group-Object Category)) {
    Write-Host ('{0,-10} {1,6} files' -f $group.Name, ($group.Group | Measure-Object Files -Sum).Sum)
}

Write-Host ('{0,-10} {1,6} files in {2} sources' -f 'TOTAL', ($report | Measure-Object Files -Sum).Sum, $report.Count)
$failures = @($report | Where-Object Failed)
if ($failures.Count -gt 0) {
    Write-Warning "Sources with failures: $(($failures | ForEach-Object Name) -join ', ')"
}
