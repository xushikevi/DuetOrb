[CmdletBinding()]
param([Parameter(Mandatory,Position=0,ParameterSetName='Run')][ValidateNotNullOrEmpty()][string]$Question,
      [string]$Topic='协作复核',
      [Parameter(Mandatory,ParameterSetName='Demo')][switch]$Demo)
$ErrorActionPreference='Stop'
if ($Demo) {
    $Topic='示例 · 阅读器'
    $Question='阅读器怎样记住阅读位置？'
} else {
    if ($Question.TrimStart().StartsWith('-')) { throw '问题不能以连字符开头。' }
    $harness=(Get-Command dsh.ps1,dsh.exe -CommandType ExternalScript,Application -ErrorAction SilentlyContinue | Select-Object -First 1).Source
    if (!$harness) { throw '请先配置 DeepSeek Harness，并将 dsh.ps1 或 dsh.exe 加入 PATH。' }
}
$traceRoot=Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'CodexDeepSeekBoard\exchanges'
[IO.Directory]::CreateDirectory($traceRoot) | Out-Null
$id=[Guid]::NewGuid().ToString('N')
$isolated=Join-Path ([IO.Path]::GetTempPath()) ('dsh-board-'+$id)
[IO.Directory]::CreateDirectory($isolated) | Out-Null
$now=[DateTimeOffset]::UtcNow
$tracePath=Join-Path $traceRoot ($now.ToString('yyyyMMddHHmmssfffffff')+'-'+$id+'.json')
$record=[ordered]@{topic=$Topic;question=$Question;started=$now.ToString('o');state='waiting';answer='';finished='';pid=$PID;processTicks=([Diagnostics.Process]::GetCurrentProcess().StartTime.ToUniversalTime().Ticks.ToString())}
function Write-Record {
    $scratch=$tracePath+'.tmp'
    [IO.File]::WriteAllText($scratch,($record | ConvertTo-Json -Depth 3 -Compress),[Text.UTF8Encoding]::new($false))
    if ([IO.File]::Exists($tracePath)) { [IO.File]::Replace($scratch,$tracePath,($tracePath+'.previous')); [IO.File]::Delete($tracePath+'.previous') }
    else { [IO.File]::Move($scratch,$tracePath) }
}
Write-Record
$priorEncoding=[Console]::OutputEncoding
Push-Location -LiteralPath $isolated
try {
    [Console]::OutputEncoding=[Text.UTF8Encoding]::new($false)
    if ($Demo) {
        $outputLines=@('保存段落编号和段内字符偏移。下次打开时，先按当前窗口宽度排版，再定位到对应字符。')
        $code=0
    } else {
        $outputLines = @(& $harness --profile headless $Question 2>&1)
        $code=$LASTEXITCODE
    }
    $message=($outputLines | ForEach-Object { $_.ToString() }) -join [Environment]::NewLine
    if($code -ne 0){throw ('DeepSeek Harness 退出码 '+$code+'. '+$message)}
    if([string]::IsNullOrWhiteSpace($message)){throw 'DeepSeek Harness 没有返回文本。'}
    $record.answer=$message
    $record.state='done'
} catch {
    $record.state='error';$record.answer=$_.Exception.Message
} finally {
    [Console]::OutputEncoding=$priorEncoding
    Pop-Location
    try { [IO.Directory]::Delete($isolated,$false) } catch [IO.IOException] {}
    $record.finished=[DateTimeOffset]::UtcNow.ToString('o')
    Write-Record
}
if($record.state -eq 'error'){throw $record.answer}
Write-Output $record.answer
