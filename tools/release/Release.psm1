# Release helpers shared by ci.yml, release-candidate.yml and release.yml.
# - runs under Windows PowerShell 5.1 and PowerShell 7

Set-StrictMode -Version 3.0
$ErrorActionPreference = 'Stop'

$script:RepoRoot = Split-Path (Split-Path $PSScriptRoot)
$script:SemVer = '^(\d+)\.(\d+)\.(\d+)$'

# The one place that decides whether a PR is a release: '' means it is none.
function Get-ReleaseBump {
	param([Parameter(Mandatory)][AllowEmptyString()][string] $Labels)
	$names = $Labels -split ','
	# - a misspelt release label must fail, not silently skip the release
	$unknown = @($names | Where-Object { $_ -like 'release:*' -and
		$_ -notin 'release:major', 'release:minor', 'release:patch' })
	if ($unknown.Count -gt 0) { throw "Unknown release label: $($unknown -join ', ')" }
	foreach ($bump in 'major', 'minor', 'patch') {
		if ($names -contains "release:$bump") { return $bump }
	}
	return ''
}

function Get-LatestReleaseVersion {
	$versions = @(git -C $script:RepoRoot tag --list 'v*' |
		ForEach-Object { $_.Substring(1) } |
		Where-Object { $_ -match $script:SemVer } |
		ForEach-Object { [version]$_ } |
		Sort-Object -Descending)
	if ($versions.Count -eq 0) { return $null }
	return $versions[0].ToString()
}

function Get-NextReleaseVersion {
	param([Parameter(Mandatory)][ValidateSet('major', 'minor', 'patch')][string] $Bump)
	$latest = Get-LatestReleaseVersion
	if ($null -eq $latest) { $latest = '0.0.0' }
	$v = [version]$latest
	switch ($Bump) {
		'major' { return "$($v.Major + 1).0.0" }
		'minor' { return "$($v.Major).$($v.Minor + 1).0" }
		'patch' { return "$($v.Major).$($v.Minor).$($v.Build + 1)" }
	}
}

# The next version, provided changelog.txt has its section.
function Resolve-ReleaseVersion {
	param([Parameter(Mandatory)][ValidateSet('major', 'minor', 'patch')][string] $Bump)
	$version = Get-NextReleaseVersion $Bump
	Get-ReleaseNotes $version | Out-Null
	return $version
}

function Get-ReleaseNotes {
	param([Parameter(Mandatory)][string] $Version)
	$path = Join-Path $script:RepoRoot 'Chummer/changelog.txt'
	$lines = [IO.File]::ReadAllLines($path)
	if ($lines.Count -eq 0 -or $lines[0] -ne "Version $Version") {
		throw "Chummer/changelog.txt must start with a 'Version $Version' section."
	}
	# - a section ends where the next one starts, old ones are headed "Build 490"
	$end = 1
	while ($end -lt $lines.Count -and $lines[$end] -notmatch '^(Version|Build) \d') { $end++ }
	$notes = ''
	if ($end -gt 1) { $notes = ($lines[1..($end - 1)] -join "`n").Trim() }
	if ($notes -eq '') { throw "The 'Version $Version' section in Chummer/changelog.txt is empty." }
	return $notes
}

function Set-AssemblyVersion {
	param([Parameter(Mandatory)][string] $Version)
	if ($Version -notmatch $script:SemVer) { throw "'$Version' is not MAJOR.MINOR.PATCH." }
	$path = Join-Path $script:RepoRoot 'Chummer/Properties/AssemblyInfo.cs'
	$text = [IO.File]::ReadAllText($path)
	# - anchored: the template comment above the attributes holds a third AssemblyVersion
	$pattern = '(?m)^(\[assembly: Assembly(File)?Version)\("[^"]*"\)'
	if ([regex]::Matches($text, $pattern).Count -ne 2) {
		throw "Expected two version attributes in $path."
	}
	$text = [regex]::Replace($text, $pattern, "`$1(""$Version.0"")")
	[IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding $true))
}

function New-ReleasePackage {
	param(
		[Parameter(Mandatory)][string] $Name,
		[Parameter(Mandatory)][string] $Destination,
		[string] $Configuration = 'Release'
	)
	Add-Type -AssemblyName System.IO.Compression, System.IO.Compression.FileSystem

	$files = [ordered]@{}
	$build = Join-Path $script:RepoRoot "Chummer/bin/$Configuration"
	if (-not (Test-Path (Join-Path $build 'Chummer.exe'))) { throw "No build in $build." }
	foreach ($file in Get-ChildItem $build -Recurse -File) {
		$files[$file.FullName.Substring($build.Length + 1).Replace('\', '/')] = $file.FullName
	}
	$extras = 'LICENSE', 'README.md', 'tools/mono/start-linux.sh', 'tools/mono/start-macos.sh'
	foreach ($extra in $extras) {
		$files[(Split-Path $extra -Leaf)] = Join-Path $script:RepoRoot $extra
	}

	New-Item -ItemType Directory -Force $Destination | Out-Null
	$zip = Join-Path (Resolve-Path $Destination) "$Name.zip"
	if (Test-Path $zip) { Remove-Item $zip }
	$archive = [IO.Compression.ZipFile]::Open($zip, 'Create')
	try {
		foreach ($entry in $files.GetEnumerator()) {
			$item = [IO.Compression.ZipFileExtensions]::CreateEntryFromFile(
				$archive, $entry.Value, "$Name/$($entry.Key)")
			# - rwxr-xr-x for the start scripts, rw-r--r-- for the rest
			$mode = if ($entry.Key -like '*.sh') { 0x81ED } else { 0x81A4 }
			$item.ExternalAttributes = $mode -shl 16
		}
	}
	finally {
		$archive.Dispose()
	}
	Set-ZipHostUnix $zip
	return $zip
}

# - unzip and Archive Utility honour the mode bits only when the archive says it was made on Unix
# - .NET always records the platform it runs on
function Set-ZipHostUnix {
	param([Parameter(Mandatory)][string] $Path)
	$bytes = [IO.File]::ReadAllBytes($Path)
	$eocd = $bytes.Length - 22
	while ($eocd -ge 0 -and [BitConverter]::ToUInt32($bytes, $eocd) -ne 0x06054b50) { $eocd-- }
	if ($eocd -lt 0) { throw "No end of central directory in $Path." }
	$count = [BitConverter]::ToUInt16($bytes, $eocd + 10)
	$offset = [int][BitConverter]::ToUInt32($bytes, $eocd + 16)
	for ($i = 0; $i -lt $count; $i++) {
		if ([BitConverter]::ToUInt32($bytes, $offset) -ne 0x02014b50) {
			throw "Broken central directory in $Path."
		}
		$bytes[$offset + 5] = 3
		$offset += 46 + [BitConverter]::ToUInt16($bytes, $offset + 28) +
			[BitConverter]::ToUInt16($bytes, $offset + 30) + [BitConverter]::ToUInt16($bytes, $offset + 32)
	}
	[IO.File]::WriteAllBytes($Path, $bytes)
}

Export-ModuleMember -Function Get-ReleaseBump, Get-LatestReleaseVersion, Get-NextReleaseVersion,
	Resolve-ReleaseVersion, Get-ReleaseNotes, Set-AssemblyVersion, New-ReleasePackage
