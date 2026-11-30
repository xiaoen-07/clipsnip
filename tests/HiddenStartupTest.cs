using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

static class HiddenStartupTest {
    [STAThread] static int Main() {
        string report=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"startup-test.txt");
        try {
            Application.EnableVisualStyles();
            var assembly=Assembly.LoadFrom(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ClipSnip.exe"));
            var type=assembly.GetType("ClipSnip.SnipApp",true);
            var app=(Form)Activator.CreateInstance(type,new object[]{true});
            type.GetMethod("InitializeServices",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,null);
            int exitCode=1;
            var timer=new Timer {Interval=350};
            timer.Tick+=(sender,args)=> {
                timer.Stop();
                try {
                    string state=(string)type.GetMethod("StatusJson",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,null);
                    if(app.Visible) throw new Exception("Shortcut-only startup displayed a floating window.");
                    if(!state.Contains("\"registered\":true")) throw new Exception("Hidden startup did not register its test shortcut: "+state);
                    File.WriteAllText(report,"PASS: hidden startup registered a global shortcut without showing the toolbar.\n");
                    exitCode=0;
                } catch(Exception e) { File.WriteAllText(report,e.ToString()); }
                finally { app.Close(); timer.Dispose(); }
            };
            timer.Start(); Application.Run(app); return exitCode;
        } catch(Exception e) { File.WriteAllText(report,e.ToString()); return 1; }
    }
}
