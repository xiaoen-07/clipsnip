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
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public sealed class FormatEnumerator : IEnumFORMATETC {
    readonly FORMATETC[] fs; int at;
    public FormatEnumerator(FORMATETC[] f) { fs=f; }
    public int Next(int count,FORMATETC[] result,int[] fetched) { int n=0; while(n<count && at<fs.Length) result[n++]=fs[at++]; if(fetched!=null) fetched[0]=n; return n==count?0:1; }
    public int Skip(int n) { int left=fs.Length-at; at+=Math.Min(left,n); return left>=n?0:1; }
    public int Reset() { at=0; return 0; }
    public void Clone(out IEnumFORMATETC e) { var c=new FormatEnumerator(fs); c.at=at; e=c; }
}
}
