using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using System.Reflection;

[assembly: AssemblyTitle("PetRoam")]
[assembly: AssemblyProduct("PetRoam")]
[assembly: AssemblyDescription("Desktop companions with Nero and Balder")]
[assembly: AssemblyVersion("0.1.10.0")]
[assembly: AssemblyFileVersion("0.1.10.0")]

// Each cat owns its decisions, animation clock and movement profile.
class CatBehavior {
 public readonly Random Random; public int Clock,State,Until,Settle,NextReact,PauseUntil,NextPause,WalkPauseUntil,NextWalkPause,GroomPhase,NextGroomPhase,GroomPauseUntil,LastGroomClock=-100;
 public double AnimationClock; public float WalkSpeed,RunSpeed,MotionSpeed; public PointF PlayTarget;
 readonly double animationRate;
 public readonly CatGaze Gaze;
 public CatBehavior(int seed){Random=new Random(seed);Gaze=new CatGaze(seed^0x71abc);WalkSpeed=1.25f+(float)Random.NextDouble()*1.45f;RunSpeed=5+(float)Random.NextDouble()*4;animationRate=0.80+Random.NextDouble()*0.40;AnimationClock=Random.Next(200);State=PickState();Until=Duration(State);NextPause=Random.Next(125,350);NextWalkPause=Random.Next(220,520);GroomPhase=Random.Next(3);NextGroomPhase=Random.Next(80,180);}
 int PickState(){return new[]{0,1,2,2,3,4,5}[Random.Next(7)];}
 int Duration(int state){return state==2?Random.Next(450,1100):state==3?Random.Next(1000,3000):state==4?Random.Next(500,1500):state==5?Random.Next(400,1200):state==1?Random.Next(80,260):Random.Next(150,450);}
 public int Frame(int duration,int count){return ((int)AnimationClock/duration)%count;}
 public int EffectiveState {get{return Settle>0?(Settle>10&&State!=1?1:0):State;}}
 public bool Awake {get{return State!=3&&Settle==0;}}
 public void Tick(){Clock++;AnimationClock+=animationRate;}
 public bool AdvanceActivity(){if(Settle>0)Settle--;if(Clock<Until)return false;int previous=State;State=PickState();Settle=previous==1&&State!=1?18:previous>=3&&State==1?10:0;Until=Clock+Duration(State)+Settle;return true;}
 public int GroomRow(){if(LastGroomClock<0||Clock-LastGroomClock>1){GroomPhase=0;GroomPauseUntil=Clock;NextGroomPhase=Clock+Random.Next(40,70);}LastGroomClock=Clock;if(Clock>=NextGroomPhase){GroomPhase=(GroomPhase+1)%5;GroomPauseUntil=Clock+Random.Next(8,16);NextGroomPhase=Clock+Random.Next(60,100);}return Clock<GroomPauseUntil?0:new[]{7,14,7,14,15}[GroomPhase];}
 public bool WatchesDuringPlay(){if(Clock>=NextPause){PauseUntil=Clock+Random.Next(12,45);NextPause=Clock+Random.Next(150,450);}return Clock<PauseUntil;}
 public bool WalksPaused(){if(Clock>=NextWalkPause){WalkPauseUntil=Clock+Random.Next(8,22);NextWalkPause=Clock+Random.Next(220,520);}return Clock<WalkPauseUntil;}
}

static class Native {
 [StructLayout(LayoutKind.Sequential)] public struct LastInput { public uint size,time; }
 [StructLayout(LayoutKind.Sequential)] public struct IconInfo { public bool icon; public int x,y; public IntPtr mask,color; }
 [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LastInput i);
 [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h,int id,uint mod,uint key);
 [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h,int id);
 [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h,int index);
 [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr h,int index,int value);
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

static class PetNames {
 public static string Clean(string value,string fallback){if(value==null)return fallback;string name="";foreach(char c in value.Trim())if(!char.IsControl(c))name+=c;if(name.Length>24)name=name.Substring(0,24);if(name.Length>0&&char.IsHighSurrogate(name[name.Length-1]))name=name.Substring(0,name.Length-1);return name.Length==0?fallback:name;}
 public static string[] Read(string[] lines){return new[]{Clean(lines.Length>3?lines[3]:null,"Nero"),Clean(lines.Length>4?lines[4]:null,"Balder")};}
}

static class AtomicSettings {
 public static void Write(string path,string[] lines){string directory=Path.GetDirectoryName(path);Directory.CreateDirectory(directory);string temporary=Path.Combine(directory,".petroam-"+Guid.NewGuid().ToString("N")+".tmp");try{using(FileStream stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))using(StreamWriter writer=new StreamWriter(stream,new System.Text.UTF8Encoding(false))){foreach(string line in lines)writer.WriteLine(line);writer.Flush();stream.Flush(true);}if(File.Exists(path))File.Replace(temporary,path,null);else File.Move(temporary,path);}finally{if(File.Exists(temporary))File.Delete(temporary);}}
}

