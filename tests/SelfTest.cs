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
static class SelfTest {
    static void Assert(bool ok,string msg) { if(!ok) throw new Exception(msg); }
    internal static void Run(bool desktopChecks=true) {
        var output=new StringBuilder();
        using(var b=new Bitmap(48,32,PixelFormat.Format24bppRgb)) {
            using(var g=Graphics.FromImage(b)) g.Clear(Color.FromArgb(20,90,160));
            var transfer=new ImageTransfer(b);
            foreach(var format in transfer.Formats()) {
                var f=format; Assert(transfer.QueryGetData(ref f)==0,"QueryGetData"); STGMEDIUM m; transfer.GetData(ref f,out m);
                try {
                    if(m.tymed==TYMED.TYMED_ISTREAM) {
                        var stream=(IStream)Marshal.GetObjectForIUnknown(m.unionmember); var bytes=new byte[8]; stream.Read(bytes,8,IntPtr.Zero); Assert(bytes[0]==137 && bytes[1]==80,"PNG stream signature"); Marshal.ReleaseComObject(stream);
                    } else {
                        IntPtr p=Native.GlobalLock(m.unionmember);
                        try {
                            if(f.cfFormat==8) { Assert(Marshal.ReadInt32(p)==40,"DIB header"); Assert(Marshal.ReadInt32(p,4)==48 && Marshal.ReadInt32(p,8)==32,"DIB size"); }
                            if(f.cfFormat==unchecked((short)DataFormats.GetFormat("FileGroupDescriptorW").Id)) {
                                Assert(Marshal.ReadInt32(p)==1,"File count"); Assert(Marshal.PtrToStringUni(IntPtr.Add(p,76))==transfer.FileName,"Virtual filename"); Assert(Marshal.ReadInt32(p,72)>8,"File length");
                            }
                        } finally { Native.GlobalUnlock(m.unionmember); }
                    }
                } finally { Native.ReleaseStgMedium(ref m); }
                output.AppendLine("PASS: "+DataFormats.GetFormat((ushort)f.cfFormat).Name);
            }
            var contents=new FORMATETC {cfFormat=unchecked((short)DataFormats.GetFormat("FileContents").Id),dwAspect=DVASPECT.DVASPECT_CONTENT,lindex=0,tymed=TYMED.TYMED_HGLOBAL};
            STGMEDIUM raw; transfer.GetData(ref contents,out raw); Assert(raw.tymed==TYMED.TYMED_HGLOBAL,"HGLOBAL file fallback"); Native.ReleaseStgMedium(ref raw); output.AppendLine("PASS: FileContents HGLOBAL fallback");
            contents.lindex=1; Assert(transfer.QueryGetData(ref contents)!=0,"Invalid file index rejected");
            var en=transfer.EnumFormatEtc(DATADIR.DATADIR_GET); var fs=new FORMATETC[1]; int[] fetched=new int[1]; int count=0; while(en.Next(1,fs,fetched)==0) count++; Assert(count==transfer.Formats().Length,"Enumeration count"); output.AppendLine("PASS: enumeration + invalid file index");
        }
        if(desktopChecks) {
        using(var form=new Form()) {
            bool registered=Native.RegisterHotKey(form.Handle,81,0x4000|1|2|4,(uint)Keys.F11);
            Assert(registered,"Native hotkey registration"); Native.UnregisterHotKey(form.Handle,81); output.AppendLine("PASS: global hotkey register / release");
        }
        Rectangle desktop=SystemInformation.VirtualScreen; Assert(desktop.Width>0 && desktop.Height>0,"Desktop geometry");
        using(var frame=new Bitmap(4,4)) using(var g=Graphics.FromImage(frame)) g.CopyFromScreen(desktop.Location,Point.Empty,new Size(4,4));
        output.AppendLine("PASS: desktop capture in memory"); output.AppendLine("No screenshot files written; user clipboard untouched.");
        } else output.AppendLine("SKIP: interactive desktop checks (--headless); clipboard untouched.");
        File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),output.ToString());
    }
}
}
