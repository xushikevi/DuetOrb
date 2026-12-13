# Keep test records separate from any actual conversations.
$ErrorActionPreference='Stop'
$root=Join-Path $PSScriptRoot ('..\build\stub-'+[Guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
$root=(Resolve-Path $root).Path
@'
if ($args.Count -ne 3 -or $args[0] -ne '--profile' -or $args[1] -ne 'headless') { throw 'Bad arguments' }
if ($args[2] -eq 'expect failure') { throw 'Test failure' }
$global:LASTEXITCODE=0
Write-Output $args[2]
'@ | Set-Content (Join-Path $root 'dsh.ps1') -Encoding UTF8
$source=Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot '..\Invoke-DeepSeek.ps1')
$source=$source.Replace("([Environment]::GetFolderPath('LocalApplicationData'))",'$root')
if (!$source.Contains('Join-Path $root ')) { throw 'Test folder was not set' }
$invoke=[scriptblock]::Create($source)
$oldPath=$env:Path
try {
    $env:Path=$root
    & $invoke -Demo | Out-Null
    $payload='sample "text" $variable & punctuation'
    if ((& $invoke -Question $payload) -ne $payload) { throw 'Question changed' }
    $failed=$false
    try { & $invoke -Question 'expect failure' } catch { $failed=$true }
    $records=Get-ChildItem $root -Recurse -Filter *.json | ForEach-Object {
        Get-Content -LiteralPath $_.FullName -Raw -Encoding UTF8 | ConvertFrom-Json
    }
    if (!$failed -or @($records | Where-Object state -eq done).Count -ne 2 -or
        @($records | Where-Object state -eq error).Count -ne 1) { throw 'Incorrect record states' }
    'OK offline demo, mock reply, mock failure'
} finally { $env:Path=$oldPath }