class PetWindow:Form {
 public bool Dragging; public float? ManualFloor; Point dragOffset; bool interactive;
 public Action DragStarted,DragFinished;
 public void AllowDrag(bool allow){if(interactive==allow)return;interactive=allow;int style=Native.GetWindowLong(Handle,-20);Native.SetWindowLong(Handle,-20,allow?style&~0x20:style|0x20);}
 public void BeginDrag(Point pointer){Dragging=true;dragOffset=new Point(pointer.X-(int)X,pointer.Y-(int)Y);Capture=true;if(DragStarted!=null)DragStarted();}
 public void DragTo(Point p){if(!Dragging)return;Rectangle area=Screen.FromPoint(p).WorkingArea;X=Math.Max(area.Left,Math.Min(area.Right-Width,p.X-dragOffset.X));Y=Math.Max(area.Top,Math.Min(area.Bottom-Height,p.Y-dragOffset.Y));ManualFloor=Y;Render();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left&&(Control.ModifierKeys&Keys.Shift)!=0)BeginDrag(Cursor.Position);}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);DragTo(Cursor.Position);}
 public void EndDrag(){if(!Dragging)return;Dragging=false;Capture=false;Trail.Clear();Behavior.MotionSpeed=0;if(DragFinished!=null)DragFinished();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(e.Button==MouseButtons.Left)EndDrag();}
 protected override void OnMouseCaptureChanged(EventArgs e){base.OnMouseCaptureChanged(e);if(!Capture)EndDrag();}
 public string DisplayName;
 public float X,Y,Depth=1,TargetDepth=1; public int Row,Frame,NextBlink,BlinkStart=-1,CellWidth=192; public bool Balder,PairScene; public string Activity="";
 public readonly CatBehavior Behavior; public readonly Queue<PointF> Trail=new Queue<PointF>();
 int drawnRow=-1,drawnFrame,fadeRow,fadeFrame; float fade=1;
 RectangleF[] poseRects;
 RectangleF[] bodyRects;
 public float TransitionProgress {get{return fade;}}
 Bitmap atlas; public PetWindow(Bitmap a,bool balder,int offset) {
  atlas=a;Balder=balder;DisplayName=balder?"Balder":"Nero";Behavior=new CatBehavior(Guid.NewGuid().GetHashCode());Text=DisplayName;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;Size=new Size(144,174);
  Rectangle w=Screen.PrimaryScreen.WorkingArea; X=w.Left+100+offset;Y=w.Bottom-Height;
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override CreateParams CreateParams {get{CreateParams p=base.CreateParams;p.ExStyle|=0x80000|0x20|0x80|0x8000000;return p;}}
 static int PoseGroup(int row){return row==2?1:row;}
 public void MatchBodySize(string[] metrics,int cat){poseRects=new RectangleF[16];bodyRects=new RectangleF[16];foreach(string line in metrics){string[] parts=line.Split(',');int row=int.Parse(parts[0]),start=1+cat*4;float x=int.Parse(parts[start]),y=int.Parse(parts[start+1]),w=int.Parse(parts[start+2]),h=int.Parse(parts[start+3]),height=int.Parse(parts[9]);float scale=height/h;poseRects[row]=new RectangleF(96-(x+w/2)*scale,196-(y+h)*scale,192*scale,208*scale);bodyRects[row]=new RectangleF(96-w*scale/2,196-height,w*scale,height);}}
 public RectangleF BodyBounds(){RectangleF r=bodyRects[Row];return new RectangleF(X+r.X*Width/192,Y+r.Y*(Height-18)/208,r.Width*Width/192,r.Height*(Height-18)/208);}
 public RectangleF RoomBodyBounds(RoomResident c){RectangleF r=bodyRects[c.Row];float ratio=1672f/941;return new RectangleF(c.X+(r.X-96)*c.Width/192,c.Y+(r.Y-196)*c.Width/192*ratio,r.Width*c.Width/192,r.Height*c.Width/192*ratio);}
 void DrawPose(Graphics g,Rectangle dest,int row,int frame,float opacity){if(poseRects!=null){RectangleF logical=poseRects[row];dest=Rectangle.Round(new RectangleF(dest.X+logical.X*dest.Width/192f,dest.Y+logical.Y*dest.Height/208f,logical.Width*dest.Width/192f,logical.Height*dest.Height/208f));}using(ImageAttributes attributes=new ImageAttributes()){ColorMatrix matrix=new ColorMatrix();matrix.Matrix33=opacity;attributes.SetColorMatrix(matrix);g.DrawImage(atlas,dest,frame*CellWidth,row*208,CellWidth,208,GraphicsUnit.Pixel,attributes);}}
 public void DrawScenePose(Graphics g,Rectangle dest,RoomResident resident){if(resident.Fade<1)DrawPose(g,dest,resident.PreviousRow,resident.PreviousFrame,1-resident.Fade);DrawPose(g,dest,resident.Row,resident.Frame,resident.Fade);}
 public void Render() {
  using(Bitmap frame=new Bitmap(Width,Height,PixelFormat.Format32bppArgb)) {
   using(Graphics g=Graphics.FromImage(frame)) {
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    int bodyHeight=Height-18;
    if(drawnRow>=0&&PoseGroup(drawnRow)!=PoseGroup(Row)){fadeRow=drawnRow;fadeFrame=drawnFrame;fade=0;}
    fade=Math.Min(1,fade+0.10f);Rectangle dest=new Rectangle(0,0,Width,bodyHeight);
    if(fade<1)DrawPose(g,dest,fadeRow,fadeFrame,1-fade);DrawPose(g,dest,Row,Frame,fade);
    drawnRow=Row;drawnFrame=Frame;
    using(Font f=new Font("Segoe UI",8)) using(Brush background=new SolidBrush(Color.FromArgb(180,25,25,30))) using(StringFormat format=new StringFormat()){format.Alignment=StringAlignment.Center;format.Trimming=StringTrimming.EllipsisCharacter;format.FormatFlags=StringFormatFlags.NoWrap;g.FillRectangle(background,0,bodyHeight,Width,17);g.DrawString(DisplayName,f,Brushes.White,new RectangleF(2,bodyHeight,Width-4,17),format);}
    if(Activity=="Sover") {g.DrawString("z z Z",SystemFonts.CaptionFont,Brushes.LightSkyBlue,90,12);}
   }
   IntPtr screen=Native.GetDC(IntPtr.Zero),dc=Native.CreateCompatibleDC(screen),hb=frame.GetHbitmap(Color.FromArgb(0)),old=Native.SelectObject(dc,hb);
   try {Point p=new Point((int)X,(int)Y),src=Point.Empty;Size size=Size;Native.Blend blend=new Native.Blend();blend.alpha=255;blend.format=1;Native.UpdateLayeredWindow(Handle,screen,ref p,ref size,dc,ref src,0,ref blend,2);}
   finally {Native.SelectObject(dc,old);Native.DeleteObject(hb);Native.DeleteDC(dc);Native.ReleaseDC(IntPtr.Zero,screen);}
  }
 }
}

