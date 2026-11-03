param($Name,[switch]$Auto,[int]$Sec=40)
Add-Type @'
using System; using System.Runtime.InteropServices;
public static class W { [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, UIntPtr e); }
'@
$exe='F:\Developer\Metr0niks-hardlight-build\unity\Builds\Hardlight-Dev-Win64\Metr0niks-Hardlight.exe'
$base='F:\Developer\Metr0niks-hardlight-build\Temp\pt3'
$a=@('-screen-fullscreen','0','-screen-width','1600','-screen-height','900','-hlsolo','-hlscenario',"`"$base\sc\$Name.json`"",'-hlshots',"`"$base\shots`"",'-logFile',"`"$base\$Name.log`"",'-quitafter',$Sec)
if($Auto){$a+='-autopilot'}
$p=Start-Process $exe -ArgumentList $a -PassThru
Start-Sleep 4
for($i=0;$i -lt 3;$i++){ $p.Refresh(); if($p.MainWindowHandle -ne 0){ [W]::keybd_event(0x12,0,0,[UIntPtr]::Zero); [void][W]::SetForegroundWindow($p.MainWindowHandle); [W]::keybd_event(0x12,0,2,[UIntPtr]::Zero); break }; Start-Sleep 1 }
$p.WaitForExit(($Sec+60)*1000) | Out-Null
if(-not $p.HasExited){$p.Kill();"killed"}else{"exit $($p.ExitCode)"}
