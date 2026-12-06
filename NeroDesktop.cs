using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Threading;

static class Native {
 [StructLayout(LayoutKind.Sequential)] public struct LastInput { public uint size,time; }
 [StructLayout(LayoutKind.Sequential)] public struct IconInfo { public bool icon; public int x,y; public IntPtr mask,color; }
 [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LastInput i);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] public static extern bool UpdateLayeredWindow(IntPtr h,IntPtr dst,ref Point p,ref Size s,IntPtr src,ref Point sp,int key,ref Blend b,int flags);
 [StructLayout(LayoutKind.Sequential,Pack=1)] public struct Blend { public byte op,flags,alpha,format; }
 [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
 [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h,IntPtr dc);
 [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
 [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc,IntPtr o);
 [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr o);
 [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
 [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
 [DllImport("user32.dll")] public static extern IntPtr CreateIconIndirect(ref IconInfo i);
 [DllImport("user32.dll")] public static extern bool SetSystemCursor(IntPtr h,uint id);
 [DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint a,uint b,IntPtr c,uint d);
 public static void Restore() { SystemParametersInfo(0x57,0,IntPtr.Zero,0); }
 public static void Laser() {
  using(Bitmap b=new Bitmap(32,32)) using(Graphics g=Graphics.FromImage(b)) using(Bitmap mask=new Bitmap(32,32,PixelFormat.Format1bppIndexed)) {
   g.SmoothingMode=SmoothingMode.AntiAlias; g.FillEllipse(Brushes.DarkRed,1,1,14,14); g.FillEllipse(Brushes.Red,3,3,10,10); g.FillEllipse(Brushes.White,6,5,3,3);
   IconInfo i=new IconInfo(); i.x=8;i.y=8;i.color=b.GetHbitmap(Color.FromArgb(0));i.mask=mask.GetHbitmap();
   try { IntPtr c=CreateIconIndirect(ref i); if(c==IntPtr.Zero || !SetSystemCursor(c,32512)) throw new Exception("Kunne ikke endre musepekeren."); }
   finally { DeleteObject(i.color);DeleteObject(i.mask); }
  }
 }
}

class PetWindow:Form {
 public float X,Y,Depth=1,TargetDepth=1; public int Row,Frame,NextBlink,BlinkStart=-1,CellWidth=192; public bool Balder,PairScene; public string Activity="";
 Bitmap atlas; public PetWindow(Bitmap a,bool balder,int offset) {
  atlas=a;Balder=balder;Text=balder?"Balder":"Nero";FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;Size=new Size(144,174);
  Rectangle w=Screen.PrimaryScreen.WorkingArea; X=w.Left+100+offset;Y=w.Bottom-Height;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{CreateParams p=base.CreateParams;p.ExStyle|=0x80000|0x20|0x80|0x8000000;return p;}}
 public void Render() {
  using(Bitmap frame=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)) {
   using(Graphics g=Graphics.FromImage(frame)) {
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    int bodyHeight=Height-18;
    g.DrawImage(atlas,new Rectangle(0,0,Width,bodyHeight),new Rectangle(Frame*CellWidth,Row*208,CellWidth,208),GraphicsUnit.Pixel);
    using(Font f=new Font("Segoe UI",8)) using(Brush background=new SolidBrush(Color.FromArgb(180,25,25,30))) { string label=PairScene?"Nero og Balder":Balder?"Balder":"Nero";SizeF s=g.MeasureString(label,f);g.FillRectangle(background,(Width-s.Width)/2,bodyHeight,s.Width,17);g.DrawString(label,f,Brushes.White,(Width-s.Width)/2,bodyHeight); }
    if(Activity=="Sover") {g.DrawString("z z Z",SystemFonts.CaptionFont,Brushes.LightSkyBlue,90,12);}
   }
   IntPtr screen=Native.GetDC(IntPtr.Zero),dc=Native.CreateCompatibleDC(screen),hb=frame.GetHbitmap(Color.FromArgb(0)),old=Native.SelectObject(dc,hb);
   try {Point p=new Point((int)X,(int)Y),src=Point.Empty;Size size=Size;Native.Blend blend=new Native.Blend();blend.alpha=255;blend.format=1;Native.UpdateLayeredWindow(Handle,screen,ref p,ref size,dc,ref src,0,ref blend,2);}
   finally {Native.SelectObject(dc,old);Native.DeleteObject(hb);Native.DeleteDC(dc);Native.ReleaseDC(IntPtr.Zero,screen);}
  }
 }
}

class Cats:ApplicationContext {
 class Hotkeys:NativeWindow,IDisposable {
  public Action Toggle; public Hotkeys(){CreateHandle(new CreateParams());}
  protected override void WndProc(ref Message m){if(m.Msg==0x312 && Toggle!=null)Toggle();base.WndProc(ref m);}
  public void Dispose(){Native.UnregisterHotKey(Handle,1);DestroyHandle();}
 }
 NotifyIcon tray; Bitmap atlas,balderAtlas,groomAtlas; Icon icon,balderIcon; int shownIcon=-1; PetWindow[] cats; PetWindow groomScene; System.Windows.Forms.Timer timer; Hotkeys hotkeys; Random random=new Random();
 bool play,laser,paused,always; int selected=0,tick,sizeIndex=1,pair=0,pairUntil=0,pairNext=450; int[] states={0,0},until={0,0}; float[] targets={200,450}; ToolStripMenuItem[] sizes;
 ToolStripMenuItem playItem,laserItem,pauseItem,alwaysItem;ToolStripMenuItem[] choices;
 string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeroDesktop","settings.txt");
 public Cats(){
  atlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","nero.png"));
  if(atlas.Width!=1536 || atlas.Height!=2912)throw new Exception("Nero-bildet har feil størrelse.");
  balderAtlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","balder.png"));
  if(balderAtlas.Width!=1536 || balderAtlas.Height!=2912)throw new Exception("Balder-bildet har feil størrelse.");
  try {string[] s=File.ReadAllLines(settings);selected=Math.Max(0,Math.Min(2,int.Parse(s[0])));always=bool.Parse(s[1]);if(s.Length>2)sizeIndex=Math.Max(0,Math.Min(3,int.Parse(s[2])));}catch{}
  cats=new[]{new PetWindow(atlas,false,0),new PetWindow(balderAtlas,true,200)};
  groomAtlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","grooming.png"));
  groomScene=new PetWindow(groomAtlas,false,0);groomScene.CellWidth=384;groomScene.PairScene=true;
  // A face crop fills the small notification-area slot better than the whole cat.
  icon=CreateTrayIcon(false);balderIcon=CreateTrayIcon(true);
  ContextMenuStrip menu=new ContextMenuStrip();menu.Items.Add("Nero og Balder").Enabled=false;choices=new ToolStripMenuItem[3];string[] names={"Nero","Balder (Balto)","Begge"};
  for(int i=0;i<3;i++){int n=i;choices[i]=new ToolStripMenuItem(names[i],null,delegate{selected=n;Save();RefreshMenu();});menu.Items.Add(choices[i]);}
  ToolStripMenuItem sizeMenu=new ToolStripMenuItem("Størrelse på kattene");sizes=new ToolStripMenuItem[4];string[] sizeNames={"Liten","Middels","Stor","Adaptiv størrelse (3D-effekt)"};
  for(int i=0;i<4;i++){int n=i;sizes[i]=new ToolStripMenuItem(sizeNames[i],null,delegate{sizeIndex=n;ApplySize();Save();RefreshMenu();});sizeMenu.DropDownItems.Add(sizes[i]);}menu.Items.Add(sizeMenu);ApplySize();
  menu.Items.Add(new ToolStripSeparator());
  playItem=new ToolStripMenuItem("Lek med musepekeren · Ctrl+Alt+N",null,delegate{Toggle();});menu.Items.Add(playItem);
  laserItem=new ToolStripMenuItem("Bruk rød laserpeker under lek",null,delegate{laser=!laser;if(play)ApplyCursor();RefreshMenu();});menu.Items.Add(laserItem);
  alwaysItem=new ToolStripMenuItem("Vis også mens jeg bruker PC-en",null,delegate{always=!always;Save();RefreshMenu();});menu.Items.Add(alwaysItem);
  pauseItem=new ToolStripMenuItem("Pause / skjul kattene",null,delegate{paused=!paused;if(paused){play=false;Native.Restore();}RefreshMenu();});menu.Items.Add(pauseItem);
  menu.Items.Add("Om kattene",null,delegate{MessageBox.Show("Kattene kommer fram etter ett minutt uten aktivitet.\nCtrl+Alt+N starter/stopper lek.\n\nNero og Balder har hver sin figur. Balder er laget med bildene hans som referanse.\n\nAvslutt her for å lukke appen og gjenopprette musepekeren.","Nero og Balder");});
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Avslutt",null,delegate{ExitThread();});
  tray=new NotifyIcon();tray.Icon=icon;tray.Text="Nero og Balder · Ctrl+Alt+N";tray.ContextMenuStrip=menu;tray.Visible=true;tray.DoubleClick+=delegate{Toggle();};
  hotkeys=new Hotkeys();hotkeys.Toggle=Toggle;if(!Native.RegisterHotKey(hotkeys.Handle,1,0x4000|2|1,0x4e))tray.ShowBalloonTip(5000,"Hurtigtast opptatt","Bruk høyreklikkmenyen for å starte lek.",ToolTipIcon.Info);
  RefreshMenu();timer=new System.Windows.Forms.Timer();timer.Interval=40;timer.Tick+=Step;timer.Start();
 }
 Icon CreateTrayIcon(bool balder){
  using(Bitmap b=new Bitmap(32,32)) {
   using(Graphics g=Graphics.FromImage(b)) {
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    g.DrawImage(balder?balderAtlas:atlas,new Rectangle(0,0,32,32),balder?new Rectangle(61,30,80,80):new Rectangle(48,62,80,80),GraphicsUnit.Pixel);
   }
   IntPtr h=b.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{Native.DestroyIcon(h);}
  }
 }
 void UpdateTrayIcon(){
  // Alternate full-size faces when both are selected instead of shrinking two faces.
  int current=selected==2?(tick/100)%2:selected;
  if(current==shownIcon)return;
  tray.Icon=current==0?icon:balderIcon;
  tray.Text=selected==2?"Nero og Balder · Ctrl+Alt+N":current==0?"Nero · Ctrl+Alt+N":"Balder (Balto) · Ctrl+Alt+N";
  shownIcon=current;
 }
 static int DepthWidth(float depth){return (int)(58+158*Math.Max(0,Math.Min(1,depth)));}
 static void ResizePet(PetWindow c,int width){c.Size=new Size(width,(int)(width*208.0/192)+18);}
 void ApplySize(){foreach(PetWindow c in cats){ResizePet(c,sizeIndex==3?DepthWidth(c.Depth):new[]{96,144,216}[sizeIndex]);Rectangle w=Screen.FromPoint(new Point((int)c.X,(int)c.Y)).WorkingArea;c.X=Math.Max(w.Left,Math.Min(w.Right-c.Width,c.X));c.Y=Math.Max(w.Top,Math.Min(w.Bottom-c.Height,c.Y));}}
 void Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(settings));File.WriteAllLines(settings,new[]{selected.ToString(),always.ToString(),sizeIndex.ToString()});}catch{}}
 void RefreshMenu(){for(int i=0;i<3;i++)choices[i].Checked=selected==i;for(int i=0;i<4;i++)sizes[i].Checked=sizeIndex==i;playItem.Checked=play;laserItem.Checked=laser;pauseItem.Checked=paused;alwaysItem.Checked=always;shownIcon=-1;UpdateTrayIcon();}
 void ApplyCursor(){Native.Restore();if(play&&laser){try{Native.Laser();}catch(Exception e){laser=false;MessageBox.Show(e.Message);}}}
 void Toggle(){play=!play;paused=false;ApplyCursor();RefreshMenu();}
 void MoveToward(PetWindow cat,float tx,float ty,float speed){float dx=tx-cat.X,dy=ty-cat.Y;double distance=Math.Sqrt(dx*dx+dy*dy);if(distance>3){float step=(float)Math.Min(speed,distance);cat.X+=(float)(dx/distance*step);cat.Y+=(float)(dy/distance*step);cat.Row=dx>=0?1:2;cat.Frame=(tick/3)%8;}else{cat.Row=0;cat.Frame=0;}}
 void Step(object sender,EventArgs e){
  tick++;UpdateTrayIcon();Native.LastInput input=new Native.LastInput();input.size=(uint)Marshal.SizeOf(input);bool idle=Native.GetLastInputInfo(ref input)&&unchecked((uint)Environment.TickCount-input.time)>=60000;
  if(!paused&&!play&&selected==2&&(always||idle)&&tick>=pairNext){pair=random.Next(1,3);pairUntil=tick+220;pairNext=tick+random.Next(600,1000);}
  if(tick>=pairUntil||play||selected!=2)pair=0;
  for(int i=0;i<2;i++) {
   PetWindow cat=cats[i];bool visible=!paused&&(always||play||idle)&&(selected==2||selected==i);
   if(!visible){cat.Hide();continue;}if(!cat.Visible&&(pair!=1||!groomScene.Visible))cat.Show();
   Rectangle w=Screen.FromPoint(new Point((int)cat.X+cat.Width/2,(int)cat.Y+cat.Height/2)).WorkingArea;
   if(sizeIndex==3){if(play){Rectangle pointerArea=Screen.FromPoint(Cursor.Position).WorkingArea;cat.TargetDepth=Math.Max(0,Math.Min(1,(Cursor.Position.Y-pointerArea.Top)/(float)Math.Max(1,pointerArea.Height)));}if(pair!=0)cat.TargetDepth=cats[0].TargetDepth;cat.Depth+=(cat.TargetDepth-cat.Depth)*0.018f;ResizePet(cat,DepthWidth(cat.Depth));}
   if(play){Point p=Cursor.Position;Rectangle area=Screen.FromPoint(p).WorkingArea;float tx=Math.Max(area.Left,Math.Min(area.Right-cat.Width,p.X-cat.Width/2+(i==1?55:-25)));float ty=Math.Max(area.Top,Math.Min(area.Bottom-cat.Height,p.Y-cat.Height/2));
    float dx=tx-cat.X,dy=ty-cat.Y;double dist=Math.Sqrt(dx*dx+dy*dy);if(dist>12){float step=(float)Math.Min(10,dist);cat.X+=(float)(dx/dist*step);cat.Y+=(float)(dy/dist*step);cat.Row=dx>=0?1:2;cat.Frame=(tick/3)%8;cat.Activity="Leker";}else{cat.Row=4;cat.Frame=(tick/4)%5;cat.Activity="Leker";}
   }else{
    float floor=sizeIndex==3?w.Top+w.Height*(0.30f+0.70f*cat.Depth)-cat.Height:w.Bottom-cat.Height;
    cat.Y+=(floor-cat.Y)*0.15f;
    if(tick>=until[i]){states[i]=random.Next(6);until[i]=tick+random.Next(150,350);targets[i]=random.Next(w.Left,Math.Max(w.Left+1,w.Right-cat.Width));if(sizeIndex==3&&states[i]==1)cat.TargetDepth=(float)random.NextDouble();}
    int state=states[i];if((state==1 && Math.Abs(targets[i]-cat.X)>3)||(sizeIndex==3&&Math.Abs(cat.TargetDepth-cat.Depth)>0.025f)){cat.Row=targets[i]>cat.X?1:2;if(Math.Abs(targets[i]-cat.X)>3)cat.X+=targets[i]>cat.X?2:-2;cat.Frame=(tick/3)%8;cat.Activity="Vandrer";}
    else if(state==2){cat.Row=7;cat.Frame=(tick/5)%6;cat.Activity="Vasker seg";}
    else if(state>=3){cat.Row=state==3?13:state==4?11:12;cat.Frame=(tick/12)%4;cat.Activity=state==3?"Sover":state==4?"Loaf":"Ligger";}
    else{cat.Row=0;cat.Frame=0;cat.Activity="Hviler";
     if(cat.NextBlink==0)cat.NextBlink=tick+random.Next(150,300);
     if(tick>=cat.NextBlink){cat.BlinkStart=tick;cat.NextBlink=tick+random.Next(150,300);}
     if(cat.BlinkStart>=0&&tick-cat.BlinkStart<6)cat.Frame=new[]{1,2,3,3,4,5}[tick-cat.BlinkStart];
    }
    if(pair!=0){
     float tx=pair==1?w.Left+w.Width*0.5f-cat.Width+i*cat.Width*0.65f:i==0?w.Left+w.Width*((tick/80)%2==0?0.75f:0.25f):cats[0].X-cat.Width*0.65f;
     tx=Math.Max(w.Left,Math.Min(w.Right-cat.Width,tx));MoveToward(cat,tx,floor,pair==1?3:5);cat.Activity=pair==1?"Steller sammen":"Lekejakt";
     if(pair==1&&Math.Abs(cat.X-tx)<12){cat.Row=i==(tick/75)%2?7:0;cat.Frame=cat.Row==7?(tick/5)%6:0;}
    }
    cat.X=Math.Max(w.Left,Math.Min(w.Right-cat.Width,cat.X));
   }
   cat.Render();
  }
  bool together=!paused&&!play&&(always||idle)&&selected==2&&pair==1&&Math.Abs(Math.Abs(cats[1].X-cats[0].X)-cats[0].Width*0.65f)<22&&Math.Abs(cats[1].Y-cats[0].Y)<24;
  if(together){groomScene.Size=new Size(cats[0].Width*2,cats[0].Height);groomScene.X=(cats[0].X+cats[1].X+cats[0].Width)/2-groomScene.Width/2;groomScene.Y=(cats[0].Y+cats[1].Y)/2;groomScene.Row=(tick/100)%2;groomScene.Frame=(tick/5)%4;if(!groomScene.Visible)groomScene.Show();groomScene.Render();foreach(PetWindow cat in cats)cat.Hide();}else groomScene.Hide();
 }
 public void SelfTest(){
  string result=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-result.txt");
  try {
   timer.Stop();always=true;selected=2;
   for(int size=0;size<3;size++){sizeIndex=size;ApplySize();foreach(PetWindow cat in cats){if(cat.Width!=new[]{96,144,216}[size])throw new Exception("Størrelse");}}
   sizeIndex=3;foreach(PetWindow cat in cats){cat.Depth=0;cat.TargetDepth=0;}ApplySize();int far=cats[0].Width;foreach(PetWindow cat in cats){cat.Depth=1;cat.TargetDepth=1;}ApplySize();if(far>=cats[0].Width||far!=58||cats[0].Width!=216)throw new Exception("Dybdeskalering");
   int[] counts={6,8,8,4,5,8,6,6,6,8,8,4,4,4};foreach(PetWindow cat in cats){cat.Show();for(int r=0;r<counts.Length;r++)for(int f=0;f<counts[r];f++){cat.Row=r;cat.Frame=f;cat.Render();}}
   groomScene.Show();for(int r=0;r<2;r++)for(int f=0;f<4;f++){groomScene.Row=r;groomScene.Frame=f;groomScene.Render();}groomScene.Hide();
   for(int i=0;i<100;i++)Step(null,EventArgs.Empty);
   pair=1;pairUntil=tick+250;for(int i=0;i<100;i++)Step(null,EventArgs.Empty);if(pair!=1)throw new Exception("Stell sammen");
   pair=2;pairUntil=tick+250;pairNext=tick+500;for(int i=0;i<100;i++)Step(null,EventArgs.Empty);if(pair!=2)throw new Exception("Lekejakt");
   Toggle();if(!play)throw new Exception("Start lek");for(int i=0;i<100;i++)Step(null,EventArgs.Empty);Toggle();if(play)throw new Exception("Stopp lek");
   paused=true;Step(null,EventArgs.Empty);foreach(PetWindow cat in cats)if(cat.Visible)throw new Exception("Pause");
   File.WriteAllText(result,"PASS: alle 85 bildefelt per katt inkludert loaf, liggende og sovende, begge katter, tre faste størrelser, adaptiv størrelse fra 58 til 216 piksler, 100 hvileoppdateringer, 100 lekeoppdateringer, start/stopp og pause. Laserendring må sjekkes manuelt.");
  }catch(Exception e){File.WriteAllText(result,"FAIL: "+e);throw;}
  finally{ExitThread();}
 }
 public void Preview(){always=true;RefreshMenu();}
 protected override void ExitThreadCore(){timer.Stop();timer.Dispose();Native.Restore();hotkeys.Dispose();tray.Visible=false;tray.Dispose();foreach(PetWindow c in cats)c.Dispose();groomScene.Dispose();groomAtlas.Dispose();icon.Dispose();balderIcon.Dispose();atlas.Dispose();balderAtlas.Dispose();base.ExitThreadCore();}
}

static class Program {
 [STAThread] static void Main(string[] args){
  if(args.Length==2&&args[0]=="--watch"){try{Process.GetProcessById(int.Parse(args[1])).WaitForExit();}catch{}Native.Restore();return;}
  bool first;using(Mutex mutex=new Mutex(true,"Local\\NeroDesktop.tortekdata",out first)) {
   if(!first)return;
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Native.Restore();
   ProcessStartInfo watch=new ProcessStartInfo(Application.ExecutablePath,"--watch "+Process.GetCurrentProcess().Id);watch.UseShellExecute=false;watch.CreateNoWindow=true;Process.Start(watch);
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   try{Cats app=new Cats();if(args.Length==1&&args[0]=="--self-test")app.SelfTest();else{if(args.Length==1&&args[0]=="--preview")app.Preview();Application.Run(app);}}catch(Exception e){MessageBox.Show(e.Message,"Nero kunne ikke starte");}finally{Native.Restore();}
  }
 }
}
