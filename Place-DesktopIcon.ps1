# Place-DesktopIcon.ps1 - move a desktop icon to a corner of the primary screen.
# If another icon already sits there, the icon goes into the nearest free cell to its left.
# Usage: pwsh -File Place-DesktopIcon.ps1 -Name "StampFinder" -Corner LowerRight
param([string]$Name = 'StampFinder', [ValidateSet('LowerRight', 'LowerLeft', 'UpperRight', 'UpperLeft')][string]$Corner = 'LowerRight')
Add-Type -AssemblyName System.Windows.Forms
Add-Type @"
using System; using System.Runtime.InteropServices; using System.Text; using System.Collections.Generic;
public static class StampDeskIcons {
  [DllImport("user32.dll")] static extern IntPtr FindWindow(string c, string w);
  [DllImport("user32.dll")] static extern IntPtr FindWindowEx(IntPtr p, IntPtr a, string c, string w);
  [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
  [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
  [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
  [DllImport("kernel32.dll")] static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr a, uint s, uint t, uint p);
  [DllImport("kernel32.dll")] static extern bool VirtualFreeEx(IntPtr h, IntPtr a, uint s, uint t);
  [DllImport("kernel32.dll")] static extern bool WriteProcessMemory(IntPtr h, IntPtr a, byte[] b, uint s, out uint w);
  [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] b, uint s, out uint r);
  [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
  [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
  delegate bool EnumProc(IntPtr h, IntPtr l);
  const uint LVM_GETITEMCOUNT=0x1004, LVM_GETITEMTEXTW=0x1073, LVM_SETITEMPOSITION=0x100F, LVM_GETITEMPOSITION=0x1010, LVM_GETITEMSPACING=0x1033;
  const uint PROCESS_VM = 0x38, MEM_COMMIT = 0x1000, MEM_RELEASE = 0x8000, PAGE_READWRITE = 4;
  [StructLayout(LayoutKind.Sequential)] struct LVITEM { public uint mask; public int iItem; public int iSubItem; public uint state; public uint stateMask; public IntPtr pszText; public int cchTextMax; public int iImage; public IntPtr lParam; public int iIndent; public int iGroupId; public uint cColumns; public IntPtr puColumns; public IntPtr piColFmt; public int iGroup; }
  public class Icon { public string Name; public int X; public int Y; }

  public static IntPtr FindListView() {
    IntPtr progman = FindWindow("Progman", null);
    IntPtr dv = FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
    if (dv == IntPtr.Zero) {
      EnumWindows((h, l) => { if (dv == IntPtr.Zero) { IntPtr w = FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null); if (w != IntPtr.Zero) dv = w; } return true; }, IntPtr.Zero);
    }
    return dv == IntPtr.Zero ? IntPtr.Zero : FindWindowEx(dv, IntPtr.Zero, "SysListView32", null);
  }

  // The desktop list view lives in Explorer's process, so item text and positions are read through memory allocated there.
  public static List<Icon> GetIcons(IntPtr lv) {
    var icons = new List<Icon>();
    int n = (int)SendMessage(lv, LVM_GETITEMCOUNT, IntPtr.Zero, IntPtr.Zero);
    uint pid; GetWindowThreadProcessId(lv, out pid);
    IntPtr hp = OpenProcess(PROCESS_VM, false, pid);
    uint sz = (uint)Marshal.SizeOf(typeof(LVITEM)); uint bufsz = 1024;
    IntPtr rItem = VirtualAllocEx(hp, IntPtr.Zero, sz, MEM_COMMIT, PAGE_READWRITE);
    IntPtr rText = VirtualAllocEx(hp, IntPtr.Zero, bufsz, MEM_COMMIT, PAGE_READWRITE);
    IntPtr rPoint = VirtualAllocEx(hp, IntPtr.Zero, 8, MEM_COMMIT, PAGE_READWRITE);
    for (int i = 0; i < n; i++) {
      var it = new LVITEM { mask = 1, iItem = i, iSubItem = 0, pszText = rText, cchTextMax = (int)bufsz/2 };
      IntPtr local = Marshal.AllocHGlobal((int)sz); Marshal.StructureToPtr(it, local, false);
      byte[] b = new byte[sz]; Marshal.Copy(local, b, 0, (int)sz); Marshal.FreeHGlobal(local);
      uint w; WriteProcessMemory(hp, rItem, b, sz, out w);
      SendMessage(lv, LVM_GETITEMTEXTW, (IntPtr)i, rItem);
      byte[] tb = new byte[bufsz]; uint r; ReadProcessMemory(hp, rText, tb, bufsz, out r);
      string s = Encoding.Unicode.GetString(tb); int z = s.IndexOf('\0');
      SendMessage(lv, LVM_GETITEMPOSITION, (IntPtr)i, rPoint);
      byte[] pb = new byte[8]; ReadProcessMemory(hp, rPoint, pb, 8, out r);
      icons.Add(new Icon { Name = z >= 0 ? s.Substring(0, z) : s, X = BitConverter.ToInt32(pb, 0), Y = BitConverter.ToInt32(pb, 4) });
    }
    VirtualFreeEx(hp, rItem, 0, MEM_RELEASE); VirtualFreeEx(hp, rText, 0, MEM_RELEASE); VirtualFreeEx(hp, rPoint, 0, MEM_RELEASE); CloseHandle(hp);
    return icons;
  }
  public static int[] GetSpacing(IntPtr lv) {
    long v = (long)SendMessage(lv, LVM_GETITEMSPACING, IntPtr.Zero, IntPtr.Zero);
    return new[] { (int)(v & 0xFFFF), (int)((v >> 16) & 0xFFFF) };
  }
  public static void SetPos(IntPtr lv, int idx, int x, int y) {
    SendMessage(lv, LVM_SETITEMPOSITION, (IntPtr)idx, (IntPtr)((y << 16) | (x & 0xFFFF)));
  }
}
"@
$lv = [StampDeskIcons]::FindListView()
if ($lv -eq [IntPtr]::Zero) { Write-Error 'Desktop list view not found'; exit 1 }
$icons = [StampDeskIcons]::GetIcons($lv)
$idx = -1
for ($i = 0; $i -lt $icons.Count; $i++) { if ($icons[$i].Name -eq $Name) { $idx = $i } }
if ($idx -lt 0) { Write-Error "Icon '$Name' not found. Icons: $(($icons | ForEach-Object Name) -join ', ')"; exit 1 }

$spacing = [StampDeskIcons]::GetSpacing($lv)
$cellX = [Math]::Max(60, $spacing[0]); $cellY = [Math]::Max(60, $spacing[1])
$wa = [System.Windows.Forms.Screen]::PrimaryScreen.WorkingArea
$right = $Corner -like '*Right'; $lower = $Corner -like 'Lower*'
$x = if ($right) { $wa.Right - $cellX - 10 } else { $wa.Left + 10 }
$y = if ($lower) { $wa.Bottom - $cellY - 10 } else { $wa.Top + 10 }
$stepX = if ($right) { -$cellX } else { $cellX }

# Walk along the edge until the cell is not taken by a different icon.
$moved = 0
while ($icons | Where-Object { $_.Name -ne $Name -and [Math]::Abs($_.X - $x) -lt ($cellX / 2) -and [Math]::Abs($_.Y - $y) -lt ($cellY / 2) }) {
    $x += $stepX; $moved++
    if ($x -lt $wa.Left -or $x -gt $wa.Right - $cellX) { Write-Error 'No free cell along that edge'; exit 1 }
}
[StampDeskIcons]::SetPos($lv, $idx, $x, $y)
$after = [StampDeskIcons]::GetIcons($lv)[$idx]
"Placed '$Name' at $($after.X),$($after.Y) (asked $x,$y; cell ${cellX}x${cellY}; skipped $moved occupied cell(s)) on primary screen $($wa.Width)x$($wa.Height)"
