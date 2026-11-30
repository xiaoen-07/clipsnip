using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;
using System.Xml.Serialization;
using System.Windows.Automation;
using ComData = System.Runtime.InteropServices.ComTypes.IDataObject;
namespace ClipSnip {
static class Native {
    [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll", SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr h,int id,uint mods,uint key);
    [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr h,int id);
    [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr h,out RECT r);
    [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)] internal static extern int GetWindowText(IntPtr h,StringBuilder s,int n);
    internal delegate bool EnumProc(IntPtr h,IntPtr p);
    [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumProc f,IntPtr p);
    [DllImport("user32.dll")] internal static extern int SendMessage(IntPtr h,int m,IntPtr w,IntPtr l);
    [DllImport("user32.dll")] internal static extern bool ReleaseCapture();
    [DllImport("kernel32.dll")] internal static extern IntPtr GlobalAlloc(uint flags,UIntPtr size);
    [DllImport("kernel32.dll")] internal static extern IntPtr GlobalLock(IntPtr h);
    [DllImport("kernel32.dll")] internal static extern bool GlobalUnlock(IntPtr h);
    [DllImport("ole32.dll")] internal static extern int OleSetClipboard(ComData d);
    [DllImport("ole32.dll")] internal static extern int OleIsCurrentClipboard(ComData d);
    [DllImport("ole32.dll")] internal static extern void ReleaseStgMedium(ref STGMEDIUM m);
    [DllImport("ole32.dll")] internal static extern int CreateStreamOnHGlobal(IntPtr h,bool release,out IStream s);
    [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int Left,Top,Right,Bottom; }
}
}
