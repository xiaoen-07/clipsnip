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
static class Program {
    [STAThread] static int Main(string[] args) {
        try { Native.SetProcessDpiAwarenessContext(new IntPtr(-4)); } catch { Native.SetProcessDPIAware(); } Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
        if(args.Length>0 && args[0]=="--self-test") { try { SelfTest.Run(Array.IndexOf(args,"--headless")<0); return 0; } catch(Exception e) { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test.txt"),e.ToString()); return 1; } }
        bool created; using(var mutex=new System.Threading.Mutex(true,"Local\\ClipSnip_8E02882E",out created)) {
            if(!created) { MessageBox.Show("ClipSnip 已在运行，可从任务栏托盘或悬浮按钮使用。","ClipSnip"); return 0; }
            var app=new SnipApp(Array.IndexOf(args,"--sidebar")>=0 || Array.IndexOf(args,"--shortcut-only")>=0);
            app.InitializeServices();
            Application.Run(app);
        } return 0;
    }
}
}
