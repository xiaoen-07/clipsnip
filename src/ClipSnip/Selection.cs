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
sealed class Selection : Form {
    readonly Bitmap screen;
    Point start,current;
    bool dragging;
    public Rectangle Selected;
    Rectangle Box { get { return Rectangle.FromLTRB(Math.Min(start.X,current.X),Math.Min(start.Y,current.Y),Math.Max(start.X,current.X),Math.Max(start.Y,current.Y)); } }
    public Selection(Bitmap background,Rectangle bounds) {
        screen=background; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true; StartPosition=FormStartPosition.Manual; Bounds=bounds; AutoScaleMode=AutoScaleMode.None; DoubleBuffered=true; Cursor=Cursors.Cross; KeyPreview=true;
        KeyDown+=(s,e)=> { if(e.KeyCode==Keys.Escape) { DialogResult=DialogResult.Cancel; Close(); } };
        MouseDown+=(s,e)=> { if(e.Button==MouseButtons.Right) { Close(); return; } if(e.Button==MouseButtons.Left) { start=current=e.Location; dragging=true; Capture=true; Invalidate(); } };
        MouseMove+=(s,e)=> { current=new Point(Math.Max(0,Math.Min(Width,e.X)),Math.Max(0,Math.Min(Height,e.Y))); if(dragging) Invalidate(); };
        MouseUp+=(s,e)=> { if(!dragging || e.Button!=MouseButtons.Left) return; Capture=false; dragging=false; if(Box.Width<3 || Box.Height<3) { Invalidate(); return; } Selected=Box; DialogResult=DialogResult.OK; Close(); };
        Shown+=(s,e)=> { Activate(); Focus(); };
    }
    protected override void OnPaint(PaintEventArgs e) {
        e.Graphics.DrawImageUnscaled(screen,0,0);
        using(var shade=new SolidBrush(Color.FromArgb(110,0,0,0))) e.Graphics.FillRectangle(shade,ClientRectangle);
        if(dragging && Box.Width>0 && Box.Height>0) {
            e.Graphics.DrawImage(screen,Box,Box,GraphicsUnit.Pixel);
            using(var p=new Pen(Color.FromArgb(91,192,255),2)) e.Graphics.DrawRectangle(p,Box);
        }
        string text=dragging?Box.Width+" × "+Box.Height+"  松开复制 · Esc 取消":"拖动框选截图 · Esc / 右键取消";
        Point pos=PointToClient(Cursor.Position); int x=Math.Max(8,Math.Min(Width-340,pos.X+18)); int y=Math.Max(8,Math.Min(Height-42,pos.Y+24));
        using(var b=new SolidBrush(Color.FromArgb(235,35,35,38))) e.Graphics.FillRectangle(b,x,y,330,32);
        using(var font=new Font("Microsoft YaHei UI",10)) TextRenderer.DrawText(e.Graphics,text,font,new Point(x+8,y+6),Color.White);
    }
}
}
