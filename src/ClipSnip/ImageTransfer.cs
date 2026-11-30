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
// OLE virtual file + ordinary image formats. All pixels and PNG bytes stay in memory.
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class ImageTransfer : ComData {
    readonly Dictionary<short,byte[]> blobs=new Dictionary<short,byte[]>();
    readonly short contents;
    readonly byte[] png;
    public readonly string FileName;
    static short Format(string s) { return unchecked((short)DataFormats.GetFormat(s).Id); }
    public ImageTransfer(Bitmap image) {
        using(var m=new MemoryStream()) { image.Save(m,ImageFormat.Png); png=m.ToArray(); }
        FileName="截图_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png";
        blobs[Format("PNG")]=png;
        using(var m=new MemoryStream()) { image.Save(m,ImageFormat.Bmp); byte[] bmp=m.ToArray(); byte[] dib=new byte[bmp.Length-14]; Buffer.BlockCopy(bmp,14,dib,0,dib.Length); blobs[8]=dib; }
        byte[] descriptor=new byte[596];
        using(var w=new BinaryWriter(new MemoryStream(descriptor))) {
            w.Write(1); w.Write(0x00000044u); // FD_ATTRIBUTES | FD_FILESIZE
            w.BaseStream.Position=40; w.Write(0x80u); // FILE_ATTRIBUTE_NORMAL
            w.BaseStream.Position=68; w.Write(0u); w.Write((uint)png.Length);
            w.Write(Encoding.Unicode.GetBytes(FileName));
        }
        blobs[Format("FileGroupDescriptorW")]=descriptor;
        contents=Format("FileContents");
        blobs[Format("Preferred DropEffect")]=BitConverter.GetBytes(1); // copy
        // Ask Windows clipboard history/cloud not to persist screenshots.
        blobs[Format("CanIncludeInClipboardHistory")]=BitConverter.GetBytes(0);
        blobs[Format("CanUploadToCloudClipboard")]=BitConverter.GetBytes(0);
    }
    public FORMATETC[] Formats() {
        var fs=new List<FORMATETC>();
        foreach(var b in blobs) fs.Add(new FORMATETC {cfFormat=b.Key,dwAspect=DVASPECT.DVASPECT_CONTENT,lindex=-1,tymed=TYMED.TYMED_HGLOBAL});
        fs.Add(new FORMATETC {cfFormat=contents,dwAspect=DVASPECT.DVASPECT_CONTENT,lindex=0,tymed=TYMED.TYMED_ISTREAM|TYMED.TYMED_HGLOBAL});
        return fs.ToArray();
    }
    public int QueryGetData(ref FORMATETC f) {
        if(f.dwAspect!=DVASPECT.DVASPECT_CONTENT) return unchecked((int)0x8004006B);
        if(f.cfFormat==contents) {
            if(f.lindex!=0 && f.lindex!=-1) return unchecked((int)0x80040068);
            return (f.tymed&(TYMED.TYMED_ISTREAM|TYMED.TYMED_HGLOBAL))!=0?0:unchecked((int)0x80040069);
        }
        return blobs.ContainsKey(f.cfFormat) && (f.tymed&TYMED.TYMED_HGLOBAL)!=0 ? 0:unchecked((int)0x80040064);
    }
    public void GetData(ref FORMATETC f,out STGMEDIUM m) {
        int hr=QueryGetData(ref f); if(hr!=0) Marshal.ThrowExceptionForHR(hr);
        byte[] data=f.cfFormat==contents?png:blobs[f.cfFormat];
        m=new STGMEDIUM();
        if(f.cfFormat==contents && (f.tymed&TYMED.TYMED_ISTREAM)!=0) {
            IStream stream; Marshal.ThrowExceptionForHR(Native.CreateStreamOnHGlobal(IntPtr.Zero,true,out stream));
            stream.Write(data,data.Length,IntPtr.Zero); stream.Seek(0,0,IntPtr.Zero);
            m.tymed=TYMED.TYMED_ISTREAM; m.unionmember=Marshal.GetComInterfaceForObject(stream,typeof(IStream)); Marshal.ReleaseComObject(stream);
        } else {
            IntPtr h=Native.GlobalAlloc(0x42,(UIntPtr)data.Length); if(h==IntPtr.Zero) throw new OutOfMemoryException();
            IntPtr p=Native.GlobalLock(h); Marshal.Copy(data,0,p,data.Length); Native.GlobalUnlock(h);
            m.tymed=TYMED.TYMED_HGLOBAL; m.unionmember=h;
        }
    }
    public IEnumFORMATETC EnumFormatEtc(DATADIR dir) { if(dir!=DATADIR.DATADIR_GET) throw new NotImplementedException(); return new FormatEnumerator(Formats()); }
    public void GetDataHere(ref FORMATETC f,ref STGMEDIUM m) { throw new COMException("Unsupported",unchecked((int)0x80040069)); }
    public int GetCanonicalFormatEtc(ref FORMATETC a,out FORMATETC b) { b=a; b.ptd=IntPtr.Zero; return 0x40130; }
    public void SetData(ref FORMATETC f,ref STGMEDIUM m,bool release) { if(release) Native.ReleaseStgMedium(ref m); }
    public int DAdvise(ref FORMATETC f,ADVF a,IAdviseSink sink,out int c) { c=0; return unchecked((int)0x80040003); }
    public void DUnadvise(int c) { throw new NotImplementedException(); }
    public int EnumDAdvise(out IEnumSTATDATA e) { e=null; return unchecked((int)0x80040003); }
}
}
