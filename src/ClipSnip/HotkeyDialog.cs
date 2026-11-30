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
sealed class HotkeyDialog : Form {
    public uint Mods; public int HotKey;
    readonly TextBox input=new TextBox(); readonly Label error=new Label();
    public Func<uint,int,string> Apply;
    public HotkeyDialog(Settings cfg) {
        Text="设置截图快捷键"; AutoScaleMode=AutoScaleMode.None; ClientSize=new Size(390,188); StartPosition=FormStartPosition.CenterScreen; FormBorderStyle=FormBorderStyle.FixedDialog; MaximizeBox=false; MinimizeBox=false; Font=new Font("Microsoft YaHei UI",10);
        Controls.Add(new Label {Text="点击下框，按下新的快捷键组合：",Left=18,Top=18,Width=350});
        input.SetBounds(18,50,350,32); input.ReadOnly=true; input.Text=cfg.Hotkey; Controls.Add(input); Mods=cfg.Modifiers; HotKey=cfg.Key;
        input.KeyDown+=(s,e)=> { e.SuppressKeyPress=true; if(e.KeyCode==Keys.ControlKey || e.KeyCode==Keys.ShiftKey || e.KeyCode==Keys.Menu || e.KeyCode==Keys.LWin || e.KeyCode==Keys.RWin) return;
            uint m=(uint)((e.Alt?1:0)|(e.Control?2:0)|(e.Shift?4:0)); if((m&3)==0) { error.Text="请包含 Ctrl 或 Alt，避免影响正常打字。"; return; }
            Mods=m; HotKey=(int)e.KeyCode; input.Text=new Settings {Modifiers=m,Key=HotKey}.Hotkey; error.Text="";
        };
        error.SetBounds(18,89,360,38); error.ForeColor=Color.Firebrick; Controls.Add(error);
        var save=new Button {Text="保存",Left=205,Top=140,Width=78}; var cancel=new Button {Text="取消",Left=290,Top=140,Width=78,DialogResult=DialogResult.Cancel}; Controls.Add(save); Controls.Add(cancel); CancelButton=cancel;
        save.Click+=(s,e)=> { string msg=Apply(Mods,HotKey); if(msg==null) { DialogResult=DialogResult.OK; Close(); } else error.Text=msg; };
        Shown+=(s,e)=>input.Focus();
        using(var g=Graphics.FromHwnd(IntPtr.Zero)) { float scale=g.DpiX/96f; if(scale>1.05f) Scale(new SizeF(scale,scale)); }
    }
}
}
