<#
.SYNOPSIS
Builds the NetDb SQL reference as HTML pages and a single Word document.

.DESCRIPTION
The Markdown files in this folder are the source. The output goes to the _build folder next to this
script, which is not committed. HTML pages are written to _build\html, with README.md becoming index.html.
The Word document is written to _build\NetDb-SQL-Reference.docx.

Links between pages are rewritten for each format. In HTML they point to the .html pages. In the Word
document they become plain text, because links between separate .md files do not work in DOCX. Links to
the test project are also turned into plain text, because the test project is not part of the output.

.PARAMETER Pandoc
Path to pandoc.exe. Pandoc 3 or later is needed. When omitted, pandoc on the PATH is used, then the
per-user install location (%LOCALAPPDATA%\Pandoc\pandoc.exe).

.PARAMETER OutputDirectory
Folder for the generated files. Defaults to _build next to this script.

.EXAMPLE
.\build.ps1

.EXAMPLE
.\build.ps1 -Pandoc "C:\Tools\pandoc\pandoc.exe"
#>
[CmdletBinding()]
param(
	[string]$Pandoc,
	[string]$OutputDirectory = (Join-Path $PSScriptRoot '_build')
)

$ErrorActionPreference = 'Stop'

function Resolve-Pandoc([string]$Requested) {
	$candidates = @()
	if ($Requested) {
		$candidates += $Requested
	}
	else {
		$command = Get-Command pandoc -ErrorAction SilentlyContinue
		if ($command) { $candidates += $command.Source }
		$candidates += (Join-Path $env:LOCALAPPDATA 'Pandoc\pandoc.exe')
	}

	foreach ($candidate in $candidates) {
		if (Test-Path -LiteralPath $candidate -PathType Leaf) {
			return (Resolve-Path -LiteralPath $candidate).Path
		}
	}

	throw "Pandoc was not found. Install it with 'winget install JohnMacFarlane.Pandoc' or pass -Pandoc <path>."
}

function Convert-Links([string]$Text, [string]$Format) {
	$pattern = '\[([^\]]+)\]\(([^)\s]+)\)'
	return [regex]::Replace($Text, $pattern, {
		param($match)
		$linkText = $match.Groups[1].Value
		$target = $match.Groups[2].Value

		if ($target -match '^[a-zA-Z][a-zA-Z0-9+.-]*:') { return $match.Value }

		if ($target -match '^(?<file>[^#]+)\.md(?<anchor>#.*)?$') {
			if ($Format -eq 'Html') {
				return "[$linkText]($($Matches['file']).html$($Matches['anchor']))"
			}
			return $linkText
		}

		if ($target -match '\.cs(#.*)?$') { return $linkText }

		return $match.Value
	})
}

function Write-Utf8([string]$Path, [string]$Text) {
	[IO.File]::WriteAllText($Path, $Text, [Text.UTF8Encoding]::new($false))
}

function Invoke-Pandoc([string]$Exe, [string[]]$Arguments, [string]$Description) {
	& $Exe @Arguments
	if ($LASTEXITCODE -ne 0) { throw "Pandoc failed while building $Description." }
}

$pandocExe = Resolve-Pandoc -Requested $Pandoc
$sourceDirectory = $PSScriptRoot

$pages = @(
	'README.md'
	'01-getting-started.md'
	'02-connections-and-modes.md'
	'03-data-types.md'
	'04-tables.md'
	'05-indexes-keys-and-comments.md'
	'06-changing-data.md'
	'07-select.md'
	'08-joins.md'
	'09-expressions.md'
	'10-functions-and-aggregates.md'
	'11-parameters-and-scripts.md'
	'12-transactions-and-durability.md'
	'13-schema-api.md'
	'14-unsupported-and-compatibility.md'
	'appendix-a-reserved-words.md'
	'appendix-b-glossary.md'
	'examples-matrix.md'
)

$mdDirectory = Join-Path $OutputDirectory 'md'
$htmlDirectory = Join-Path $OutputDirectory 'html'
New-Item -ItemType Directory -Force -Path $mdDirectory, $htmlDirectory | Out-Null
Copy-Item -LiteralPath (Join-Path $sourceDirectory 'style.css') -Destination $htmlDirectory -Force

foreach ($page in $pages) {
	$text = Convert-Links ([IO.File]::ReadAllText((Join-Path $sourceDirectory $page))) 'Html'
	$tempSource = Join-Path $mdDirectory $page
	Write-Utf8 $tempSource $text

	$title = [regex]::Match($text, '(?m)^# (.+)$').Groups[1].Value
	$outputName = if ($page -eq 'README.md') { 'index.html' } else { [IO.Path]::ChangeExtension($page, '.html') }
	$outputFile = Join-Path $htmlDirectory $outputName

	Invoke-Pandoc $pandocExe @(
		$tempSource
		'--standalone'
		'--from', 'markdown'
		'--to', 'html5'
		'--css', 'style.css'
		'--metadata', "pagetitle=$title"
		'--output', $outputFile
	) $page
}

$brokenLinks = Select-String -Path (Join-Path $htmlDirectory '*.html') -Pattern 'href="[^"#:]+\.(md|cs)(#[^"]*)?"' -List
if ($brokenLinks) {
	throw "Links to Markdown or source files remain in the HTML: $($brokenLinks.Path -join ', ')"
}

$fence = '```'
$pageBreak = "`r`n`r`n$fence{=openxml}`r`n<w:p><w:r><w:br w:type=""page""/></w:r></w:p>`r`n$fence`r`n`r`n"
$combinedText = ($pages | ForEach-Object {
	Convert-Links ([IO.File]::ReadAllText((Join-Path $sourceDirectory $_))) 'Docx'
}) -join $pageBreak
$combinedSource = Join-Path $mdDirectory 'NetDb-SQL-Reference.md'
Write-Utf8 $combinedSource $combinedText

$docxFile = Join-Path $OutputDirectory 'NetDb-SQL-Reference.docx'
Invoke-Pandoc $pandocExe @(
	$combinedSource
	'--from', 'markdown'
	'--to', 'docx'
	'--toc'
	'--toc-depth', '2'
	'--metadata', 'title=NetDb SQL Reference'
	'--output', $docxFile
) 'the Word document'

Remove-Item -LiteralPath $mdDirectory -Recurse -Force

Write-Host "HTML pages: $htmlDirectory"
Write-Host "Word document: $docxFile"
