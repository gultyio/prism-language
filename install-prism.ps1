param(
    [string]$InstallDirectory = (Join-Path $env:LOCALAPPDATA "Programs\Prism"),
    [switch]$SkipPathUpdate
)

$ErrorActionPreference = "Stop"
$InstallDirectory = [System.IO.Path]::GetFullPath($InstallDirectory)

$repository = "gultyio/prism-language"
$apiHeaders = @{
    Accept = "application/vnd.github+json"
    "User-Agent" = "Prism-GitHub-Installer"
}
$temporaryDirectory = Join-Path ([System.IO.Path]::GetTempPath()) (
    "PrismInstall-" + [guid]::NewGuid().ToString("N")
)
$stagingDirectory = Join-Path $temporaryDirectory "files"

try {
    New-Item -ItemType Directory -Path $stagingDirectory -Force | Out-Null

    $tree = Invoke-RestMethod `
        -Uri "https://api.github.com/repos/$repository/git/trees/main?recursive=1" `
        -Headers $apiHeaders `
        -TimeoutSec 60
    if ($tree.truncated) {
        throw "GitHub returned an incomplete repository file list."
    }

    $requiredPaths = @(
        "Prism/Prism.exe",
        "Prism/prism.bat",
        "Prism/pr-install.bat",
        "Prism/prism_ide.py",
        "Prism/README.md",
        "README.md",
        "LICENSE"
    )
    $files = @($tree.tree | Where-Object {
        $_.type -eq "blob" -and (
            $requiredPaths -contains $_.path -or
            $_.path -like "Prism/libraries/*.prism"
        )
    })
    foreach ($requiredPath in $requiredPaths) {
        if (-not ($files | Where-Object { $_.path -ceq $requiredPath })) {
            throw "Required file '$requiredPath' was not found in $repository."
        }
    }
    if (-not ($files | Where-Object { $_.path -like "Prism/libraries/*.prism" })) {
        throw "No Prism library packages were found in $repository."
    }

    Write-Output "Downloading Prism from $repository@$($tree.sha)..."
    foreach ($file in $files) {
        $relativePath = if ($file.path.StartsWith("Prism/")) {
            $file.path.Substring("Prism/".Length)
        } else {
            $file.path
        }
        $segments = $file.path -split "/" | ForEach-Object {
            [uri]::EscapeDataString($_)
        }
        $rawPath = [string]::Join("/", $segments)
        $downloadUri = "https://raw.githubusercontent.com/$repository/$($tree.sha)/$rawPath"
        $stagedPath = Join-Path $stagingDirectory ($relativePath -replace "/", "\")
        $stagedParent = Split-Path -Parent $stagedPath
        New-Item -ItemType Directory -Path $stagedParent -Force | Out-Null

        Invoke-WebRequest `
            -Uri $downloadUri `
            -OutFile $stagedPath `
            -Headers @{ "User-Agent" = "Prism-GitHub-Installer" } `
            -TimeoutSec 120 `
            -UseBasicParsing

        $contents = [System.IO.File]::ReadAllBytes($stagedPath)
        if ($contents.LongLength -ne $file.size) {
            throw "Downloaded file '$($file.path)' has an unexpected size."
        }
        $gitHeader = [System.Text.Encoding]::ASCII.GetBytes(
            "blob $($contents.LongLength)`0"
        )
        $gitContents = New-Object byte[] ($gitHeader.Length + $contents.Length)
        [System.Buffer]::BlockCopy($gitHeader, 0, $gitContents, 0, $gitHeader.Length)
        [System.Buffer]::BlockCopy(
            $contents, 0, $gitContents, $gitHeader.Length, $contents.Length
        )
        $sha1 = [System.Security.Cryptography.SHA1]::Create()
        try {
            $actualBlobSha = [System.BitConverter]::ToString(
                $sha1.ComputeHash($gitContents)
            ).Replace("-", "").ToLowerInvariant()
        } finally {
            $sha1.Dispose()
        }
        if ($actualBlobSha -cne $file.sha) {
            throw "GitHub content verification failed for '$($file.path)'."
        }
    }

    New-Item -ItemType Directory -Path $InstallDirectory -Force | Out-Null
    foreach ($stagedFile in Get-ChildItem -LiteralPath $stagingDirectory -File -Recurse) {
        $relativePath = $stagedFile.FullName.Substring(
            $stagingDirectory.Length + 1
        )
        $destinationPath = Join-Path $InstallDirectory $relativePath
        $destinationParent = Split-Path -Parent $destinationPath
        New-Item -ItemType Directory -Path $destinationParent -Force | Out-Null
        Copy-Item -LiteralPath $stagedFile.FullName -Destination $destinationPath -Force
    }

    $pathAlreadyPresent = $true
    if (-not $SkipPathUpdate) {
        $userPath = [Environment]::GetEnvironmentVariable("Path", "User")
        $pathEntries = @($userPath -split ";" | Where-Object { $_.Trim() })
        $pathAlreadyPresent = $false
        foreach ($entry in $pathEntries) {
            if ($entry.Trim().Trim('"').TrimEnd([char]'\') -ieq $InstallDirectory.TrimEnd([char]'\')) {
                $pathAlreadyPresent = $true
                break
            }
        }
        if (-not $pathAlreadyPresent) {
            $updatedPath = if ([string]::IsNullOrWhiteSpace($userPath)) {
                $InstallDirectory
            } else {
                "$($userPath.TrimEnd(';'));$InstallDirectory"
            }
            [Environment]::SetEnvironmentVariable("Path", $updatedPath, "User")
        }
    }

    Write-Output "Prism installed to: $InstallDirectory"
    if ($SkipPathUpdate) {
        Write-Output "User PATH was not changed."
    } elseif ($pathAlreadyPresent) {
        Write-Output "Prism is already on your user PATH."
    } else {
        Write-Output "Added Prism to your user PATH."
    }
    Write-Output "Open a new Command Prompt, then run: prism"
} catch {
    Write-Error "Prism installation failed: $($_.Exception.Message)"
    throw
} finally {
    if (Test-Path -LiteralPath $temporaryDirectory) {
        Remove-Item -LiteralPath $temporaryDirectory -Recurse -Force
    }
}
