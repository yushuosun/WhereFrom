param([Parameter(Mandatory=$true)][string]$Executable,[Parameter(Mandatory=$true)][string]$Receipt)
$ErrorActionPreference='Stop'
if([Threading.Thread]::CurrentThread.GetApartmentState() -ne 'STA'){throw 'Run with Windows PowerShell -STA'}
Add-Type -AssemblyName System.Windows.Forms
$folder=Join-Path ([IO.Path]::GetTempPath()) ('WhereFromDropTest-'+[Guid]::NewGuid().ToString('N'))
$null=[IO.Directory]::CreateDirectory($folder)
try {
foreach($i in 1..2){
  $f=Join-Path $folder "report $i.pdf"
  Set-Content -LiteralPath $f -Value 'Synthetic QA fixture' -Encoding Ascii
  Set-Content -LiteralPath $f -Stream Zone.Identifier -Value "[ZoneTransfer]$([Environment]::NewLine)ZoneId=3$([Environment]::NewLine)ReferrerUrl=https://example.org/page/$i$([Environment]::NewLine)HostUrl=https://example.org/files/$i.pdf" -Encoding Ascii
}
$a=Join-Path $folder 'report 1.pdf'
$b=Join-Path $folder 'report 2.pdf'
$missing=Join-Path $folder 'missing.pdf'
$plain=Join-Path $folder 'plain.pdf'
Set-Content -LiteralPath $plain -Value 'Synthetic file without metadata' -Encoding Ascii
$fixtureBefore=[ordered]@{ file=(Get-FileHash -LiteralPath $a).Hash; stream=(Get-Content -LiteralPath $a -Stream Zone.Identifier -Raw) }
$bytes=[IO.File]::ReadAllBytes((Resolve-Path -LiteralPath $Executable))
$asm=[Reflection.Assembly]::Load($bytes)
$wt=$asm.GetType('Window',$true)
$w=[Activator]::CreateInstance($wt)
$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$dispatch=([Windows.Forms.Control]).GetMethod('OnDragDrop',$flags)
$pg=$wt.GetField('Page',$flags).GetValue($w)
$dl=$wt.GetField('Download',$flags).GetValue($w)
$pl=$wt.GetField('PathLabel',$flags).GetValue($w)
$st=$wt.GetField('Status',$flags).GetValue($w)
$copyButtons=@($w.Controls[0].Controls | Where-Object {$_ -is [Windows.Forms.Button] -and $_.Text -eq 'Copy'})
if($copyButtons.Count -ne 2){throw 'Expected two Copy buttons'}
function Drop([AllowEmptyCollection()][string[]]$Files,[bool]$NonFile=$false){
  $data=New-Object Windows.Forms.DataObject
  if($NonFile){$data.SetText('Synthetic text drop')}else{$data.SetData([Windows.Forms.DataFormats]::FileDrop,$false,[object]$Files)}
  $event=[Windows.Forms.DragEventArgs]::new($data,0,0,0,[Windows.Forms.DragDropEffects]::Copy,[Windows.Forms.DragDropEffects]::Copy)
  $null=$dispatch.Invoke($w,[object[]]@($event))
}
function Snapshot { [ordered]@{ path=$pl.Text; page=$pg.Text; download=$dl.Text; copy=@($copyButtons | ForEach-Object Enabled); status=$st.Text } }
function Check-Fresh([int]$Index) {
  ($pl.Text -eq "report $Index.pdf" -and $pg.Text -eq "https://example.org/page/$Index" -and $dl.Text -eq "https://example.org/files/$Index.pdf" -and @($copyButtons | Where-Object Enabled).Count -eq 2)
}
function Check-Empty {
  ($pg.Text -eq '' -and $dl.Text -eq '' -and @($copyButtons | Where-Object Enabled).Count -eq 0)
}
$cases=[Collections.Generic.List[object]]::new()
function Case([string]$Name,[bool]$Pass){ $cases.Add([ordered]@{ name=$Name; pass=$Pass; observed=(Snapshot) }) }
try {
  $null=$w.Handle
  Drop @($a); Case 'valid-single-drop-loads-two-urls' (Check-Fresh 1)
  Drop @($a,$b); Case 'multiple-files-clear-previous-selection' ((Check-Empty) -and $pl.Text -eq 'Choose a file to inspect.' -and $st.Text -eq 'Drop one file at a time.')
  Drop @($b); Case 'valid-file-restores-copy-after-rejection' (Check-Fresh 2)
  Drop @(); Case 'empty-file-drop-clears-previous-selection' ((Check-Empty) -and $pl.Text -eq 'Choose a file to inspect.' -and $st.Text -eq 'Drop one file at a time.')
  Drop @($a)
  Drop @() $true; Case 'non-file-drop-clears-previous-selection' ((Check-Empty) -and $pl.Text -eq 'Choose a file to inspect.' -and $st.Text -eq 'Drop one file at a time.')
  Drop @($a)
  Drop @($missing); Case 'missing-file-does-not-preserve-urls' ((Check-Empty) -and $pl.Text -eq 'missing.pdf' -and $st.Text -eq 'The selected file is not available.')
  Drop @($b)
  Drop @($plain); Case 'metadata-free-file-does-not-preserve-urls' ((Check-Empty) -and $pl.Text -eq 'plain.pdf' -and $st.Text -match 'No source metadata')
  Drop @($b); Case 'valid-file-after-read-failure' (Check-Fresh 2)
  Case 'file-and-source-stream-unchanged' ((Get-FileHash -LiteralPath $a).Hash -eq $fixtureBefore.file -and (Get-Content -LiteralPath $a -Stream Zone.Identifier -Raw) -ceq $fixtureBefore.stream)
}finally{$w.Dispose()}
$failed=@($cases | Where-Object {-not $_.pass})
[ordered]@{ receipt='WHEREFROM-DROP-REGRESSION'; time_utc=[DateTime]::UtcNow.ToString('o'); binary=[IO.Path]::GetFileName($Executable); sha256=(Get-FileHash -LiteralPath $Executable).Hash.ToLowerInvariant(); assembly_version=$asm.GetName().Version.ToString(); windows=(Get-CimInstance Win32_OperatingSystem).Version; apartment=[Threading.Thread]::CurrentThread.GetApartmentState().ToString(); scope='Synthetic NTFS files, actual WinForms OnDragDrop and controls; no clipboard write, visible UI, installation, or human trial'; passed=$cases.Count-$failed.Count; total=$cases.Count; cases=$cases.ToArray() } | ConvertTo-Json -Depth 7 | Set-Content -LiteralPath $Receipt -Encoding UTF8
if($failed.Count){exit 1}
}finally{
  foreach($name in 'report 1.pdf','report 2.pdf','plain.pdf'){
    [IO.File]::Delete((Join-Path $folder $name))
  }
  [IO.Directory]::Delete($folder,$false)
}