class SaverWindow:Form {
 readonly Image room;
 Bitmap cachedBackdrop;
 readonly PetWindow[] pets;public readonly RoomScene Scene;
 public SaverWindow(Rectangle bounds,Image backdrop,PetWindow[] models,int[] identities){room=backdrop;pets=models;Scene=new RoomScene(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","room-scene.csv"),identities,Guid.NewGuid().GetHashCode());DoubleBuffered=true;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;BackColor=Color.FromArgb(218,202,184);StartPosition=FormStartPosition.Manual;Bounds=bounds;}
 public void Advance(bool allowFly=true){Scene.Step(allowFly);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);float scale=Math.Min(ClientSize.Width/(float)room.Width,ClientSize.Height/(float)room.Height);int width=(int)(room.Width*scale),height=(int)(room.Height*scale);Rectangle fitted=new Rectangle((ClientSize.Width-width)/2,ClientSize.Height-height,width,height);Graphics g=e.Graphics;if(cachedBackdrop==null||cachedBackdrop.Size!=ClientSize){if(cachedBackdrop!=null)cachedBackdrop.Dispose();cachedBackdrop=new Bitmap(ClientSize.Width,ClientSize.Height);using(Graphics background=Graphics.FromImage(cachedBackdrop)){background.Clear(BackColor);background.InterpolationMode=InterpolationMode.HighQualityBicubic;background.DrawImage(room,fitted);}}g.DrawImageUnscaled(cachedBackdrop,0,0);g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.SmoothingMode=SmoothingMode.AntiAlias;
  foreach(RoomDrawItem item in Scene.DepthOrder()){if(item.Kind=="cat"){RoomResident cat=item.Cat;float w=cat.Width*width,x=fitted.Left+cat.X*width,y=fitted.Top+cat.Y*height;using(Brush shadow=new SolidBrush(Color.FromArgb(cat.Jumping||cat.Hop>0?15:35,45,30,20)))g.FillEllipse(shadow,x-w*0.3f,y-w*0.025f,w*0.6f,w*0.05f);pets[cat.Identity].DrawScenePose(g,Rectangle.Round(new RectangleF(x-w/2,y-cat.Hop*height-w*196/192,w,w*208/192)),cat);}else{int i=item.ToyIndex;RoomToy toy=item.Toy;float x=fitted.Left+toy.X*width,y=fitted.Top+toy.Y*height,r=width*0.0075f;using(Brush shadow=new SolidBrush(Color.FromArgb(45,40,25,15)))g.FillEllipse(shadow,x-r,y-r*0.15f,r*2,r*0.5f);GraphicsState state=g.Save();g.TranslateTransform(x,y-r*0.55f);g.RotateTransform(toy.Angle*57.3f);if(i==0){using(Brush ball=new SolidBrush(Color.FromArgb(145,186,112)))g.FillEllipse(ball,-r,-r,r*2,r*2);using(Pen line=new Pen(Color.FromArgb(85,126,63),Math.Max(1,r*0.1f)))g.DrawArc(line,-r*0.65f,-r,r*1.1f,r*2,60,260);g.FillEllipse(Brushes.Honeydew,-r*0.45f,-r*0.55f,r*0.4f,r*0.3f);}else{using(Pen tail=new Pen(Color.LightCoral,Math.Max(1,r*0.15f)))g.DrawBezier(tail,-r,0,-r*2,r,-r*2,-r,-r*2.8f,0);g.FillEllipse(Brushes.Gray,-r*1.2f,-r*0.65f,r*2.4f,r*1.3f);g.FillEllipse(Brushes.LightPink,r*0.2f,-r,r*0.6f,r*0.8f);g.FillEllipse(Brushes.Black,r*0.8f,-r*0.2f,r*0.15f,r*0.15f);}g.Restore(state);}}
  if(Scene.Fly.Active&&Scene.Fly.X>=0&&Scene.Fly.X<=1){float radius=Math.Max(1,Math.Min(2.5f,width*0.0011f));g.FillEllipse(Brushes.Black,fitted.Left+Scene.Fly.X*width-radius,fitted.Top+Scene.Fly.Y*height-radius,radius*2,radius*2);}
 }
 protected override bool ShowWithoutActivation {get{return true;}}
 protected override void Dispose(bool disposing){if(disposing&&cachedBackdrop!=null){cachedBackdrop.Dispose();cachedBackdrop=null;}base.Dispose(disposing);}
 protected override CreateParams CreateParams {get{CreateParams p=base.CreateParams;p.ExStyle|=0x80|0x8000000;return p;}}
}

class Cats:ApplicationContext {
 static readonly string AppTitle="PetRoam v"+Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
 class Hotkeys:NativeWindow,IDisposable {
  public Action Toggle; public Hotkeys(){CreateHandle(new CreateParams());}
  protected override void WndProc(ref Message m){if(m.Msg==0x312 && Toggle!=null)Toggle();base.WndProc(ref m);}
  public void Dispose(){Native.UnregisterHotKey(Handle,1);DestroyHandle();}
 }
 NotifyIcon tray; Bitmap atlas,balderAtlas,groomAtlas; Icon icon,balderIcon; int shownIcon=-1; PetWindow[] cats; PetWindow groomScene; System.Windows.Forms.Timer timer; Hotkeys hotkeys; Random random=new Random();
 bool play,laser,paused,always,bothWereActive; int selected=0,tick,sizeIndex=1,pair=0,pairUntil=0,pairNext=1500,pairLeader=0,pairLag=12; float[] targets={200,450}; ToolStripMenuItem[] sizes;
 ToolStripMenuItem playItem,laserItem,pauseItem,alwaysItem;ToolStripMenuItem[] choices,renameItems;
 string[] petNames={"Nero","Balder"};
 bool showSaveErrors=true;
 int dragVisibleUntil;
 int contactUntil,nextContact;bool wasContact;
 bool screensaver;List<SaverWindow> saverWindows=new List<SaverWindow>();
 static readonly int[] SaverDelays={1,5,10,15,30};int saverMinutes=1,previewArmTick;bool saverPreview;uint previewInput;
 ToolStripMenuItem saverEnabledItem;ToolStripMenuItem[] saverDelayItems;
 static int ReadSaverMinutes(string value){int minutes;return int.TryParse(value,out minutes)&&Array.IndexOf(SaverDelays,minutes)>=0?minutes:1;}
 Bitmap roomBackdrop;
 string settings=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"NeroDesktop","settings.txt");
 public Cats(){
  atlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","nero.png"));
  roomBackdrop=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","room-interactive.png"));
  if(atlas.Width!=1536 || atlas.Height!=3328)throw new Exception("Nero-bildet har feil størrelse.");
  balderAtlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","balder.png"));
  if(balderAtlas.Width!=1536 || balderAtlas.Height!=3328)throw new Exception("Balder-bildet har feil størrelse.");
  try {string[] s=File.ReadAllLines(settings);selected=Math.Max(0,Math.Min(2,int.Parse(s[0])));always=bool.Parse(s[1]);if(s.Length>2)sizeIndex=Math.Max(0,Math.Min(3,int.Parse(s[2])));petNames=PetNames.Read(s);if(s.Length>5)bool.TryParse(s[5],out screensaver);if(s.Length>6)saverMinutes=ReadSaverMinutes(s[6]);}catch{}
  cats=new[]{new PetWindow(atlas,false,0),new PetWindow(balderAtlas,true,200)};
  foreach(PetWindow pet in cats){pet.DragStarted=delegate{pair=0;pairNext=tick+1500;groomScene.Hide();};pet.DragFinished=delegate{dragVisibleUntil=tick+250;};}
  string[] metrics=File.ReadAllLines(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","size.csv"));for(int i=0;i<cats.Length;i++)cats[i].MatchBodySize(metrics,i);
  groomAtlas=new Bitmap(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","grooming.png"));
  groomScene=new PetWindow(groomAtlas,false,0);groomScene.CellWidth=384;groomScene.PairScene=true;
  // A face crop fills the small notification-area slot better than the whole cat.
  icon=CreateTrayIcon(false);balderIcon=CreateTrayIcon(true);
  ContextMenuStrip menu=new ContextMenuStrip();menu.Items.Add("PetRoam").Enabled=false;choices=new ToolStripMenuItem[3];string[] names={"Nero","Balder (Balto)","Begge"};
  for(int i=0;i<3;i++){int n=i;choices[i]=new ToolStripMenuItem(names[i],null,delegate{selected=n;Save();RefreshMenu();});menu.Items.Add(choices[i]);}
  ToolStripMenuItem nameMenu=new ToolStripMenuItem("Navn på dyrene");renameItems=new ToolStripMenuItem[2];for(int i=0;i<2;i++){int n=i;renameItems[i]=new ToolStripMenuItem("",null,delegate{RenamePet(n);});nameMenu.DropDownItems.Add(renameItems[i]);}menu.Items.Add(nameMenu);
  ToolStripMenuItem sizeMenu=new ToolStripMenuItem("Størrelse på kattene");sizes=new ToolStripMenuItem[4];string[] sizeNames={"Liten","Middels","Stor","Adaptiv størrelse (3D-effekt)"};
  for(int i=0;i<4;i++){int n=i;sizes[i]=new ToolStripMenuItem(sizeNames[i],null,delegate{sizeIndex=n;ApplySize();Save();RefreshMenu();});sizeMenu.DropDownItems.Add(sizes[i]);}menu.Items.Add(sizeMenu);ApplySize();
  menu.Items.Add(new ToolStripSeparator());
  playItem=new ToolStripMenuItem("Lek med musepekeren · Ctrl+Alt+N",null,delegate{Toggle();});menu.Items.Add(playItem);
  laserItem=new ToolStripMenuItem("Bruk rød laserpeker under lek",null,delegate{laser=!laser;if(play)ApplyCursor();RefreshMenu();});menu.Items.Add(laserItem);
  alwaysItem=new ToolStripMenuItem("Vis også mens jeg bruker PC-en",null,delegate{always=!always;Save();RefreshMenu();});menu.Items.Add(alwaysItem);
  ToolStripMenuItem saverMenu=new ToolStripMenuItem("Skjermsparer");menu.Items.Add(saverMenu);
  saverEnabledItem=new ToolStripMenuItem("Aktivert",null,delegate{screensaver=!screensaver;if(!Save())screensaver=!screensaver;RefreshSaverMenu();saverPreview=false;UpdateScreensaver(false);});saverMenu.DropDownItems.Add(saverEnabledItem);
  ToolStripMenuItem delayMenu=new ToolStripMenuItem("Start etter");saverMenu.DropDownItems.Add(delayMenu);saverDelayItems=new ToolStripMenuItem[SaverDelays.Length];
  for(int i=0;i<SaverDelays.Length;i++){int minutes=SaverDelays[i];saverDelayItems[i]=new ToolStripMenuItem(minutes+" min",null,delegate{int previous=saverMinutes;saverMinutes=minutes;if(!Save())saverMinutes=previous;RefreshSaverMenu();});delayMenu.DropDownItems.Add(saverDelayItems[i]);}
  saverMenu.DropDownItems.Add("Forhåndsvis",null,delegate{PreviewSaver();});RefreshSaverMenu();
  pauseItem=new ToolStripMenuItem("Pause / skjul kattene",null,delegate{paused=!paused;if(paused){play=false;Native.Restore();}RefreshMenu();});menu.Items.Add(pauseItem);
  menu.Items.Add("Oppdateringer …",null,delegate{try{Process.Start(new ProcessStartInfo("https://github.com/tortekdata/petroam/releases"){UseShellExecute=true});}catch(Exception error){MessageBox.Show("Kunne ikke åpne nettleseren. Last ned ny versjon fra:\nhttps://github.com/tortekdata/petroam/releases\n\n"+error.Message,"PetRoam");}});
  menu.Items.Add("Om PetRoam",null,delegate{MessageBox.Show(AppTitle+"\n\nKattene kommer fram etter ett minutt uten aktivitet.\nCtrl+Alt+N starter/stopper lek.\n\nFigurene er basert på Nero og Balder.\n\nProgramvaren leveres som den er, uten garanti, og brukes på eget ansvar. Opphavspersoner og bidragsytere fraskriver seg ansvar i den grad gjeldende lov tillater det. Se LICENSE for MIT-vilkårene.","PetRoam");});
  menu.Items.Add(new ToolStripSeparator());menu.Items.Add("Avslutt",null,delegate{ExitThread();});
  tray=new NotifyIcon();tray.Icon=icon;tray.Text=AppTitle+" · Ctrl+Alt+N";tray.ContextMenuStrip=menu;tray.Visible=true;tray.DoubleClick+=delegate{Toggle();};
  hotkeys=new Hotkeys();hotkeys.Toggle=Toggle;if(!Native.RegisterHotKey(hotkeys.Handle,1,0x4000|2|1,0x4e))tray.ShowBalloonTip(5000,"Hurtigtast opptatt","Bruk høyreklikkmenyen for å starte lek.",ToolTipIcon.Info);
  RefreshMenu();timer=new System.Windows.Forms.Timer();timer.Interval=40;timer.Tick+=Step;timer.Start();
 }
 Icon CreateTrayIcon(bool balder){
  using(Bitmap b=new Bitmap(32,32)) {
   using(Graphics g=Graphics.FromImage(b)) {
    g.InterpolationMode=InterpolationMode.HighQualityBicubic;
    string trayAsset=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets",balder?"tray-balder.png":"tray-nero.png");
    if(File.Exists(trayAsset)){using(Image source=Image.FromFile(trayAsset)){g.DrawImage(source,new Rectangle(0,0,32,32));}}
    else{g.DrawImage(balder?balderAtlas:atlas,new Rectangle(0,0,32,32),balder?new Rectangle(61,30,80,80):new Rectangle(48,62,80,80),GraphicsUnit.Pixel);}
   }
   IntPtr h=b.GetHicon();try{return (Icon)Icon.FromHandle(h).Clone();}finally{Native.DestroyIcon(h);}
  }
 }
 void UpdateTrayIcon(){
  // Alternate full-size faces when both are selected instead of shrinking two faces.
  int current=selected==2?(tick/100)%2:selected;
  if(current==shownIcon)return;
  tray.Icon=current==0?icon:balderIcon;
  string tooltip=AppTitle+" · "+(selected==2?petNames[0]+" og "+petNames[1]:petNames[current]);const string shortcut=" · Ctrl+Alt+N";int max=63-shortcut.Length;if(tooltip.Length>max){tooltip=tooltip.Substring(0,max-1);if(char.IsHighSurrogate(tooltip[tooltip.Length-1]))tooltip=tooltip.Substring(0,tooltip.Length-1);tooltip+="…";}tray.Text=tooltip+shortcut;
  shownIcon=current;
 }
 static int DepthWidth(float depth){return (int)(58+158*Math.Max(0,Math.Min(1,depth)));}
 static void ResizePet(PetWindow c,int width){c.Size=new Size(width,(int)(width*208.0/192)+18);}
 void ApplySize(){foreach(PetWindow c in cats){ResizePet(c,sizeIndex==3?DepthWidth(c.Depth):new[]{96,144,216}[sizeIndex]);Rectangle w=Screen.FromPoint(new Point((int)c.X,(int)c.Y)).WorkingArea;c.X=Math.Max(w.Left,Math.Min(w.Right-c.Width,c.X));c.Y=Math.Max(w.Top,Math.Min(w.Bottom-c.Height,c.Y));}}
 string[] SettingsLines(string[] names=null){names=names??petNames;return new[]{selected.ToString(),always.ToString(),sizeIndex.ToString(),names[0],names[1],screensaver.ToString(),saverMinutes.ToString()};}
 void RefreshSaverMenu(){saverEnabledItem.Checked=screensaver;for(int i=0;i<SaverDelays.Length;i++)saverDelayItems[i].Checked=saverMinutes==SaverDelays[i];}
 void PreviewSaver(){paused=false;play=false;ApplyCursor();RefreshMenu();saverPreview=true;previewArmTick=tick+10;}
 bool SaverActive(uint idleMs,bool inputAvailable,uint lastInput,bool dragging){if(saverPreview){if(tick<=previewArmTick)previewInput=lastInput;else if(!inputAvailable||lastInput!=previewInput)saverPreview=false;}if(paused||play||dragging)saverPreview=false;return !paused&&!play&&!dragging&&(saverPreview||(screensaver&&inputAvailable&&idleMs>=(uint)saverMinutes*60000));}
 int[] RoomIdentities(Screen screen){List<int> identities=new List<int>();for(int i=0;i<cats.Length;i++)if((selected==2||selected==i)&&Screen.FromPoint(new Point((int)cats[i].X+cats[i].Width/2,(int)cats[i].Y+cats[i].Height/2)).Bounds==screen.Bounds)identities.Add(i);return identities.ToArray();}
 void UpdateScreensaver(bool active){if(!active){foreach(SaverWindow window in saverWindows)window.Dispose();saverWindows.Clear();return;}Screen[] screens=Screen.AllScreens;bool same=saverWindows.Count==screens.Length;for(int i=0;same&&i<screens.Length;i++)same=saverWindows[i].Bounds==screens[i].Bounds;if(same)return;UpdateScreensaver(false);foreach(Screen screen in screens){SaverWindow window=new SaverWindow(screen.Bounds,roomBackdrop,cats,RoomIdentities(screen));saverWindows.Add(window);window.Show();}foreach(PetWindow cat in cats)if(cat.Visible)cat.BringToFront();if(groomScene.Visible)groomScene.BringToFront();}
 bool Save(string[] names=null){try{AtomicSettings.Write(settings,SettingsLines(names));return true;}catch(Exception error){if(showSaveErrors)MessageBox.Show("Innstillingene ble ikke lagret. Forrige lagrede valg er beholdt.\n"+error.Message,"PetRoam",MessageBoxButtons.OK,MessageBoxIcon.Warning);return false;}}
 bool TryRename(int index,string value){string[] candidate=(string[])petNames.Clone();candidate[index]=PetNames.Clean(value,petNames[index]);if(!Save(candidate))return false;petNames=candidate;RefreshMenu();return true;}
 void ApplyNames(){for(int i=0;i<2;i++){cats[i].DisplayName=petNames[i];cats[i].Text=petNames[i];choices[i].Text=petNames[i].Replace("&","&&");renameItems[i].Text="Endre navn på "+petNames[i].Replace("&","&&");}groomScene.DisplayName=petNames[0]+" og "+petNames[1];}
 void RenamePet(int index){using(Form dialog=new Form()){dialog.Text="Navn på dyret";dialog.FormBorderStyle=FormBorderStyle.FixedDialog;dialog.StartPosition=FormStartPosition.CenterScreen;dialog.ClientSize=new Size(320,115);dialog.MinimizeBox=false;dialog.MaximizeBox=false;Label label=new Label();label.Text="Nytt navn:";label.SetBounds(12,12,290,20);TextBox input=new TextBox();input.Text=petNames[index];input.MaxLength=24;input.SetBounds(12,35,296,24);Button ok=new Button();ok.Text="OK";ok.DialogResult=DialogResult.OK;ok.SetBounds(142,76,78,27);Button cancel=new Button();cancel.Text="Avbryt";cancel.DialogResult=DialogResult.Cancel;cancel.SetBounds(230,76,78,27);dialog.Controls.AddRange(new Control[]{label,input,ok,cancel});dialog.AcceptButton=ok;dialog.CancelButton=cancel;if(dialog.ShowDialog()==DialogResult.OK)TryRename(index,input.Text);}}
 void RefreshMenu(){ApplyNames();for(int i=0;i<3;i++)choices[i].Checked=selected==i;for(int i=0;i<4;i++)sizes[i].Checked=sizeIndex==i;playItem.Checked=play;laserItem.Checked=laser;pauseItem.Checked=paused;alwaysItem.Checked=always;shownIcon=-1;UpdateTrayIcon();}
 void ApplyCursor(){Native.Restore();if(play&&laser){try{Native.Laser();}catch(Exception e){laser=false;MessageBox.Show(e.Message);}}}
 void Toggle(){play=!play;paused=false;ApplyCursor();RefreshMenu();}
 void MoveToward(PetWindow cat,float tx,float ty,float speed){float dx=tx-cat.X,dy=ty-cat.Y;double distance=Math.Sqrt(dx*dx+dy*dy);if(cat.Behavior.WalksPaused()){cat.Behavior.MotionSpeed*=0.55f;cat.Row=0;cat.Frame=0;return;}float desired=speed*(float)Math.Min(1,distance/65);cat.Behavior.MotionSpeed+=(desired-cat.Behavior.MotionSpeed)*0.20f;if(distance>3){float step=(float)Math.Min(Math.Max(0.12f,cat.Behavior.MotionSpeed),distance);cat.X+=(float)(dx/distance*step);cat.Y+=(float)(dy/distance*step);cat.Row=dx>=0?1:2;cat.Frame=cat.Behavior.Frame(3,8);}else{cat.Behavior.MotionSpeed*=0.6f;cat.Row=0;cat.Frame=0;}}
 void UpdateContact(bool active){if(!active||pair!=0){wasContact=false;contactUntil=0;return;}bool near=cats[0].Behavior.Awake&&cats[1].Behavior.Awake&&Math.Abs((cats[0].X+cats[0].Width/2)-(cats[1].X+cats[1].Width/2))<(cats[0].Width+cats[1].Width)*0.42f&&Math.Abs((cats[0].Y+cats[0].Height)-(cats[1].Y+cats[1].Height))<35;if(near&&!wasContact&&tick>=nextContact){nextContact=tick+random.Next(400,1000);if(random.NextDouble()<0.40){contactUntil=tick+random.Next(25,65);foreach(PetWindow cat in cats)cat.Behavior.Gaze.NextFocus=0;}}wasContact=near;}
 void LookAround(PetWindow cat){if(cat.Row!=0||cat.Frame!=0||!play&&cat.Behavior.EffectiveState>=2&&tick>=contactUntil)return;float dx=0,dy=0;bool focus=play;if(play){dx=Cursor.Position.X-(cat.X+cat.Width/2);dy=Cursor.Position.Y-(cat.Y+cat.Height*0.3f);}else{PetWindow other=cat==cats[0]?cats[1]:cats[0];focus=other.Visible&&(tick<contactUntil||cat.Behavior.Clock%200<90);if(focus){dx=(other.X+other.Width/2)-(cat.X+cat.Width/2);dy=(other.Y+other.Height*0.3f)-(cat.Y+cat.Height*0.3f);}}int row,frame;if(cat.Behavior.Gaze.Pose(cat.Behavior.Clock,dx,dy,focus,cat.Balder?1:0,out row,out frame)){cat.Row=row;cat.Frame=frame;}}
 void AvoidEntry(PetWindow cat,float oldX,float oldY){if(selected!=2||pair==1)return;PetWindow other=cat==cats[0]?cats[1]:cats[0];if(!other.Visible||!cat.BodyBounds().IntersectsWith(other.BodyBounds()))return;float nextX=cat.X,nextY=cat.Y;cat.X=oldX;cat.Y=oldY;if(cat.BodyBounds().IntersectsWith(other.BodyBounds())){cat.X=nextX;cat.Y=nextY;}else{cat.Row=0;cat.Frame=0;cat.Behavior.MotionSpeed=0;}}
 void SeparatePets(){if(selected!=2||pair==1||!cats[0].Visible||!cats[1].Visible||cats[0].Dragging||cats[1].Dragging)return;if(!cats[0].BodyBounds().IntersectsWith(cats[1].BodyBounds()))return;int moving=cats[1].Behavior.State==3&&cats[0].Behavior.State!=3?0:1;for(int attempt=0;attempt<2;attempt++){PetWindow cat=cats[moving],other=cats[1-moving];RectangleF a=cat.BodyBounds(),b=other.BodyBounds();Rectangle area=Screen.FromPoint(new Point((int)cat.X,(int)cat.Y)).WorkingArea;float centers=(a.Left+a.Width/2)-(b.Left+b.Width/2);float direction=Math.Abs(centers)<0.01?(moving==0?-1:1):centers>0?1:-1;if(attempt==1)direction=-direction;float gap=direction>0?b.Right-a.Left+8:a.Right-b.Left+8;float next=Math.Max(area.Left,Math.Min(area.Right-cat.Width,cat.X+direction*Math.Min(4,gap)));if(Math.Abs(next-cat.X)>0.01){cat.X=next;cat.Render();return;}}}
 void Step(object sender,EventArgs e){
  tick++;UpdateTrayIcon();Native.LastInput input=new Native.LastInput();input.size=(uint)Marshal.SizeOf(input);bool inputAvailable=Native.GetLastInputInfo(ref input);uint idleMs=unchecked((uint)Environment.TickCount-input.time);bool idle=inputAvailable&&idleMs>=60000;
  bool dragging=Array.Exists(cats,delegate(PetWindow c){return c.Dragging;});
  bool shift=(Control.ModifierKeys&Keys.Shift)!=0;
  UpdateScreensaver(SaverActive(idleMs,inputAvailable,input.time,dragging));
  if(saverWindows.Count>0){pair=0;groomScene.Hide();foreach(PetWindow pet in cats)pet.Hide();foreach(SaverWindow window in saverWindows){bool allowFly=!saverWindows.Exists(delegate(SaverWindow other){return other!=window&&other.Scene.Fly.Active;});window.Advance(allowFly);}return;}
  if(dragging)dragVisibleUntil=tick+250;
  bool keepVisibleForDrag=shift&&Array.Exists(cats,delegate(PetWindow cat){return cat.Visible;});
  bool showPets=always||play||idle||saverPreview||keepVisibleForDrag||tick<dragVisibleUntil;
  bool bothActive=!paused&&!play&&!dragging&&selected==2&&(always||idle||saverPreview);
  UpdateContact(bothActive);
  if(bothActive&&!bothWereActive)pairNext=tick+random.Next(1500,3000);bothWereActive=bothActive;
  if(pair!=0&&(tick>=pairUntil||!bothActive)){pair=0;pairNext=tick+random.Next(1500,4500);}
  if(bothActive&&pair==0&&tick>=contactUntil&&tick>=pairNext){bool nearby=Math.Abs(cats[0].X-cats[1].X)<450&&Math.Abs(cats[0].Y-cats[1].Y)<250;if(nearby&&cats[0].Behavior.Awake&&cats[1].Behavior.Awake&&random.NextDouble()<0.6){pair=random.Next(1,3);pairLeader=random.Next(2);pairLag=random.Next(8,21);pairUntil=tick+random.Next(100,170);}else pairNext=tick+random.Next(500,1125);}
  for(int i=0;i<2;i++) {
   PetWindow cat=cats[i];cat.AllowDrag(shift||cat.Dragging);bool visible=!paused&&showPets&&(selected==2||selected==i);
   if(cat.Dragging&&(!visible||(Control.MouseButtons&MouseButtons.Left)==0))cat.EndDrag();
   if(!visible){cat.Hide();continue;}if(!cat.Visible&&(pair!=1||!groomScene.Visible))cat.Show();
   if(cat.Dragging){cat.Render();continue;}
   float oldX=cat.X,oldY=cat.Y;
   CatBehavior behavior=cat.Behavior;behavior.Tick();
   Rectangle w=Screen.FromPoint(new Point((int)cat.X+cat.Width/2,(int)cat.Y+cat.Height/2)).WorkingArea;
   if(sizeIndex==3){if(play){Rectangle pointerArea=Screen.FromPoint(Cursor.Position).WorkingArea;cat.TargetDepth=Math.Max(0,Math.Min(1,(Cursor.Position.Y-pointerArea.Top)/(float)Math.Max(1,pointerArea.Height)));}if(pair!=0)cat.TargetDepth=cats[0].TargetDepth;cat.Depth+=(cat.TargetDepth-cat.Depth)*0.018f;ResizePet(cat,DepthWidth(cat.Depth));}
   if(tick<contactUntil&&bothActive){cat.Row=0;cat.Frame=0;behavior.Until++;cat.Activity="Hilser";}
   else if(play){Point p=Cursor.Position;Rectangle area=Screen.FromPoint(p).WorkingArea;
    if(behavior.Clock>=behavior.NextReact){behavior.PlayTarget=new PointF(Math.Max(area.Left,Math.Min(area.Right-cat.Width,p.X-cat.Width/2+(float)Math.Sin(behavior.AnimationClock*0.035)*30)),Math.Max(area.Top,Math.Min(area.Bottom-cat.Height,p.Y-cat.Height/2)));behavior.NextReact=behavior.Clock+behavior.Random.Next(3,11);}
    if(behavior.WatchesDuringPlay()){cat.Row=0;cat.Frame=0;cat.Activity="Ser på leken";behavior.MotionSpeed*=0.65f;}
    else{float dx=behavior.PlayTarget.X-cat.X,dy=behavior.PlayTarget.Y-cat.Y;if(dx*dx+dy*dy>144)MoveToward(cat,behavior.PlayTarget.X,behavior.PlayTarget.Y,behavior.RunSpeed);else{cat.Row=4;cat.Frame=behavior.Frame(4,5);}cat.Activity="Leker";}
   }else{
    float floor=sizeIndex==3?w.Top+w.Height*(saverWindows.Count>0?0.62f+0.38f*cat.Depth:0.30f+0.70f*cat.Depth)-cat.Height:saverWindows.Count>0?w.Bottom-cat.Height:cat.ManualFloor??w.Bottom-cat.Height;
    floor=Math.Max(w.Top,Math.Min(w.Bottom-cat.Height,floor));
    cat.Y+=(floor-cat.Y)*0.15f;
    bool changed=false;if(pair==0)changed=behavior.AdvanceActivity();else behavior.Until++;
    if(changed&&behavior.State==1){targets[i]=w.Left+(float)behavior.Random.NextDouble()*Math.Max(1,w.Width-cat.Width);if(sizeIndex==3)cat.TargetDepth=(float)behavior.Random.NextDouble();}
    else if(changed&&sizeIndex==3)cat.TargetDepth=cat.Depth;
    int state=behavior.EffectiveState;if((state==1 && Math.Abs(targets[i]-cat.X)>3)||(state==1&&sizeIndex==3&&Math.Abs(cat.TargetDepth-cat.Depth)>0.025f)){float coast=behavior.Settle>10?(behavior.Settle-10)/8f:1;MoveToward(cat,targets[i],floor,behavior.WalkSpeed*coast);cat.Activity="Vandrer";}
    else if(state==2){cat.Row=behavior.GroomRow();cat.Frame=cat.Row==0?0:behavior.Frame(5,cat.Row==7?6:4);cat.Activity=cat.Row==14?"Vasker hode og fjes":cat.Row==15?"Vasker kroppen":"Vasker seg";}
    else if(state>=3){cat.Row=state==3?13:state==4?11:12;cat.Frame=behavior.Frame(12,4);cat.Activity=state==3?"Sover":state==4?"Loaf":"Ligger";}
    else{cat.Row=0;cat.Frame=0;cat.Activity="Hviler";
     if(cat.NextBlink==0)cat.NextBlink=behavior.Clock+behavior.Random.Next(150,300);
     if(behavior.Clock>=cat.NextBlink){cat.BlinkStart=behavior.Clock;cat.NextBlink=behavior.Clock+behavior.Random.Next(150,300);}
     if(cat.BlinkStart>=0&&behavior.Clock-cat.BlinkStart<6)cat.Frame=new[]{1,2,3,3,4,5}[behavior.Clock-cat.BlinkStart];
    }
    if(pair!=0){
     PetWindow leader=cats[pairLeader];PointF follow=leader.Trail.Count>pairLag?leader.Trail.ToArray()[leader.Trail.Count-1-pairLag]:new PointF(leader.X,leader.Y);
     float tx=pair==1?(cats[0].X+cats[1].X)/2+(i==0?-0.325f:0.325f)*cat.Width:i==pairLeader?w.Left+w.Width*((tick/100)%2==0?0.75f:0.25f):follow.X;
     tx=Math.Max(w.Left,Math.Min(w.Right-cat.Width,tx));MoveToward(cat,tx,floor,pair==1?behavior.WalkSpeed:behavior.RunSpeed*0.65f);cat.Activity=pair==1?"Steller sammen":"Lekejakt";
     if(pair==1&&Math.Abs(cat.X-tx)<12){cat.Row=i==(tick/75)%2?7:0;cat.Frame=cat.Row==7?behavior.Frame(5,6):0;}
    }
    cat.X=Math.Max(w.Left,Math.Min(w.Right-cat.Width,cat.X));
   }
   LookAround(cat);AvoidEntry(cat,oldX,oldY);cat.Render();
   cat.Trail.Enqueue(new PointF(cat.X,cat.Y));if(cat.Trail.Count>32)cat.Trail.Dequeue();
  }
  SeparatePets();bool together=!paused&&!play&&(always||idle||saverPreview)&&selected==2&&pair==1&&Math.Abs(Math.Abs(cats[1].X-cats[0].X)-cats[0].Width*0.65f)<22&&Math.Abs(cats[1].Y-cats[0].Y)<24;
  if(together){groomScene.Size=new Size(cats[0].Width*2,cats[0].Height);groomScene.X=(cats[0].X+cats[1].X+cats[0].Width)/2-groomScene.Width/2;groomScene.Y=(cats[0].Y+cats[1].Y)/2;groomScene.Row=(tick/100)%2;groomScene.Frame=(tick/5)%4;if(!groomScene.Visible)groomScene.Show();groomScene.Render();foreach(PetWindow cat in cats)cat.Hide();}else groomScene.Hide();
 }
 public void SelfTest(){
  string result=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-result.txt");
  string loadedSettings="settings: cat="+selected+";always="+always+";size="+sizeIndex;
  try {
   timer.Stop();always=true;selected=2;
   TestAttention();
   for(int mode=0;mode<4;mode++){sizeIndex=mode;ApplySize();float x=cats[0].X,y=cats[0].Y,depthValue=cats[0].Depth,targetValue=cats[0].TargetDepth;Size originalSize=cats[0].Size;string settingsBefore=string.Join("|",SettingsLines());UpdateScreensaver(true);for(int frame=0;frame<100;frame++)foreach(SaverWindow window in saverWindows)window.Advance();UpdateScreensaver(false);if(cats[0].X!=x||cats[0].Y!=y||cats[0].Depth!=depthValue||cats[0].TargetDepth!=targetValue||cats[0].Size!=originalSize||string.Join("|",SettingsLines())!=settingsBefore)throw new Exception("Skjermspareren endret skrivebordsvalgene");}
   if(!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","tray-nero.png"))||!File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","tray-balder.png"))||icon==null||balderIcon==null||tray==null||!tray.Visible||tray.Icon==null||icon.Size.Width!=32||balderIcon.Size.Width!=32)throw new Exception("Systemikon mangler eller tray ble ikke initialisert");
   bool savedSaver=screensaver;int savedMinutes=saverMinutes;screensaver=true;saverMinutes=5;if(SaverActive(299999,true,10,false)||!SaverActive(300000,true,10,false)||SaverActive(0,true,11,false))throw new Exception("Feil skjermsparer-ventetid");screensaver=false;PreviewSaver();if(!SaverActive(0,true,12,false))throw new Exception("Forhåndsvisning startet ikke");tick=previewArmTick+1;if(!SaverActive(1000,true,12,false)||SaverActive(0,true,13,false))throw new Exception("Forhåndsvisning reagerer ikke på aktivitet");if(screensaver||saverMinutes!=5||ReadSaverMinutes("0")!=1||ReadSaverMinutes("15")!=15)throw new Exception("Skjermsparer-valg endret feil");screensaver=savedSaver;saverMinutes=savedMinutes;RefreshSaverMenu();
   UpdateScreensaver(true);if(saverWindows.Count!=Screen.AllScreens.Length||saverWindows[0].BackColor==Color.Black||!saverWindows[0].Visible)throw new Exception("Skjermsparer mangler bakgrunn");UpdateScreensaver(false);if(saverWindows.Count!=0)throw new Exception("Skjermsparer lukket ikke");screensaver=false;
   RoomScene roomTest=new RoomScene(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","room-scene.csv"),new[]{0,1},42);int differentRoom=0,jumps=0;for(int step=0;step<50000;step++){roomTest.Step();if(roomTest.Cats[0].Phase=="rest"&&roomTest.Cats[1].Phase=="rest"&&cats[0].RoomBodyBounds(roomTest.Cats[0]).IntersectsWith(cats[1].RoomBodyBounds(roomTest.Cats[1])))throw new Exception("Hvilende katter overlapper i stuen");if(roomTest.Cats[0].Phase!=roomTest.Cats[1].Phase||roomTest.Cats[0].Goal!=roomTest.Cats[1].Goal)differentRoom++;foreach(RoomResident resident in roomTest.Cats){if(resident.Jumping)jumps++;if(resident.X<0.08||resident.X>0.96||resident.Y<0.10||resident.Y>0.96||resident.Width<0.08||resident.Width>0.17)throw new Exception("Katt utenfor stuen eller feil målestokk");if(resident.Phase=="rest"&&(Math.Abs(resident.X-roomTest.Nodes[resident.Node].X)>0.001||Math.Abs(resident.Y-roomTest.Nodes[resident.Node].Y)>0.001))throw new Exception("Katt landet ikke på møbelet");}}foreach(RoomResident resident in roomTest.Cats)if(!resident.Visited.IsSupersetOf(new[]{"floor","sofa","tree"})||resident.Landings<20||resident.WalkPauses<20)throw new Exception("Møbler eller naturlige gåpauser manglet");if(differentRoom<30000||jumps<100||Array.Exists(roomTest.Toys,delegate(RoomToy toy){return toy.Hits<3;}))throw new Exception("Mangler uavhengige romaktiviteter eller leker");
   roomTest.Toys[0].Y=0.80f;roomTest.Cats[0].Y=0.86f;roomTest.Cats[1].Y=0.74f;List<RoomDrawItem> depth=roomTest.DepthOrder();int frontToy=depth.FindIndex(delegate(RoomDrawItem item){return item.Kind=="toy"&&item.ToyIndex==0;}),frontCat=depth.FindIndex(delegate(RoomDrawItem item){return item.Kind=="cat"&&item.Cat==roomTest.Cats[0];}),backCat=depth.FindIndex(delegate(RoomDrawItem item){return item.Kind=="cat"&&item.Cat==roomTest.Cats[1];});if(frontToy>=frontCat||backCat>=frontToy)throw new Exception("Legetøy og katt har feil lagrekkefølge");
   if(Environment.GetEnvironmentVariable("PETROAM_SCENE_PREVIEW")=="1"){string output=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"dist");Directory.CreateDirectory(output);using(SaverWindow preview=new SaverWindow(new Rectangle(0,0,1672,941),roomBackdrop,cats,new[]{0,1})){for(int i=0;i<2;i++){RoomResident resident=preview.Scene.Cats[i];RoomNode node=preview.Scene.Nodes[i==0?4:7];resident.X=node.X;resident.Y=node.Y;resident.Width=node.Width;resident.Row=i==0?13:11;}using(Bitmap bitmap=new Bitmap(preview.Width,preview.Height)){preview.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(output,"room-scene-preview.png"));}for(int i=0;i<2;i++){RoomResident resident=preview.Scene.Cats[i];RoomNode node=preview.Scene.Nodes[i==0?0:2];resident.X=node.X;resident.Y=node.Y;resident.Width=node.Width;resident.Row=i==0?0:13;}using(Bitmap bitmap=new Bitmap(preview.Width,preview.Height)){preview.DrawToBitmap(bitmap,new Rectangle(0,0,bitmap.Width,bitmap.Height));bitmap.Save(Path.Combine(output,"room-floor-preview.png"));}}}
   PetWindow dragged=cats[0];Rectangle dragArea=Screen.PrimaryScreen.WorkingArea;dragged.X=dragArea.Left+20;dragged.Y=dragArea.Top+20;dragged.BeginDrag(new Point((int)dragged.X+10,(int)dragged.Y+10));dragged.DragTo(new Point(dragArea.Left+110,dragArea.Top+110));if(dragged.X!=dragArea.Left+100||dragged.Y!=dragArea.Top+100)throw new Exception("Dra-offset");dragged.DragTo(new Point(dragArea.Left,dragArea.Top));if(dragged.X!=dragArea.Left||dragged.Y!=dragArea.Top)throw new Exception("Dra utenfor skjermen");dragged.EndDrag();if(dragged.Dragging||dragged.ManualFloor!=dragArea.Top)throw new Exception("Dra-slipp");sizeIndex=1;dragged.Behavior.State=0;dragged.Behavior.Until=10000;Step(null,EventArgs.Empty);if(dragged.Y!=dragArea.Top)throw new Exception("Slippsted ble glemt");dragged.ManualFloor=null;
   CatBehavior first=new CatBehavior(1301),second=new CatBehavior(6793);int different=0;
   for(int step=0;step<15000;step++){first.Tick();second.Tick();first.AdvanceActivity();second.AdvanceActivity();if(first.State!=second.State)different++;}
   if(different<4000||Math.Abs(first.AnimationClock-second.AnimationClock)<100||first.WalkSpeed==second.WalkSpeed)throw new Exception("Kattene har ikke uavhengig rytme");
   CatBehavior sleepy=new CatBehavior(42);sleepy.State=3;sleepy.Until=1200;for(int step=0;step<1000;step++){sleepy.Tick();sleepy.AdvanceActivity();if(sleepy.State!=3||sleepy.Awake)throw new Exception("Søvn ble avbrutt");}
   CatBehavior grooming=new CatBehavior(42);grooming.State=2;HashSet<int> rows=new HashSet<int>();for(int step=0;step<900;step++){grooming.Tick();rows.Add(grooming.GroomRow());}if(!rows.Contains(0)||!rows.Contains(7)||!rows.Contains(14)||!rows.Contains(15))throw new Exception("Mangler stellefase eller pause");
   for(int seed=0;seed<12;seed++){CatBehavior wash=new CatBehavior(seed);wash.Clock=2000;if(wash.GroomRow()!=7)throw new Exception("Poteslikking ble hoppet over");int previous=7;for(int step=0;step<900;step++){wash.Tick();int row=wash.GroomRow();if(row!=0&&row!=previous){if(row==14&&previous!=7)throw new Exception("Hodevask uten poteslikking først");previous=row;}}wash.Clock+=100;if(wash.GroomRow()!=7)throw new Exception("Gjenopptatt stell hoppet over poteslikking");}
   for(int size=0;size<3;size++){sizeIndex=size;ApplySize();foreach(PetWindow cat in cats){if(cat.Width!=new[]{96,144,216}[size])throw new Exception("Størrelse");}}
   sizeIndex=3;foreach(PetWindow cat in cats){cat.Depth=0;cat.TargetDepth=0;}ApplySize();int far=cats[0].Width;foreach(PetWindow cat in cats){cat.Depth=1;cat.TargetDepth=1;}ApplySize();if(far>=cats[0].Width||far!=58||cats[0].Width!=216)throw new Exception("Dybdeskalering");
   int[] counts={6,8,8,4,5,8,6,6,6,8,8,4,4,4,4,4};foreach(PetWindow cat in cats){cat.Show();for(int r=0;r<counts.Length;r++)for(int f=0;f<counts[r];f++){cat.Row=r;cat.Frame=f;cat.Render();}}
   foreach(PetWindow cat in cats){cat.Row=0;cat.Frame=0;cat.Render();cat.Row=13;cat.Render();if(cat.TransitionProgress<=0||cat.TransitionProgress>=1)throw new Exception("Brå overgang mellom positurer");for(int step=0;step<12;step++)cat.Render();if(cat.TransitionProgress!=1)throw new Exception("Uferdig overgang");}
   groomScene.Show();for(int r=0;r<2;r++)for(int f=0;f<4;f++){groomScene.Row=r;groomScene.Frame=f;groomScene.Render();}groomScene.Hide();
   for(int i=0;i<100;i++)Step(null,EventArgs.Empty);
   pair=1;pairUntil=tick+250;for(int i=0;i<100;i++)Step(null,EventArgs.Empty);if(pair!=1)throw new Exception("Stell sammen");
   pair=2;pairUntil=tick+250;pairNext=tick+500;for(int i=0;i<100;i++)Step(null,EventArgs.Empty);if(pair!=2)throw new Exception("Lekejakt");
   Toggle();if(!play)throw new Exception("Start lek");for(int i=0;i<100;i++)Step(null,EventArgs.Empty);Toggle();if(play)throw new Exception("Stopp lek");
   paused=true;Step(null,EventArgs.Empty);foreach(PetWindow cat in cats)if(cat.Visible)throw new Exception("Pause");
   pair=0;Rectangle spacingArea=Screen.PrimaryScreen.WorkingArea;foreach(PetWindow cat in cats){cat.Show();cat.Row=13;cat.X=spacingArea.Right-cat.Width;cat.Y=spacingArea.Bottom-cat.Height;cat.Behavior.State=0;}cats[0].Behavior.State=3;float sleepingX=cats[0].X;for(int step=0;step<150;step++)SeparatePets();if(cats[0].BodyBounds().IntersectsWith(cats[1].BodyBounds())||cats[0].X!=sleepingX)throw new Exception("Kattene ligger oppå hverandre på skrivebordet");
   string[] legacyNames=PetNames.Read(new[]{"2","True","1"});if(legacyNames[0]!="Nero"||legacyNames[1]!="Balder")throw new Exception("Gamle innstillinger mistet navn");
   petNames=new[]{"Milo","Luna"};RefreshMenu();if(cats[0].DisplayName!="Milo"||cats[1].DisplayName!="Luna"||groomScene.DisplayName!="Milo og Luna"||choices[0].Text!="Milo"||!tray.Text.Contains("Luna"))throw new Exception("Navneendring ble ikke vist");
   string nameFixture=Path.GetTempFileName();try{AtomicSettings.Write(nameFixture,SettingsLines());string[] restored=PetNames.Read(File.ReadAllLines(nameFixture));if(restored[0]!="Milo"||restored[1]!="Luna")throw new Exception("Navn ble ikke lagret");string previousFile=File.ReadAllText(nameFixture),previousPath=settings;bool previousErrors=showSaveErrors;try{settings=nameFixture;showSaveErrors=false;using(FileStream locked=new FileStream(nameFixture,FileMode.Open,FileAccess.Read,FileShare.Read)){if(TryRename(0,"Not saved"))throw new Exception("Mislykket lagring ble godtatt");}if(File.ReadAllText(nameFixture)!=previousFile||petNames[0]!="Milo"||cats[0].DisplayName!="Milo")throw new Exception("Mislykket lagring endret navn eller fil");}finally{settings=previousPath;showSaveErrors=previousErrors;}}finally{File.Delete(nameFixture);}
   if(PetNames.Clean("\r\n","Milo")!="Milo")throw new Exception("Tomt navn ble tillatt");petNames=new[]{new string('A',24),new string('B',24)};RefreshMenu();if(tray.Text.Length>63||!tray.Text.StartsWith(AppTitle)||!tray.Text.EndsWith("Ctrl+Alt+N"))throw new Exception("Langt navn ødela versjonsteksten");
   File.WriteAllText(result,"PASS: uavhengige rytmer over 15000 oppdateringer, uavbrutt søvn, gradvise posituroverganger, alle 93 bildefelt per katt inkludert hodevask og kroppsvask, felles stell, lekejakt, like faste størrelser, adaptiv størrelse, lek og pause. Laserendring må sjekkes manuelt.\n"+loadedSettings);
  }catch(Exception e){File.WriteAllText(result,"FAIL: "+e);throw;}
  finally{ExitThread();}
 }
 public void Preview(){always=true;RefreshMenu();}
 void TestAttention(){int row,frame;CatGaze gaze=new CatGaze(42);gaze.NextFocus=0;if(!gaze.Pose(0,-1,0,true,0,out row,out frame)||row!=10)throw new Exception("Mangler blikk mot venstre");gaze.Pose(11,-1,0,true,0,out row,out frame);if(frame!=4)throw new Exception("Hodet snudde ikke ferdig");gaze.Pose(100,1,0,true,1,out row,out frame);gaze.Pose(111,1,0,true,1,out row,out frame);if(row!=9||frame!=6||CatGaze.Toward(0,-1)!=3||CatGaze.Toward(0,1)!=4)throw new Exception("Feil blikkretning");string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"assets","room-scene.csv");RoomScene hunt=new RoomScene(path,new[]{0,1},10);foreach(RoomResident cat in hunt.Cats){cat.RestRow=11;cat.Until=10000;}hunt.Fly.NextVisit=1;hunt.Step();if(!hunt.Fly.Active)throw new Exception("Fluen kom ikke inn");int owner=hunt.Fly.Identity,turns=0,hops=0;while(hunt.Fly.Active){foreach(RoomResident cat in hunt.Cats){if(cat.Phase=="fly"&&cat.Identity!=owner)throw new Exception("Fluen vekket flere jegere");if(cat.Identity==owner&&(cat.Row==9||cat.Row==10))turns++;if(cat.Hop>0)hops++;}hunt.Step();}if(turns==0||hops==0||hunt.Fly.Identity!=-1||hunt.Fly.NextVisit-hunt.Clock<4500)throw new Exception("Fluejakten eller avreisen mangler");RoomScene asleep=new RoomScene(path,new[]{0,1},20);foreach(RoomResident cat in asleep.Cats){cat.RestRow=13;cat.Until=10000;}asleep.Fly.NextVisit=1;for(int i=0;i<200;i++){asleep.Step();if(asleep.Fly.Active||asleep.Cats.Exists(delegate(RoomResident cat){return cat.Row!=13;}))throw new Exception("Fluen eller hodeblikk forstyrret søvn");}asleep.Cats[0].RestRow=11;asleep.Fly.NextVisit=asleep.Clock+1;asleep.Step(false);if(asleep.Fly.Active)throw new Exception("Fluen startet i flere rom samtidig");int greeted=0;for(int seed=0;seed<32;seed++){RoomScene meet=new RoomScene(path,new[]{0,1},seed);for(int i=0;i<2;i++){meet.Cats[i].X=0.36f+i*0.17f;meet.Cats[i].Y=0.83f;meet.Cats[i].Until=10000;}meet.Step();if(meet.Greetings>0){greeted++;if(meet.Cats[0].Gaze.Direction!=2||meet.Cats[1].Gaze.Direction!=1)throw new Exception("Hilsningen ser feil vei");for(int step=0;step<10;step++)meet.Step();if(meet.Greetings!=1||Math.Abs(meet.Cats[0].X-0.36f)>0.001f)throw new Exception("Hilsningen gjentas eller flytter katten");}}if(greeted==0||greeted==32)throw new Exception("Møter gir aldri eller alltid hilsning");HashSet<int> delays=new HashSet<int>();for(int seed=0;seed<12;seed++)delays.Add(new RoomFly(seed).NextVisit);if(delays.Count<9)throw new Exception("Fluebesøk har fast intervall");}
 protected override void ExitThreadCore(){timer.Stop();timer.Dispose();UpdateScreensaver(false);Native.Restore();hotkeys.Dispose();tray.Visible=false;tray.Dispose();foreach(PetWindow c in cats)c.Dispose();groomScene.Dispose();groomAtlas.Dispose();icon.Dispose();balderIcon.Dispose();atlas.Dispose();balderAtlas.Dispose();roomBackdrop.Dispose();base.ExitThreadCore();}
}

static class Program {
 [STAThread] static int Main(string[] args){
  bool selfTest=args.Length==1&&args[0]=="--self-test";
  if(args.Length==2&&args[0]=="--watch"){try{Process.GetProcessById(int.Parse(args[1])).WaitForExit();}catch{}Native.Restore();return 0;}
  bool first;using(Mutex mutex=new Mutex(true,"Local\\NeroDesktop.tortekdata",out first)) {
   if(!first){if(selfTest){File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-result.txt"),"FAIL: Close the running PetRoam instance before testing.");return 2;}return 0;}
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
   Native.Restore();
   ProcessStartInfo watch=new ProcessStartInfo(Application.ExecutablePath,"--watch "+Process.GetCurrentProcess().Id);watch.UseShellExecute=false;watch.CreateNoWindow=true;Process.Start(watch);
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   try{Cats app=new Cats();if(selfTest)app.SelfTest();else{if(args.Length==1&&args[0]=="--preview")app.Preview();Application.Run(app);}}catch(Exception e){if(selfTest)File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"test-result.txt"),"FAIL: "+e);else MessageBox.Show(e.Message,"PetRoam kunne ikke starte");return 1;}finally{Native.Restore();}
  }
  return 0;
 }
}
