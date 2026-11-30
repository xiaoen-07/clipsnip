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
sealed class SnipApp : Form {
    Settings cfg=Settings.Load();
    readonly Button shot=new Button(), menuButton=new Button();
    readonly Label grip=new Label();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Timer follow=new Timer();
    ImageTransfer clipboard;
    bool busy, registered, dragging, initialized;
    string lastResult="ready";
    int hotkeyId=1; Point dragCursor,dragOrigin;
    IntPtr target=IntPtr.Zero;
    readonly ToolTip tip=new ToolTip();
    protected override bool ShowWithoutActivation { get { return true; } }
    protected override void SetVisibleCore(bool value) { base.SetVisibleCore(value && (cfg==null || !cfg.Sidebar)); }
    protected override CreateParams CreateParams { get { var p=base.CreateParams; p.ExStyle|=0x08000080; return p; } }
    public SnipApp(bool sidebar) {
        if(sidebar) { cfg.Sidebar=true; SaveSettings(); }
        Text="ClipSnip 截图助手"; AutoScaleMode=AutoScaleMode.None; FormBorderStyle=FormBorderStyle.None; ShowInTaskbar=false; TopMost=true; ClientSize=new Size(134,34); BackColor=Color.FromArgb(48,48,50); StartPosition=FormStartPosition.Manual;
        Font=new Font("Microsoft YaHei UI",9);
        grip.Text="⠿"; grip.TextAlign=ContentAlignment.MiddleCenter; grip.SetBounds(0,0,20,34); grip.ForeColor=Color.Silver; grip.Cursor=Cursors.SizeAll; Controls.Add(grip);
        grip.MouseDown+=(s,e)=> { if(e.Button!=MouseButtons.Left) return; dragging=true; dragCursor=Cursor.Position; dragOrigin=Location; grip.Capture=true; };
        grip.MouseMove+=(s,e)=> { if(dragging) Location=new Point(dragOrigin.X+Cursor.Position.X-dragCursor.X,dragOrigin.Y+Cursor.Position.Y-dragCursor.Y); };
        grip.MouseUp+=(s,e)=> { if(!dragging) return; dragging=false; grip.Capture=false; StorePosition(); };
        shot.Text="截图"; shot.SetBounds(20,0,79,34); menuButton.Text="▾"; menuButton.SetBounds(99,0,35,34);
        foreach(var b in new[]{shot,menuButton}) { b.FlatStyle=FlatStyle.Flat; b.FlatAppearance.BorderSize=0; b.BackColor=BackColor; b.ForeColor=Color.WhiteSmoke; b.TabStop=false; Controls.Add(b); }
        shot.Click+=(s,e)=>CaptureRegion(); menuButton.Click+=(s,e)=>menu.Show(this,new Point(0,Height));
        menu.Items.Add("框选截图",null,(s,e)=>CaptureRegion());
        menu.Items.Add("修改快捷键…",null,(s,e)=>ChangeHotkey());
        menu.Items.Add("恢复悬浮按钮",null,(s,e)=> { cfg.Sidebar=false; SaveSettings(); SyncVisibility(); });
        var attach=new ToolStripMenuItem("跟随 Codex / ChatGPT 窗口") {Checked=cfg.Follow,CheckOnClick=true};
        attach.Click+=(s,e)=> { cfg.Follow=attach.Checked; SaveSettings(); }; menu.Items.Add(attach);
        menu.Items.Add("重置按钮位置",null,(s,e)=> { cfg.OffsetX=230; cfg.OffsetY=70; cfg.X=cfg.Y=-1; PlaceButton(); SaveSettings(); });
        menu.Items.Add("自动对齐输入框",null,async (s,e)=>await AlignToComposer());
        menu.Items.Add("使用说明",null,(s,e)=>MessageBox.Show("按 "+cfg.Hotkey+" 或点击截图，拖动框选，松开复制。\nEsc / 右键取消，取消时保留原剪贴板。\n\n聊天输入框：Ctrl+V 粘贴图片。\n资源管理器文件夹：Ctrl+V 创建 PNG 文件。\n截图仅保留在内存，不写入临时目录。\n\n拖动左侧点阵可调整按钮位置。\n在下拉菜单中修改快捷键。\n退出工具会释放其仍持有的截图，请先粘贴。","ClipSnip"));
        menu.Items.Add(new ToolStripSeparator()); menu.Items.Add("退出",null,(s,e)=>Close());
        tray.Icon=SystemIcons.Application; tray.Text="ClipSnip 截图助手"; tray.ContextMenuStrip=menu; tray.Visible=true; tray.DoubleClick+=(s,e)=>CaptureRegion();
        follow.Interval=180; follow.Tick+=(s,e)=>SyncVisibility(); follow.Start();
        using(var g=Graphics.FromHwnd(IntPtr.Zero)) { float scale=g.DpiX/96f; if(scale>1.05f) Scale(new SizeF(scale,scale)); }
        Shown+=async (s,e)=> { if(!cfg.Sidebar && cfg.X==-1 && cfg.Y==-1) await AlignToComposer(); };
        FormClosed+=(s,e)=> { Native.UnregisterHotKey(Handle,hotkeyId); follow.Dispose(); tray.Visible=false; tray.Dispose(); tip.Dispose(); if(clipboard!=null && Native.OleIsCurrentClipboard(clipboard)==0) Native.OleSetClipboard(null); };
    }
    internal void InitializeServices() {
        if(initialized) return;
        initialized=true;
        registered=Native.RegisterHotKey(Handle,hotkeyId,cfg.Modifiers|0x4000,(uint)cfg.Key);
        if(!registered) Notice("快捷键被占用，请从托盘菜单修改快捷键。",true);
        StartControlPipe(); PlaceButton(); UpdateTip(); SyncVisibility();
    }
    void SaveSettings() { try { cfg.Save(); } catch(Exception e) { Notice("设置保存失败："+e.Message,true); } }
    string StatusJson() { return "{\"hotkey\":\""+cfg.Hotkey+"\",\"registered\":"+(registered?"true":"false")+",\"sidebar\":"+(cfg.Sidebar?"true":"false")+",\"busy\":"+(busy?"true":"false")+",\"result\":\""+lastResult+"\"}"; }
    void StartControlPipe() {
        var thread=new System.Threading.Thread(()=> {
            var security=new PipeSecurity();
            security.AddAccessRule(new PipeAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,PipeAccessRights.FullControl,System.Security.AccessControl.AccessControlType.Allow));
            while(!IsDisposed) {
                try {
                    using(var pipe=new NamedPipeServerStream("ClipSnip_Control_v1",PipeDirection.InOut,1,PipeTransmissionMode.Byte,PipeOptions.None,4096,4096,security)) {
                        pipe.WaitForConnection();
                        using(var reader=new StreamReader(pipe,new UTF8Encoding(false),false,1024,true))
                        using(var writer=new StreamWriter(pipe,new UTF8Encoding(false),1024,true) {AutoFlush=true}) {
                            string command=reader.ReadLine();
                            var completion=new System.Threading.Tasks.TaskCompletionSource<string>();
                            BeginInvoke(new Action(async ()=> {
                                try {
                                    if(command=="capture") await CaptureRegionAsync();
                                    else if(command=="settings") ChangeHotkey();
                                    else if(command=="sidebar") { cfg.Sidebar=true; SaveSettings(); SyncVisibility(); }
                                    else if(command!="status") throw new ArgumentException("Unknown command");
                                    completion.TrySetResult(StatusJson());
                                } catch { completion.TrySetResult("{\"error\":\"Command failed\"}"); }
                            }));
                            if(completion.Task.Wait(TimeSpan.FromMinutes(3))) writer.WriteLine(completion.Task.Result);
                            else writer.WriteLine("{\"error\":\"Timed out\"}");
                        }
                    }
                } catch { if(IsDisposed) break; System.Threading.Thread.Sleep(150); }
            }
        }); thread.IsBackground=true; thread.Name="ClipSnip local control"; thread.Start();
    }
    async System.Threading.Tasks.Task AlignToComposer() {
        IntPtr window=FindTarget(); if(window==IntPtr.Zero) return;
        var anchor=await System.Threading.Tasks.Task.Run(()=> {
            try {
                var root=AutomationElement.FromHandle(window);
                var condition=new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.Button),new OrCondition(new PropertyCondition(AutomationElement.NameProperty,"更改权限"),new PropertyCondition(AutomationElement.NameProperty,"帮我批准")));
                var element=root.FindFirst(TreeScope.Descendants,condition);
                if(element!=null) return element.Current.BoundingRectangle;
            } catch { }
            return System.Windows.Rect.Empty;
        });
        if(IsDisposed || anchor.IsEmpty || busy || dragging) return;
        Native.RECT r; if(Native.GetWindowRect(window,out r)) {
            cfg.OffsetX=(int)anchor.Right-r.Left+12; cfg.OffsetY=r.Bottom-(int)anchor.Top;
            target=window; cfg.X=r.Left+cfg.OffsetX; cfg.Y=r.Bottom-cfg.OffsetY; PlaceButton(); SaveSettings();
        }
    }
    void UpdateTip() { tip.SetToolTip(shot,"框选截图  "+cfg.Hotkey); tip.SetToolTip(grip,"拖动调整位置"); tip.SetToolTip(menuButton,"快捷键及更多设置"); }
    void Notice(string msg,bool error) { tray.ShowBalloonTip(2200,"ClipSnip",msg,error?ToolTipIcon.Warning:ToolTipIcon.Info); }
    void ChangeHotkey() {
        IntPtr previous=Native.GetForegroundWindow();
        using(var d=new HotkeyDialog(cfg)) { d.Apply=(mods,key)=> {
            if(registered && mods==cfg.Modifiers && key==cfg.Key) return null;
            int next=hotkeyId==1?2:1;
            if(!Native.RegisterHotKey(Handle,next,mods|0x4000,(uint)key)) return "这个快捷键已被占用，请换一个组合。";
            Native.UnregisterHotKey(Handle,hotkeyId); hotkeyId=next; registered=true; cfg.Modifiers=mods; cfg.Key=key; SaveSettings(); UpdateTip(); return null;
        }; d.ShowDialog(); }
        if(previous!=IntPtr.Zero) Native.SetForegroundWindow(previous);
    }
    IntPtr FindTarget() {
        IntPtr found=IntPtr.Zero,foreground=Native.GetForegroundWindow();
        Native.EnumWindows((h,p)=> {
            if(!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
            uint pid; Native.GetWindowThreadProcessId(h,out pid);
            try {
                string name=System.Diagnostics.Process.GetProcessById((int)pid).ProcessName;
                if(!name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase) && !name.Equals("Codex",StringComparison.OrdinalIgnoreCase)) return true;
                Native.RECT r; Native.GetWindowRect(h,out r); if(r.Right-r.Left<400 || r.Bottom-r.Top<300) return true;
                found=h; if(h==foreground) return false;
            } catch { }
            return true;
        },IntPtr.Zero); return found;
    }
    void PlaceButton() {
        target=FindTarget(); Native.RECT r;
        if(cfg.Follow && target!=IntPtr.Zero && Native.GetWindowRect(target,out r)) {
            Location=Clamp(new Point(r.Left+cfg.OffsetX,r.Bottom-cfg.OffsetY));
        } else if(cfg.X>=0 || cfg.Y>=0) Location=Clamp(new Point(cfg.X,cfg.Y));
        else { var a=Screen.PrimaryScreen.WorkingArea; Location=new Point(a.Right-Width-32,a.Bottom-Height-32); }
    }
    void SyncVisibility() {
        if(cfg.Sidebar) { if(Visible) Hide(); return; }
        if(busy) return;
        IntPtr host=FindTarget(), foreground=Native.GetForegroundWindow();
        uint foregroundPid; Native.GetWindowThreadProcessId(foreground,out foregroundPid);
        // Our settings dialog and dropdown may take focus while being used.
        bool ownUi=foregroundPid==(uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        bool show=host!=IntPtr.Zero && Native.IsWindowVisible(host) && !Native.IsIconic(host) && (foreground==host || ownUi);
        if(!show) {
            if(menu.Visible) menu.Close();
            if(Visible) Hide();
            return;
        }
        if(!dragging && !menu.Visible) PlaceButton();
        if(!Visible) Show();
    }
    Point Clamp(Point p) { var a=Screen.FromPoint(p).WorkingArea; return new Point(Math.Max(a.Left,Math.Min(a.Right-Width,p.X)),Math.Max(a.Top,Math.Min(a.Bottom-Height,p.Y))); }
    void StorePosition() {
        cfg.X=Left; cfg.Y=Top; Native.RECT r;
        if(target!=IntPtr.Zero && Native.GetWindowRect(target,out r)) { cfg.OffsetX=Left-r.Left; cfg.OffsetY=r.Bottom-Top; } SaveSettings();
    }
    protected override void WndProc(ref Message m) { if(m.Msg==0x312 && m.WParam.ToInt32()==hotkeyId) { CaptureRegion(); return; } base.WndProc(ref m); }
    async void CaptureRegion() { await CaptureRegionAsync(); }
    async System.Threading.Tasks.Task CaptureRegionAsync() {
        if(busy) return; busy=true; lastResult="selecting"; IntPtr previous=Native.GetForegroundWindow(); Hide();
        try {
            await System.Threading.Tasks.Task.Delay(160);
            Rectangle desktop=SystemInformation.VirtualScreen;
            using(var image=new Bitmap(desktop.Width,desktop.Height,PixelFormat.Format24bppRgb)) {
                using(var g=Graphics.FromImage(image)) g.CopyFromScreen(desktop.Location,Point.Empty,desktop.Size,CopyPixelOperation.SourceCopy);
                using(var select=new Selection(image,desktop)) {
                    if(select.ShowDialog()==DialogResult.OK) {
                        using(var cropped=image.Clone(select.Selected,PixelFormat.Format24bppRgb)) {
                            var next=new ImageTransfer(cropped); int hr=-1;
                            for(int i=0;i<10;i++) { hr=Native.OleSetClipboard(next); if(hr==0) break; await System.Threading.Tasks.Task.Delay(60); }
                            Marshal.ThrowExceptionForHR(hr); clipboard=next;
                        }
                        shot.Text="已复制 ✓";
                        lastResult="copied";
                        var reset=new Timer {Interval=1600}; reset.Tick+=(s,e)=> { shot.Text="截图"; reset.Stop(); reset.Dispose(); }; reset.Start();
                    } else lastResult="cancelled";
                }
            }
        } catch(Exception e) { lastResult="error"; Notice("截图未完成："+e.Message,true); }
        finally { busy=false; if(previous!=IntPtr.Zero) Native.SetForegroundWindow(previous); SyncVisibility(); }
    }
}
}
