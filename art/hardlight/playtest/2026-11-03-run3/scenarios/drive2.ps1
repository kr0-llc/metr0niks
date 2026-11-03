param([string]$Scn,[string]$CmdFile='cmds.txt')
Add-Type -AssemblyName System.Drawing
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class D {
 [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L,T,R,B; }
 [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
 [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
 [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X,Y; }
 [DllImport("user32.dll")] public static extern bool SetCursorPos(int x,int y);
 [DllImport("user32.dll")] public static extern void mouse_event(uint f,int dx,int dy,uint d,UIntPtr e);
 [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, UIntPtr e);
 [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint c, uint t);
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
'@
[void][D]::SetProcessDPIAware()
$base='F:\Developer\Metr0niks-hardlight-build\Temp\pt3'
$exe='F:\Developer\Metr0niks-hardlight-build\unity\Builds\Hardlight-Dev-Win64\Metr0niks-Hardlight.exe'
$cmdf="$base\$CmdFile";  $outf="$base\drive.out"; Set-Content $outf ''
$sd="$base\save"; New-Item -ItemType Directory -Force $sd | Out-Null
$a=@('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-hlsolo','-hlscenario',"`"$base\sc\$Scn.json`"",'-hlshots',"`"$base\shots`"",'-logFile',"`"$base\drive.log`"")
if($ArgsLine){$a+=$ArgsLine.Split(' ')}
$p=Start-Process $exe -ArgumentList $a -PassThru
Start-Sleep 6
$vk=@{'tab'=0x09;'enter'=0x0D;'space'=0x20;'esc'=0x1B;'shift'=0x10;'ctrl'=0x11;'`'=0xC0;'='=0xBB;'-'=0xBD;'up'=0x26;'down'=0x28;'left'=0x25;'right'=0x27;'f9'=0x78;'h'=0x48}
function VK($n){ if($vk.ContainsKey($n)){return $vk[$n]} ; return [int][char]$n.ToUpper() }
function Key($n,$ms){ $k=VK $n; $s=[D]::MapVirtualKey($k,0); [D]::keybd_event([byte]$k,[byte]$s,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds $ms; [D]::keybd_event([byte]$k,[byte]$s,2,[UIntPtr]::Zero) }
function Focus(){ $p.Refresh(); [D]::keybd_event(0x12,0,0,[UIntPtr]::Zero); [void][D]::SetForegroundWindow($p.MainWindowHandle); [D]::keybd_event(0x12,0,2,[UIntPtr]::Zero) }
function Origin(){ $pt=New-Object D+POINT; [void][D]::ClientToScreen($p.MainWindowHandle,[ref]$pt); $pt }
function Click($x,$y){ $o=Origin; [void][D]::SetCursorPos($o.X+$x,$o.Y+$y); Start-Sleep -Milliseconds 120; [D]::mouse_event(2,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 80; [D]::mouse_event(4,0,0,0,[UIntPtr]::Zero) }
function Shot($n){ $o=Origin; $bmp=New-Object System.Drawing.Bitmap 1600,900; $g=[System.Drawing.Graphics]::FromImage($bmp); $g.CopyFromScreen($o.X,$o.Y,0,0,$bmp.Size); $bmp.Save("$base\shots\$n.png",[System.Drawing.Imaging.ImageFormat]::Png); $g.Dispose(); $bmp.Dispose() }
Focus
$done=0
while(-not $p.HasExited){
  $lines=@(Get-Content $cmdf)
  while($done -lt $lines.Count){
    $l=$lines[$done].Trim(); $done++
    if(-not $l){continue}
    $t=$l.Split(' ')
    try{
    switch($t[0]){
      'key'{ $ms=80; if($t.Count -gt 2){$ms=[int]$t[2]}; Focus; Key $t[1] $ms }
      'hold'{ Focus; $k=VK $t[1]; $s=[D]::MapVirtualKey($k,0); [D]::keybd_event([byte]$k,[byte]$s,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds ([int]$t[2]); [D]::keybd_event([byte]$k,[byte]$s,2,[UIntPtr]::Zero) }
      'click'{ Focus; Click ([int]$t[1]) ([int]$t[2]) }
      'rclick'{ Focus; $o=Origin; [void][D]::SetCursorPos($o.X+[int]$t[1],$o.Y+[int]$t[2]); [D]::mouse_event(8,0,0,0,[UIntPtr]::Zero); Start-Sleep -Milliseconds 80; [D]::mouse_event(16,0,0,0,[UIntPtr]::Zero) }
      'wheel'{ Focus; [D]::mouse_event(0x800,0,0,[uint32]([int]$t[1]),[UIntPtr]::Zero) }
      'type'{ Focus; foreach($c in $t[1].ToCharArray()){ if($c -eq ';'){ continue }; Key ([string]$c) 40 } }
      'shot'{ Shot $t[1] }
      'wait'{ Start-Sleep -Milliseconds ([int]([double]$t[1]*1000)) }
      'quit'{ $p.Kill() }
    }
    Add-Content $outf "ok $l"
    }catch{ Add-Content $outf "err $l $_" }
  }
  Start-Sleep -Milliseconds 150
}
Add-Content $outf 'exited'



