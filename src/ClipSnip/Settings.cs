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
public class Settings {
    public uint Modifiers=1;
    public int Key=(int)Keys.A;
    public int X=-1, Y=-1;
    public bool Follow=true;
    public bool Sidebar=false;
    public int OffsetX=230, OffsetY=70;
    public static string FilePath { get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"settings.xml"); } }
    public static Settings Load() { try { using(var s=File.OpenRead(FilePath)) return (Settings)new XmlSerializer(typeof(Settings)).Deserialize(s); } catch { return new Settings(); } }
    public void Save() { string tmp=FilePath+".tmp"; using(var s=File.Create(tmp)) new XmlSerializer(typeof(Settings)).Serialize(s,this); if(File.Exists(FilePath)) File.Replace(tmp,FilePath,null); else File.Move(tmp,FilePath); }
    public string Hotkey { get { return ((Modifiers&2)!=0?"Ctrl + ":"")+((Modifiers&1)!=0?"Alt + ":"")+((Modifiers&4)!=0?"Shift + ":"")+((Keys)Key).ToString(); } }
}
}
