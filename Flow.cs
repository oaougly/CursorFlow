using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using P=System.IntPtr;

[assembly: System.Reflection.AssemblyTitle("CursorFlow")]
[assembly: System.Reflection.AssemblyProduct("CursorFlow")]

class Flow:NativeWindow {
 const string U="user32.dll", G="gdi32.dll", RunKey=@"Software\Microsoft\Windows\CurrentVersion\Run";
 [StructLayout(LayoutKind.Sequential)] struct CI {public int size,flags; public P h; public Point pt;}
 [StructLayout(LayoutKind.Sequential)] struct II {public int icon,x,y;public P mask,color;}
 [StructLayout(LayoutKind.Sequential)] struct BM {public int type,w,h,stride;public short planes,bpp;public P data;}
 [StructLayout(LayoutKind.Sequential)] struct Header {public int size,w,h;public short planes,bpp;public int compression,len,x,y,used,important;}
 [StructLayout(LayoutKind.Sequential)] struct Rect {public int l,t,r,b;}
 delegate void Hook(P hook,uint ev,P hwnd,int obj,int child,uint tid,uint time);
 [DllImport(U)] static extern bool SetProcessDpiAwarenessContext(P mode);
 [DllImport(U)] static extern P SetWinEventHook(uint first,uint last,P mod,Hook cb,uint process,uint thread,uint flags);
 [DllImport(U)] static extern bool UnhookWinEvent(P h);
 [DllImport(U)] static extern bool GetCursorInfo(ref CI c);
 [DllImport(U)] static extern bool GetIconInfo(P h,out II i);
 [DllImport(U)] static extern P LoadCursorW(P mod,P id);
 [DllImport(U)] static extern bool DrawIconEx(P dc,int x,int y,P icon,int w,int h,uint step,P brush,uint flags);
 [DllImport(G,EntryPoint="GetObjectW")] static extern int Describe(P o,int size,out BM bm);
 [DllImport(G)] static extern P CreateCompatibleDC(P dc);
 [DllImport(G)] static extern P CreateDIBSection(P dc,ref Header header,uint usage,out P bits,P section,int offset);
 [DllImport(G)] static extern P SelectObject(P dc,P obj);
 [DllImport(G)] static extern bool DeleteObject(P o);
 [DllImport(G)] static extern bool DeleteDC(P dc);
 [DllImport(G,CharSet=CharSet.Unicode,ExactSpelling=true)] static extern P CreateDCW(string driver,string device,P output,P mode);
 [DllImport(G)] static extern int GetDeviceCaps(P dc,int index);


 [DllImport(U)] static extern P GetForegroundWindow();
 [DllImport(U)] static extern P WindowFromPoint(Point pt);
 [DllImport(U)] static extern P GetAncestor(P h,int flags);
 [DllImport(U)] static extern bool GetWindowRect(P h,out Rect r);
 [DllImport(U)] static extern bool GetClientRect(P h,out Rect r);
 [DllImport(U)] static extern bool ClientToScreen(P h,ref Point pt);
 [DllImport("shcore.dll")] static extern int GetDpiForMonitor(P h,int type,out uint x,out uint y);
 [DllImport(U)] static extern P MonitorFromPoint(Point pt,int flags);
 [DllImport(U)] static extern int GetSystemMetricsForDpi(int index,uint dpi);
 [DllImport(U)] static extern uint GetDpiForWindow(P h);
 [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(P h,int attr,out Rect r,int size);
 static P Z=P.Zero;
 static readonly int[] ids={32512,32513,32514,32515,32516,32642,32643,32644,32645,32646,32648,32649,32650,32651,32671,32672};
 static readonly string[] names={"Arrow","IBeam","Wait","Crosshair","UpArrow","SizeNWSE","SizeNESW","SizeWE","SizeNS","SizeAll","No","Hand","AppStarting","Help","Pin","Person"};
 P[] handles=new P[ids.Length];
 bool[] animated=new bool[ids.Length];
 class Shape {public int w,h,x,y;public byte[] data;}
 static Shape Read(P h,uint step=0) {
  II i; if(h==Z||!GetIconInfo(h,out i))return null;
  P dc=Z,dib=Z,prev=Z,bits;
  try {
   BM b;if(i.color==Z||Describe(i.color,Marshal.SizeOf(typeof(BM)),out b)==0||b.bpp!=32||b.w<1||b.h<1||b.w>256||b.h>256)return null;
   var s=new Shape{w=b.w,h=b.h,x=i.x,y=i.y,data=new byte[b.w*b.h*4]};
   dc=CreateCompatibleDC(Z);if(dc==Z)return null;
   Header hdr=new Header{size=40,w=b.w,h=-b.h,planes=1,bpp=32};
   dib=CreateDIBSection(dc,ref hdr,0,out bits,Z,0);if(dib==Z)return null;
   prev=SelectObject(dc,dib);
   if(prev==Z||!DrawIconEx(dc,0,0,h,b.w,b.h,step,Z,3))return null;
   GdiFlush();Marshal.Copy(bits,s.data,0,s.data.Length);
   for(int k=3;k<s.data.Length;k+=4)if(s.data[k]!=0)return s;
   return null;
  }finally{if(prev!=Z)SelectObject(dc,prev);if(dib!=Z)DeleteObject(dib);if(dc!=Z)DeleteDC(dc);DeleteObject(i.mask);if(i.color!=Z)DeleteObject(i.color);}
 }
 [DllImport(U)] static extern bool SetSystemCursor(P cursor,uint id);
 [DllImport(U)] static extern P CopyImage(P cursor,uint type,int w,int h,uint flags);
 [DllImport(U)] static extern bool DestroyCursor(P cursor);
 [DllImport(U)] static extern P CreateIconIndirect(ref II info);
 [DllImport(G)] static extern P CreateBitmap(int w,int h,uint planes,uint depth,byte[] pixels);
 [DllImport(U)] static extern bool SystemParametersInfoW(uint action,uint arg,P data,uint flags);
 [DllImport(G)] static extern bool GdiFlush();
 static P Make(Shape s){
  Header hdr=new Header{size=40,w=s.w,h=-s.h,planes=1,bpp=32};
  P bits; II i=new II{x=s.x,y=s.y};
  try{
   i.color=CreateDIBSection(Z,ref hdr,0,out bits,Z,0);
   if(i.color==Z)return Z;
   Marshal.Copy(s.data,0,bits,s.data.Length);
   i.mask=CreateBitmap(s.w,s.h,1,1,new byte[((s.w+15)/16)*2*s.h]);
   return i.mask==Z?Z:CreateIconIndirect(ref i);
  }finally{if(i.color!=Z)DeleteObject(i.color);if(i.mask!=Z)DeleteObject(i.mask);}
 }
 // Interpolate vertical extent and both edges of each scanline.
 // Corresponding interior pixels carry the fill and outline along with the edges.
 class Profile {
  public Shape s;
  public int top,bottom;
  public int[] l,r;
  public Profile(Shape input){
   s=input;top=s.h;bottom=-1;l=new int[s.h];r=new int[s.h];
   for(int y=0;y<s.h;y++){
    l[y]=s.w;r[y]=-1;
    for(int x=0;x<s.w;x++)if(s.data[4*(y*s.w+x)+3]>10){
     l[y]=Math.Min(l[y],x);r[y]=x;top=Math.Min(top,y);bottom=y;
    }
   }
  }
  public int Row(double v){return top+(int)Math.Round((bottom-top)*v);}
  public int Pixel(int row,double u){return 4*(row*s.w+l[row]+(int)Math.Round((r[row]-l[row])*u));}
 }
 static int Mix(int a,int b,double t){return (int)Math.Round(a+(b-a)*t);}
 static int At(Shape a,int x,int y){return x<0||y<0||x>=a.w||y>=a.h?-1:4*(a.w*y+x);}
 static Shape Morph(Profile A,Profile B,double t,bool warp){
  Shape a=A.s,b=B.s;
  Shape s=new Shape{w=a.w,h=a.h,x=Mix(a.x,b.x,t),y=Mix(a.y,b.y,t),data=new byte[a.data.Length]};
  int top=Mix(A.top,B.top,t),bottom=Mix(A.bottom,B.bottom,t);
  for(int y=0;y<s.h;y++){
   double v=(double)(y-top)/Math.Max(1,bottom-top);
   int ra=A.Row(Math.Min(1,Math.Max(0,v))),rb=B.Row(Math.Min(1,Math.Max(0,v)));
   int left=Mix(A.l[ra],B.l[rb],t),right=Mix(A.r[ra],B.r[rb],t);
   for(int x=0;x<s.w;x++){
    int i,j,k=4*(y*s.w+x);
    if(warp){
     if(y<top||y>bottom||x<left||x>right||A.r[ra]<0||B.r[rb]<0)continue;
     double u=(double)(x-left)/Math.Max(1,right-left);
     i=A.Pixel(ra,u);j=B.Pixel(rb,u);
    }else{
     i=At(a,x+a.x-s.x,y+a.y-s.y);j=At(b,x+b.x-s.x,y+b.y-s.y);
    }
    for(int c=0;c<4;c++)s.data[k+c]=(byte)Mix(i<0?0:a.data[i+c],j<0?0:b.data[j+c],t);
   }
  }
  return s;
 }
 static bool Covers(Rect r,Rectangle m){return r.l<=m.Left+1&&r.t<=m.Top+1&&r.r>=m.Right-1&&r.b>=m.Bottom-1;}
 [DllImport(U)] static extern P GetShellWindow();
 [DllImport(U)] static extern uint GetWindowThreadProcessId(P hwnd,out uint pid);
 static bool Desktop(P h){
  P desktop=GetShellWindow();
  if(h==Z||desktop==Z)return false;
  if(h==desktop)return true;
  string cls=Class(h);
  if(cls!="WorkerW"&&cls!="Progman")return false;
  uint pid,shellPid;
  return GetWindowThreadProcessId(h,out pid)!=0&&GetWindowThreadProcessId(desktop,out shellPid)!=0&&pid==shellPid;
 }
 static bool UnsafeWindow(P h,Rectangle m){
  Rect r;if(h==Z||!GetWindowRect(h,out r))return true;
  if(!Covers(r,m)||Desktop(h))return false;
  Point p=new Point();
  if(!GetClientRect(h,out r)||!ClientToScreen(h,ref p))return true;
  r.l+=p.X;r.r+=p.X;r.t+=p.Y;r.b+=p.Y;
  if(Covers(r,m))return true;
  return DwmGetWindowAttribute(h,9,out r,16)!=0||Covers(r,m);
 }
 static bool Blocked(Point p){
  int state;
  if(SHQueryUserNotificationState(out state)!=0||state!=5)return true;
  P f=GetForegroundWindow(),w=GetAncestor(WindowFromPoint(p),2);
  return UnsafeWindow(f,Screen.FromHandle(f).Bounds)||UnsafeWindow(w,Screen.FromPoint(p).Bounds);
 }
 Timer timer=new Timer{Interval=15};
 Stopwatch age=new Stopwatch();
 NotifyIcon tray;
 Hook callback;
 P[] hooks=new P[4];
 
 
 
 Rectangle monitor;
 int last=-1;
 bool enabled=true,logging;
 static string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Flow");
 void Log(string msg){
  if(!logging)return;
  System.Threading.ThreadPool.QueueUserWorkItem(delegate(object unused){
   lock(folder)try{Directory.CreateDirectory(folder);string path=Path.Combine(folder,"Flow.log");
    if(File.Exists(path)&&new FileInfo(path).Length>2097152)File.WriteAllText(path,"");
    File.AppendAllText(path,DateTime.Now.ToString("HH:mm:ss.fff")+" "+msg+Environment.NewLine);
   }catch{}
  });
 }
 static string marker=Path.Combine(folder,"restore.pending");
 static bool Recover(){
  if(!File.Exists(marker))return true;
  if(!SystemParametersInfoW(0x57,0,Z,0))return false;
  File.Delete(marker);return true;
 }
 Process guard;
 bool Arm(){
  Directory.CreateDirectory(folder);
  if(!Recover())return false;
  int pid=Process.GetCurrentProcess().Id;
  string signal=@"Local\FlowReady"+pid;
  using(var ready=new System.Threading.EventWaitHandle(false,System.Threading.EventResetMode.ManualReset,signal)){
   guard=Process.Start(new ProcessStartInfo(Application.ExecutablePath,"--guard "+pid){UseShellExecute=false});
   if(!ready.WaitOne(4000)||guard.HasExited)return false;
  }
  File.WriteAllText(marker,pid.ToString());return true;
 }
 int slot=-1;
 P original;
 Profile source,target;
 Shape displayed;
 bool warp,inside,tahoe;
 const double MotionGain=1.125;
 const double DriftGain=1.875;
 static double Transition(double t){
  // Increase midpoint velocity without overshooting either cursor shape.
  double u=t*t*(3-2*t);
  return u+4*(MotionGain-1)*u*(1-u)*(u-.5);
 }
 // Inverse mapping around the theme hotspot, in premultiplied BGRA.
 static Shape Bend(Shape a,double amount,int kind,double tiltX=0,double tiltY=0){
  if(amount==0&&tiltX==0&&tiltY==0)return a;
  amount*=MotionGain;
  Shape b=new Shape{w=a.w,h=a.h,x=a.x,y=a.y,data=new byte[a.data.Length]};
  double xPress=.11,yPress=.11;
  switch(kind){
   case 0: case 4: xPress=.09;yPress=.14;break;
   case 1: xPress=-.10;yPress=.16;break;
   case 2: case 12: xPress=yPress=.08;break;
   case 3: case 5: case 6: case 9: xPress=yPress=.14;break;
   case 7: xPress=.16;yPress=0;break;
   case 8: xPress=0;yPress=.16;break;
   case 11: xPress=.025;yPress=.078;break;
  }
  int bottom=a.y;
  if(kind==11)for(int i=3;i<a.data.Length;i+=4)if(a.data[i]>120)bottom=i/4/a.w;
  double span=Math.Max(1,bottom-a.y);
  double angle=kind==10&&amount<0?amount*.23:0;
  double stretchX=1,stretchY=1,trailX=0,trailY=0;
  bool badge=kind==10||kind>=13;
  bool fist=kind==-1;
  if(fist){
   // Rotate the whole fist about the hotspot. Inverse sampling reverses the angle.
   angle=-(42*Math.PI/180)*tiltX/12.0;
   stretchY=1-.065*tiltY/12.0;
  }else if(tiltX!=0||tiltY!=0){
   double tx=DriftGain*tiltX/12.0,ty=DriftGain*tiltY/12.0;
   trailX=tx*(badge?.05:kind==3?.045:.073);
   if(kind==11||(kind==0&&tx>0))trailX=tx*.04;
   trailY=ty*(badge?.05:kind==3?.045:.095);
   if(badge){
    // Full-canvas badges have no spare border for outward motion.
    stretchX-=.08*Math.Abs(tx);
    stretchY-=.08*Math.Abs(ty);
   }else if(kind>=5&&kind<=8){
    double axis=kind==7?tx:kind==8?ty:(tx+(kind==5?ty:-ty))*.707;
    if(kind!=8)stretchX+=.025*Math.Abs(axis);
    if(kind!=7)stretchY+=.025*Math.Abs(axis);
    if(kind==7)trailX=tx*.050;
    if(kind==8)trailY=ty*.050;
   }else{
    // Pivot around the hotspot. A rightward sweep trails the tail left.
    double lean=kind==0?(tx-.5*ty)*.89:tx;
    angle-=lean*(kind==3?.025:kind==1?.055:.09);
    double scale=kind==3?.012:.025;
    stretchX+=scale*Math.Abs(tx);stretchY+=scale*Math.Abs(ty);
    // Top-anchored shapes have less room below the tip on upward sweeps.
    if(ty<0&&(kind==0||kind==4||kind==11)){
     stretchY=1;
     trailY=ty*(kind==11?.052:.075);
    }
   }
  }
  double cos=Math.Cos(angle),sin=Math.Sin(angle);
  for(int y=0;y<a.h;y++){
   double shift=0;
   if(kind==11){
    double finger=Math.Max(0,Math.Min(1,1-(y-a.y)/span/.47));
    shift=span*amount*(.055+.148*finger*finger);
   }
   double dy=(y-a.y)/((1-yPress*amount)*stretchY);
   double width=(1-xPress*amount)*stretchX;
   for(int x=0;x<a.w;x++){
    double dx=(x-a.x+shift)/width;
    double sx=a.x+dx*cos-dy*sin,sy=a.y+dy*cos+dx*sin;
    // Sample ahead of the sweep so the body trails in both axes.
    // Weight by distance from the fixed hotspot, not by canvas size.
    if(!fist&&(tiltX!=0||tiltY!=0)){
     double radius=Math.Sqrt(dx*dx+dy*dy);
     sx+=trailX*(badge?Math.Abs(dx):radius);
     sy+=trailY*(badge?Math.Abs(dy):radius);
    }
    int iy=(int)Math.Floor(sy);
    double fy=sy-iy;
    int ix=(int)Math.Floor(sx);
    double fx=sx-ix;
    int p=At(a,ix,iy),q=At(a,ix+1,iy),r=At(a,ix,iy+1),s=At(a,ix+1,iy+1);
    for(int k=0;k<4;k++){
     double top=(p<0?0:a.data[p+k])*(1-fx)+(q<0?0:a.data[q+k])*fx;
     double low=(r<0?0:a.data[r+k])*(1-fx)+(s<0?0:a.data[s+k])*fx;
     b.data[4*(y*a.w+x)+k]=(byte)Math.Round(top*(1-fy)+low*fy);
    }
   }
  }
  return b;
 }
 const int PressMs=75,ReleaseMs=180;
 int pressedKind=-1,cachedKind=-1;
 bool pressing,pressOnly;
 double depth,fromDepth;
 Stopwatch pressTime=new Stopwatch();
 Shape cachedShape;
 Shape[] bends=new Shape[45];
 Shape PressFrame(Shape shape,double d,bool cache,int kind){
  if(!cache)return Bend(shape,d,kind);
  if(cachedShape!=shape||cachedKind!=kind){
   if(cachedKind!=kind||cachedShape==null||cachedShape.w!=shape.w||cachedShape.h!=shape.h||
      cachedShape.x!=shape.x||cachedShape.y!=shape.y||
      !System.Linq.Enumerable.SequenceEqual(cachedShape.data,shape.data))
    Array.Clear(bends,0,bends.Length);
   cachedShape=shape;cachedKind=kind;
  }
  int i=Math.Max(-12,Math.Min(32,(int)Math.Round(d*32)));
  return bends[i+12]??(bends[i+12]=Bend(shape,i/32.0,kind));
 }
 static double Pressure(bool down,double start,double ms){
  double u=Math.Min(1,ms/(down?PressMs:ReleaseMs));
  if(down){
   u+=.55*u*(1-u);
   return start+(1-start)*u*u*(3-2*u);
  }
  if(u>=1)return 0;
  // Continue short taps, then overshoot once and settle with zero velocity.
  double rebound=Math.Sin(Math.PI*Math.Max(0,(u-.32)/.68));
  return start*(1-u)*(1-u)*(1-2.25*u)
    +(1-start)*9.5*u*Math.Pow(1-u,5)-.21*rebound*rebound;
 }
 void Stop(string reason){
  pressing=pressOnly=false;depth=fromDepth=0;pressTime.Reset();
  if(!held)timer.Stop();
  fisting=returning=settled=false;
  if(slot<0)return;
  int id=slot;slot=-1;displayed=null;
  P saved=original;original=Z;
  if(!SetSystemCursor(saved,(uint)ids[id])){
   enabled=false;
   if(!SystemParametersInfoW(0x57,0,Z,0))throw new InvalidOperationException("Cursor recovery failed");
   Log("reloaded scheme");
  }
  Log(reason);
 }
 static CI Current(){CI c=new CI{size=Marshal.SizeOf(typeof(CI))};if(!GetCursorInfo(ref c))c.flags=0;return c;}
 int Index(CI c){return c.flags==1&&c.h!=Z?Array.IndexOf(handles,c.h):-1;}
 void Refresh(){
  Stop("settings");
  using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors"))
  for(int n=0;n<ids.Length;n++){
   handles[n]=LoadCursorW(Z,new P(ids[n]));
   animated[n]=n==2||n==12||(key!=null&&Convert.ToString(key.GetValue(names[n])).EndsWith(".ani",StringComparison.OrdinalIgnoreCase));
  }
  last=Index(Current());
 }
 static bool Pair(int a,int b){return (a==0&&(b==1||b==2))||(b==0&&(a==1||a==2));}
 [DllImport(U,CharSet=CharSet.Unicode)] static extern P LoadImageW(P instance,string path,uint type,int w,int h,uint flags);
 static bool IsTahoe(int n){
  using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
   string path=key==null?"":Convert.ToString(key.GetValue(names[n]));
   return path.EndsWith(@"\macOS Tahoe - MOYASH\Working.ani",StringComparison.OrdinalIgnoreCase)||path.EndsWith(@"\macOS Tahoe - MOYASH\Busy.ani",StringComparison.OrdinalIgnoreCase);
  }
 }
 P Backup(int n,Shape b){
  if(!animated[n])return CopyImage(handles[n],2,0,0,0);
  using(var key=Registry.CurrentUser.OpenSubKey(@"Control Panel\Cursors")){
   string path=key==null?"":Convert.ToString(key.GetValue(names[n]));
   path=Environment.ExpandEnvironmentVariables(path);
   if(!path.EndsWith(".ani",StringComparison.OrdinalIgnoreCase)||!Path.IsPathRooted(path)||path.StartsWith(@"\\"))return Z;
   return LoadImageW(Z,path,2,b.w,b.h,16);
  }
 }

 [StructLayout(LayoutKind.Sequential)] struct Device {public ushort page,usage;public uint flags;public P window;}
 [StructLayout(LayoutKind.Sequential)] struct Gui {public int size,flags;public P active,focus,capture,menu,move,caret;public Rect rect;}
 [DllImport(U)] static extern bool RegisterRawInputDevices(Device[] d,uint count,uint size);
 [DllImport(U)] static extern uint GetRawInputData(P h,uint cmd,P data,ref uint size,uint header);
 [DllImport(U)] static extern short GetAsyncKeyState(int k);
 [DllImport(U)] static extern bool GetGUIThreadInfo(int thread,ref Gui g);
 [DllImport(U)] static extern int GetClassNameW(P h,[MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder s,int n);
 [DllImport(U)] static extern P SendMessageTimeoutW(P h,uint msg,P w,P l,uint flags,uint timeout,out P value);
 static string Class(P h){
  var s=new System.Text.StringBuilder(256);GetClassNameW(h,s,256);return s.ToString();
 }
 static bool Down(int key){return GetAsyncKeyState(key)<0;}
 P raw=Z,root,initial;
 Point start;
 int dx,dy,since;
 bool held,cancel,moving,caption,resize,drag,shell,grip,fisting,settled,returning,desktopPress;
 string lastProbe;
 
 static int SpanOf(Shape a){
  var p=new Profile(a);
  return Math.Max(p.bottom-p.top+1,System.Linq.Enumerable.Max(p.r)-System.Linq.Enumerable.Min(p.l)+1);
 }
 static Shape Fist(Shape a,Shape arrow){
  int span=Math.Max(1,Math.Min(Math.Min(a.w,a.h),arrow==null?a.w*5/8:SpanOf(arrow)*a.w/arrow.w));
  Shape b=new Shape{w=a.w,h=a.h,x=a.w/2,y=a.h/2,data=new byte[a.data.Length]};
  using(var r=new BinaryReader(typeof(Flow).Assembly.GetManifestResourceStream("closedhand.xcur"))){
   int offset=0;
   for(int j=0;j<4;j++){
    r.BaseStream.Position=20+j*12;int size=r.ReadInt32();offset=r.ReadInt32();
    if(size>=a.w&&size*9/16>=span)break;
   }
   r.BaseStream.Position=offset+16;
   int w=r.ReadInt32(),h=r.ReadInt32(),hx=r.ReadInt32(),hy=r.ReadInt32();r.ReadInt32();
   byte[] pixels=r.ReadBytes(w*h*4);
   double ratio=(double)SpanOf(new Shape{w=w,h=h,data=pixels})/span;
   for(int y=0;y<a.h;y++)for(int x=0;x<a.w;x++){
    double u=(x-b.x+.5)*ratio+hx-.5,v=(y-b.y+.5)*ratio+hy-.5;
    if(u<0||v<0||u>=w-1||v>=h-1)continue;
    int i=((int)v*w+(int)u)*4;u-=(int)u;v-=(int)v;
    for(int k=0;k<4;k++,i++)b.data[(y*a.w+x)*4+k]=(byte)Mix(Mix(pixels[i],pixels[i+4],u),Mix(pixels[i+w*4],pixels[i+w*4+4],u),v);
   }
  }
  return b;
 }
 void Begin(CI c){
  if(held||!enabled)return;
  held=true;cancel=moving=caption=resize=drag=shell=false;
  pressedKind=Index(c);
  start=c.pt;initial=c.h;since=Environment.TickCount;timer.Start();
  P child=WindowFromPoint(start);root=GetAncestor(child,2);
  uint dpi,dyDpi;
  if(GetDpiForMonitor(MonitorFromPoint(start,2),0,out dpi,out dyDpi)!=0)dpi=96;
  dx=Math.Max(1,GetSystemMetricsForDpi(68,dpi));dy=Math.Max(1,GetSystemMetricsForDpi(69,dpi));
  string name=Class(root),sub=Class(child);
  shell=(name=="CabinetWClass"||name=="Progman"||name=="WorkerW")&&(sub=="DirectUIHWND"||sub=="SysListView32"||sub=="SHELLDLL_DefView");
  desktopPress=shell&&Desktop(root);lastProbe=null;
  P hit;
  SendMessageTimeoutW(root,0x84,Z,new P((start.X&65535)|(start.Y<<16)),2,12,out hit);
  caption=hit.ToInt64()==2;resize=hit.ToInt64()>=10&&hit.ToInt64()<=17;
  Log("down "+name+" "+sub+" hit="+hit+" dpi="+dpi);
 }
 void End(string why){
  if(held&&!cancel)Log(why);
  cancel=true;grip=false;
 }
 bool Beyond(Point p){
  return Math.Abs(p.X-start.X)>=dx||Math.Abs(p.Y-start.Y)>=dy;
 }
 void Detect(CI c,int next){
  if(!held)return;
  if(!Down(1)){End("up");held=false;return;}
  if(cancel)return;
  if(Down(27)||Down(2)){End("cancel");return;}
  if(resize||(!grip&&!Beyond(c.pt)))return;
  Gui g=new Gui{size=Marshal.SizeOf(typeof(Gui))};
  GetGUIThreadInfo(0,ref g);
  string cls=Class(g.capture);
  bool ole=cls=="CLIPBRDWNDCLASS"||cls.Contains("DragDrop");
  if(logging&&desktopPress){
   string probe="desktop threshold capture="+cls+" slot="+next+" ole="+ole+" drag="+drag+" changed="+(initial!=c.h);
   if(probe!=lastProbe){Log(probe);lastProbe=probe;}
  }
  if(grip){
   if(!moving&&!caption&&!drag&&!ole&&(c.h==initial||(g.capture==Z&&next>=0)))End("feedback ended");
   return;
  }
  if(!(ole||drag||moving||(caption&&unchecked(Environment.TickCount-since)>=110)||(shell&&c.h!=initial&&next<0)))return;
  if(Blocked(c.pt)){End("screen");return;}
  grip=true;Log("drag capture="+cls+" slot="+next);
 }
 // Damped spring driven by sampled screen velocity. Raw reports only wake it.
 class Drift {
  public const int FistPrecision=4;
  public Point previous,tilt;
  double x,y,vx,vy;
  bool wasFist;
  public bool Resting {get{return tilt.IsEmpty&&Math.Abs(vx)+Math.Abs(vy)<1.5;}}
  public void Step(Point point,double seconds,bool fist=false){
   double dx=point.X-previous.X,dy=point.Y-previous.Y;
   previous=point;
   double distance=Math.Sqrt(dx*dx+dy*dy);
   double strength=distance==0?0:Math.Min(1,Math.Max(0,(distance/seconds-160)/1250))/distance;
   // Closed-form response for irregular timer intervals.
   if(fist!=wasFist){vx=vy=0;wasFist=fist;}
   if(fist){
    // Overdamped: the two decay rates multiply to half the normal stiffness.
    double slow=Math.Exp(-17*seconds),fast=Math.Exp(-FistFast*seconds);
    Swing(ref x,ref vx,dx*strength,slow,fast);
    Swing(ref y,ref vy,dy*strength,slow,fast);
   }else{
    double decay=Math.Exp(-23*seconds),c=decay*Math.Cos(35*seconds),s=decay*Math.Sin(35*seconds)/35;
    Advance(ref x,ref vx,dx*strength,c,s);
    Advance(ref y,ref vy,dy*strength,c,s);
   }
   double scale=12*(fist?FistPrecision:1)/Math.Max(1,Math.Sqrt(x*x+y*y));
   tilt=new Point((int)Math.Round(x*scale),(int)Math.Round(y*scale));
  }
  const double FistFast=877.0/17;
  static void Swing(ref double pos,ref double velocity,double goal,double slow,double fast){
   double delta=pos-goal;
   double a=(velocity+FistFast*delta)/(FistFast-17);
   double b=delta-a;
   pos=goal+a*slow+b*fast;
   velocity=-17*a*slow-FistFast*b*fast;
  }
  public Point ForMode(bool fist){
   if(fist==wasFist)return tilt;
   double factor=fist?FistPrecision:1.0/FistPrecision;
   return new Point((int)Math.Round(tilt.X*factor),(int)Math.Round(tilt.Y*factor));
  }
  static void Advance(ref double pos,ref double velocity,double goal,double c,double s){
   double delta=pos-goal;
   pos=goal+delta*c+(velocity+23*delta)*s;
   velocity=velocity*c-(1754*delta+23*velocity)*s;
  }
 }
 bool driftEnabled=true;
 Drift drift=new Drift();
 Stopwatch driftClock=new Stopwatch();
 Rectangle driftScreen;
 double driftPeriod=1.0/60;
 void UpdateRate(Point point){
  if(driftScreen.Contains(point))return;
  Screen screen=Screen.FromPoint(point);
  driftScreen=screen.Bounds;
  P dc=CreateDCW("DISPLAY",screen.DeviceName,Z,Z);
  int hz=0;
  if(dc!=Z)try{hz=GetDeviceCaps(dc,116);}finally{DeleteDC(dc);}
  driftPeriod=1.0/(hz>1?hz:60);
  driftCredit=0;
 }
 bool DriftDue(){return driftClock.IsRunning&&driftClock.Elapsed.TotalSeconds+driftCredit>=driftPeriod;}
 double driftCredit;
 Point appliedTilt;
 void Input(P h){
  if(!enabled)return;
  uint size=64;
  uint bytes=GetRawInputData(h,0x10000003,raw,ref size,24);
  if(bytes<48||bytes>64||Marshal.ReadInt32(raw)!=0)return;
  int flags=Marshal.ReadInt16(raw,28);
  if(driftEnabled&&(Marshal.ReadInt32(raw,36)!=0||Marshal.ReadInt32(raw,40)!=0)){
   if(!driftClock.IsRunning){
    drift.previous=Current().pt;
    UpdateRate(drift.previous);
    driftCredit=0;
    driftClock.Restart();timer.Start();
   }else if(flags==0&&DriftDue())Sample();
  }
  if((flags&2)!=0&&held){End("release");held=false;Sample();}
  if((flags&4)!=0&&held){End("right");Sample();}
  if((flags&1)!=0&&Down(1)){Begin(Current());if(pressedKind>=0)Sample();}
 }
 void Sample(){
  if(!enabled||inside)return;
  inside=true;
  try{
   CI c=Current();int next=Index(c);
   if(DriftDue()){
    UpdateRate(c.pt);
    double dt=driftClock.Elapsed.TotalSeconds;
    // Carry timer rounding forward without generating catch-up frames.
    driftCredit=Math.Min(driftPeriod/2,dt+driftCredit-driftPeriod);
    driftClock.Restart();
    bool idle=c.pt==drift.previous;
    drift.Step(c.pt,dt,fisting);
    if(idle&&drift.Resting)driftClock.Reset();
   }
   Detect(c,next);
   bool want=grip&&(next==0||next==9||next==10||next==11);
   Point tilt=driftEnabled&&next>=0&&!animated[next]?drift.ForMode(want):Point.Empty;
   bool drifting=!tilt.IsEmpty;
   if(tilt!=appliedTilt)settled=false;
   if(next!=pressedKind||cancel||grip||!held)pressedKind=-1;
   // Return animated slots to Windows promptly, even during long holds.
   if(pressedKind>=0&&animated[next]&&pressing&&pressTime.ElapsedMilliseconds>=PressMs)pressedKind=-1;
   bool push=pressedKind>=0;
   if(slot>=0&&slot==next&&want!=fisting&&displayed!=null&&monitor.Contains(c.pt)){
    // Keep ownership during reversal. Never publish the backup between frames.
    Shape theme=Read(original);
    if(theme==null||theme.w!=displayed.w||theme.h!=displayed.h){Stop("invalid backup");return;}
    source=new Profile(displayed);
    target=new Profile(want?Fist(theme,next==0?theme:Read(handles[0])):theme);
    pressing=pressOnly=false;depth=0;pressTime.Reset();
    fisting=want;returning=!want;settled=false;warp=true;age.Restart();
    Log(want?"reverse to fist":"reverse to theme");
   }else if(next!=last||want!=fisting||((push||drifting)&&slot<0)||(slot>=0&&!monitor.Contains(c.pt))){
    bool was=fisting||returning;
    if(grip&&next<0&&last!=next)Log("native application cursor");
    Shape carry=displayed;
    int old=last;last=next;Stop("retarget");
    // A failed backup or unsupported shape must not retry on every held tick.
    if(push)pressedKind=-1;
    if((old<0&&!want&&!push&&!drifting)||next<0||guard==null||guard.HasExited)return;
    Log((old<0?"native":names[old])+" -> "+names[next]);
    if(Blocked(c.pt)){pressedKind=-1;Log("fullscreen or uncertain");return;}
    Shape b=Read(c.h),a=carry??(want||push||(drifting&&(old<0||old==next))?b:Read(handles[old]));
    if(want&&b!=null&&(a==null||a.w!=b.w||a.h!=b.h))a=b;
    uint dpi,dy;
    if(GetDpiForMonitor(MonitorFromPoint(c.pt,0),0,out dpi,out dy)!=0||a==null||b==null||!push&&!want&&!was&&a.w!=GetSystemMetricsForDpi(13,dpi)||a.w!=b.w||a.h!=b.h)return;
    source=new Profile(a);target=new Profile(want?Fist(b,next==0?b:Read(handles[0])):b);
    if(source.bottom<0||target.bottom<0)return;
    warp=want||was||Pair(old,next);
    monitor=Screen.FromPoint(c.pt).Bounds;
    P backup=Backup(next,b);
    if(backup==Z||backup==c.h)return;
    if(animated[next]){
     // Skip if Windows failed to preserve the animation in the private copy.
     if(!HasFrames(backup,b)){DestroyCursor(backup);Log("native ANI");return;}
    }
    tahoe=animated[next]&&IsTahoe(next);original=backup;slot=next;fisting=want;returning=was&&!want;
    pressOnly=(push||(drifting&&a==b&&!want))&&carry==null;
    if(push)pressedKind=next;
    if(want||was)Log(want?"to fist":"to theme");age.Restart();timer.Start();
   }else if(slot<0||(age.Elapsed.TotalSeconds<Math.Min(.008,driftPeriod)&&push==pressing))return;
   if(slot<0)return;
   if(push!=pressing){
    fromDepth=depth;pressing=push;settled=false;pressTime.Restart();
    Log(names[next]+(push?" press":" release"));
   }
   double t=pressOnly?1:age.Elapsed.TotalMilliseconds/135.0;
   bool bending=pressing||(pressTime.IsRunning&&pressTime.ElapsedMilliseconds<ReleaseMs&&!fisting);
   if(t>=1&&!fisting&&!bending&&!drifting){Stop("done");return;}
   if(guard.HasExited||!monitor.Contains(c.pt)||Blocked(c.pt)){pressedKind=-1;Stop("screen guard");return;}
   if(settled)return;
   t=Math.Min(1,t);
   t=Math.Max(.055,Transition(t));
   // Advance the verified 16-frame Tahoe sequence during the handoff.
   if(tahoe && !fisting && age.ElapsedMilliseconds>=33){
    Shape step=Read(original,(uint)(age.ElapsedMilliseconds*60/2000));
    if(step!=null&&step.w==target.s.w&&step.h==target.s.h)target=new Profile(step);
   }
   Shape frame=t>=1?target.s:Morph(source,target,t,warp);
   if(bending){
    depth=Pressure(pressing,fromDepth,pressTime.Elapsed.TotalMilliseconds);
    if(!drifting)frame=PressFrame(frame,depth,t>=1,next);
   }
   if(drifting){
    double units=fisting?Drift.FistPrecision:1;
    frame=Bend(frame,bending?depth:0,fisting?-1:next,tilt.X/units,tilt.Y/units);
   }
   appliedTilt=tilt;
   if(frame==displayed){
    if(pressing&&t>=1&&pressTime.ElapsedMilliseconds>=PressMs)settled=true;
    return;
   }
   P cursor=Make(frame);
   if(cursor==Z){Stop("frame error");return;}
   if(Index(Current())!=slot){DestroyCursor(cursor);Stop("target changed");return;}
   if(!SetSystemCursor(cursor,(uint)ids[slot])){Stop("swap failed");return;}
   displayed=frame;settled=t>=1&&(fisting||(!bending&&drifting)||(pressing&&pressTime.ElapsedMilliseconds>=PressMs));
  }finally{inside=false;if(driftClock.IsRunning&&enabled)timer.Start();else if(!held&&slot<0)timer.Stop();}
 }
 static void CheckDrift(Flow flow,StreamWriter file){
  flow.UpdateRate(Current().pt);
  file.WriteLine("Drift monitor target "+Math.Round(1/flow.driftPeriod)+" Hz");
  foreach(int hz in new int[]{60,120,144,165,240,360,540}){
   Drift run=new Drift();
   for(int i=1;i<=hz;i++)run.Step(new Point((int)Math.Round(1800.0*i/hz),0),1.0/hz);
   if(run.tilt.X!=12)throw new Exception("rate tilt "+hz);
   int ticks=0;
   while(!run.Resting&&ticks<hz){run.Step(run.previous,1.0/hz);ticks++;}
   double ms=1000.0*ticks/hz;
   if(ms<120||ms>180)throw new Exception("rate settling "+hz);
   Drift fist=new Drift();
   for(int i=1;i<=hz;i++)fist.Step(new Point((int)Math.Round(1800.0*i/hz),0),1.0/hz,true);
   if(fist.ForMode(false).X!=12)throw new Exception("fist range");
   int steps=0;
   while(!fist.Resting&&steps<hz){
    int before=fist.tilt.X;
    fist.Step(fist.previous,1.0/hz,true);steps++;
    if(fist.tilt.X<0||fist.tilt.X>before)throw new Exception("fist rebound");
   }
   double rest=1000.0*steps/hz;
   if(rest<275||rest>325)throw new Exception("fist settling "+hz);
   file.WriteLine("Drift simulated "+hz+" Hz rest "+Math.Round(ms)+" ms, fist "+Math.Round(rest)+" ms");
  }
  Drift test=new Drift();
  for(int i=1;i<=12;i++)test.Step(new Point(i,0),1.0/60);
  if(!test.Resting)throw new Exception("slow motion");
  for(int i=1;i<=12;i++)test.Step(new Point(12+i*30,0),1.0/60);
  if(test.tilt.X!=12||test.tilt.Y!=0)throw new Exception("drift direction");
  bool bounce=false;
  int frames=0;
  while(!test.Resting&&frames<20){
   test.Step(test.previous,1.0/60);frames++;
   bounce|=test.tilt.X<0;
  }
  if(!bounce||!test.Resting||frames>12)throw new Exception("drift return "+frames);
  for(int i=1;i<=8;i++)test.Step(new Point(372-i*30,0),1.0/60);
  if(test.tilt.X>=0)throw new Exception("drift reversal");
  int count=0;
  Shape arrow=Read(flow.handles[0]);
  for(int n=-1;n<ids.Length;n++){
   if(n>=0&&flow.animated[n])continue;
   Shape a=n<0?Fist(arrow,arrow):Read(flow.handles[n]);
   if(a==null)continue;
   if(n<0){
    // Two markers on opposite sides of the pivot must trace opposite arcs.
    Shape marks=new Shape{w=33,h=33,x=16,y=16,data=new byte[33*33*4]};
    foreach(int y in new int[]{4,16,28})marks.data[At(marks,16,y)+3]=255;
    for(int direction=-1;direction<=1;direction+=2){
     Shape rotated=Bend(marks,0,-1,12*direction,0);
     if(rotated.data[At(rotated,16,16)+3]!=255||
        rotated.data[At(rotated,16+8*direction,7)+3]<200||
        rotated.data[At(rotated,16-8*direction,25)+3]<200)
      throw new Exception("whole fist rotation");
    }
    file.WriteLine("Whole fist rotation +/-42 degrees, fixed pivot OK");
   }
   foreach(Point axis in new Point[]{new Point(12,0),new Point(0,12),new Point(8,8),new Point(8,-8)}){
    Shape positive=Bend(a,0,n,axis.X,axis.Y),negative=Bend(a,0,n,-axis.X,-axis.Y);
    if(System.Linq.Enumerable.SequenceEqual(positive.data,negative.data))
     throw new Exception("indistinguishable drift directions "+n);
   }
   foreach(Point p in new Point[]{new Point(12,0),new Point(-12,0),new Point(0,12),new Point(8,-8)}){
    Shape frame=Bend(a,n<0?0:.6,n,p.X,p.Y);
    P h=Make(frame);Shape read=Read(h);DestroyCursor(h);
    if(read==null||read.x!=a.x||read.y!=a.y||SpanOf(read)<1)throw new Exception("drift hotspot");
    count++;
   }
  }
  file.WriteLine("Drift eight directions, slow, reverse, rebound, rest after "+frames+" frames at 60 Hz, "+count+" hotspot samples OK");
  Stopwatch watch=Stopwatch.StartNew();
  for(int i=0;i<2000;i++){
   test.Step(new Point(i%100*20,i%40*10),1.0/60);
   Bend(arrow,0,0,test.tilt.X,test.tilt.Y);
  }
  file.WriteLine("Drift spring + pixel transform: "+(watch.Elapsed.TotalMilliseconds/2000).ToString("F4")+" ms/frame");
 }
 static bool HasFrames(P h,Shape first){
  Shape start=Read(h);if(start==null||!System.Linq.Enumerable.SequenceEqual(start.data,first.data)||start.x!=first.x||start.y!=first.y||start.data.Length!=first.data.Length)return false;
  Shape second=Read(h,1);
  if(second==null||second.data.Length!=first.data.Length)return false;
  for(int i=0;i<first.data.Length;i++)if(start.data[i]!=second.data[i])return true;
  return false;
 }

 protected override void WndProc(ref Message m){
  if(m.Msg==0x7e)driftScreen=Rectangle.Empty;
  if(m.Msg==255&&raw!=Z){try{Input(m.LParam);}catch(Exception e){End("input");Stop(e.Message);}}
  if(m.Msg==0x1a||m.Msg==0x7e||m.Msg==0x31a){if(slot>=0&&m.Msg==0x1a&&m.WParam.ToInt64()==0x57){timer.Stop();DestroyCursor(original);original=Z;slot=-1;displayed=null;}Refresh();}
  if(m.Msg==0x2e0){Stop("DPI");return;}
  base.WndProc(ref m);
 }
 void Event(P hook,uint ev,P hwnd,int obj,int child,uint tid,uint time){
  try{
   if(!enabled)return;
   if(ev>=8&&ev<=15){
    if(!held&&Down(1)&&(ev==8||ev==10||ev==14))Begin(Current());
    if(!held||cancel||unchecked((int)time-since)<-40)return;
    if(ev==10&&hwnd==root&&!resize)moving=true;
    if(ev==14)drag=true;
    if((ev==11&&hwnd==root&&(moving||caption))||(ev==15&&(drag||grip)))End("event "+ev);
    Sample();
   }else if(ev==3||obj==-9)Sample();
  }catch(Exception e){Stop("error");Log(e.Message);}
 }
 static string command="\""+Application.ExecutablePath+"\"";
 void Run(){
  CreateHandle(new CreateParams{Style=unchecked((int)0x80000000),ExStyle=0x080800A8});
  Refresh();callback=Event;
  hooks[0]=SetWinEventHook(0x800c,0x800c,Z,callback,0,0,2);
  hooks[1]=SetWinEventHook(0x8002,0x8003,Z,callback,0,0,2);
  hooks[2]=SetWinEventHook(3,3,Z,callback,0,0,2);
  hooks[3]=SetWinEventHook(8,15,Z,callback,0,0,2);
  raw=Marshal.AllocHGlobal(64);
  if(!RegisterRawInputDevices(new Device[]{new Device{page=1,usage=2,flags=256,window=Handle}},1,16))throw new Exception("Raw input unavailable");
  if(Array.IndexOf(hooks,Z)>=0)throw new Exception("WinEvent unavailable");
  timer.Tick+=delegate{try{Sample();}catch(Exception e){Stop("error");Log(e.Message);}};
  var menu=new ContextMenuStrip();
  var toggle=new ToolStripMenuItem("Enabled"){Checked=true,CheckOnClick=true};
  toggle.Click+=delegate{held=grip=false;enabled=toggle.Checked;driftClock.Reset();drift=new Drift();Stop("disabled");Refresh();};
  var inertia=new ToolStripMenuItem("Drift — Cursor Inertia"){Checked=driftEnabled,CheckOnClick=true};
  inertia.Click+=delegate{driftEnabled=inertia.Checked;driftClock.Reset();drift=new Drift();Sample();};
  var auto=new ToolStripMenuItem("Start with Windows");
  using(var key=Registry.CurrentUser.OpenSubKey(RunKey))auto.Checked=key!=null&&command.Equals(key.GetValue("Flow"));
  auto.Click+=delegate{
   try{using(var key=Registry.CurrentUser.CreateSubKey(RunKey)){
    if(auto.Checked)key.DeleteValue("Flow",false);else key.SetValue("Flow",command);
    auto.Checked=!auto.Checked;
   }}catch(Exception e){MessageBox.Show("Could not change the startup setting. ("+e.GetType().Name+")","CursorFlow");}
  };
  var log=new ToolStripMenuItem("Log to File"){CheckOnClick=true};
  log.Click+=delegate{logging=log.Checked;Log("CursorFlow 0.4 enabled="+enabled+" dpi="+GetDpiForWindow(Handle));};
  menu.Items.Add(toggle);menu.Items.Add(inertia);menu.Items.Add(auto);menu.Items.Add(log);menu.Items.Add(new ToolStripSeparator());
  menu.Items.Add("Exit",null,delegate{Application.ExitThread();});
  using(var bitmap=new Bitmap(32,32)){
   using(var g=Graphics.FromImage(bitmap)){
    g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
    g.FillEllipse(Brushes.DodgerBlue,1,1,30,30);
    using(var pen=new Pen(Color.White,4))g.DrawBezier(pen,6,21,17,22,13,10,26,10);
   }
   tray=new NotifyIcon{Icon=Icon.FromHandle(bitmap.GetHicon()),Text="CursorFlow",ContextMenuStrip=menu,Visible=true};
  }
  try{Application.Run();}finally{Stop("exit");foreach(P hook in hooks)UnhookWinEvent(hook);tray.Dispose();DestroyHandle();Marshal.FreeHGlobal(raw);}
 }
 [STAThread] static void Main(string[] args){
  System.Threading.Thread.CurrentThread.CurrentUICulture=System.Globalization.CultureInfo.GetCultureInfo("en-US");
  System.Threading.Thread.CurrentThread.CurrentCulture=System.Globalization.CultureInfo.InvariantCulture;
  SetProcessDpiAwarenessContext(new P(-4));
  Application.EnableVisualStyles();
  var flow=new Flow();
  if(args.Length==2&&args[0]=="--guard"){
   try{
    int pid=int.Parse(args[1]);
    using(var parent=Process.GetProcessById(pid))
    using(var ready=System.Threading.EventWaitHandle.OpenExisting(@"Local\FlowReady"+pid)){
     var handle=parent.Handle;ready.Set();parent.WaitForExit();
     for(int attempt=0;attempt<12;attempt++){
      if(!File.Exists(marker)||File.ReadAllText(marker)!=args[1]||Recover())break;
      System.Threading.Thread.Sleep(250);
     }
    }
   }catch{}
   return;
  }
  if(args.Length==1&&args[0]=="--check"){
   flow.Refresh();
   using(var file=new StreamWriter("check.txt")){
    P desktop=GetShellWindow();
    if(desktop!=Z){
     if(!Desktop(desktop)||UnsafeWindow(desktop,Screen.FromHandle(desktop).Bounds))throw new Exception("desktop");
     file.WriteLine("desktop exception OK "+Class(desktop));
    }else file.WriteLine("desktop unavailable");
    for(int n=0;n<ids.Length;n++){
     Shape theme=Read(flow.handles[n]);
     if(theme==null){file.WriteLine(names[n]+" unavailable");continue;}
     Shape down=flow.PressFrame(theme,1,true,n);
     if(System.Linq.Enumerable.SequenceEqual(theme.data,down.data))throw new Exception(names[n]+" no press");
     if(n==1){
      Profile rest=new Profile(theme),compressed=new Profile(down);
      Profile rebound=new Profile(flow.PressFrame(theme,Pressure(false,1,115),true,n));
      int height=rest.bottom-rest.top;
      file.WriteLine("IBeam height spans "+height+" -> "+(compressed.bottom-compressed.top)+" -> "+(rebound.bottom-rebound.top));
      if(height>=16&&(compressed.bottom-compressed.top>=height||rebound.bottom-rebound.top<height))
       throw new Exception("IBeam spring");
     }
     foreach(double d in new double[]{1,Pressure(false,1,115),0}){
      Shape frame=flow.PressFrame(theme,d,true,n);
      P h=Make(frame);Shape decoded=Read(h);DestroyCursor(h);
      if(decoded==null||decoded.x!=theme.x||decoded.y!=theme.y||SpanOf(decoded)<1)
       throw new Exception(names[n]+" press hotspot");
      if(d==0&&frame!=theme&&!System.Linq.Enumerable.SequenceEqual(frame.data,theme.data))
       throw new Exception(names[n]+" rest");
     }
     file.WriteLine(names[n]+" press/rebound/hotspot OK");
    }
    if(Transition(0)!=0||Transition(1)!=1)throw new Exception("transition endpoints");
    for(int i=1;i<=135;i++)
     if(Transition(i/135.0)<=Transition((i-1)/135.0))throw new Exception("transition reversal");
    file.WriteLine("transition endpoints and progression OK");
    Shape hand=Read(flow.handles[11]);
    if(hand!=null){
     for(int ms=0;ms<=PressMs;ms++){
      double d=Pressure(true,0,ms);
      if(Pressure(false,d,0)!=d||Pressure(false,d,ReleaseMs)!=0)throw new Exception("release");
      Shape bent=flow.PressFrame(hand,d,true,11);
      P h=Make(bent);Shape decoded=Read(h);DestroyCursor(h);
      if(decoded==null||decoded.x!=hand.x||decoded.y!=hand.y)throw new Exception("hand hotspot");
     }
     if(System.Linq.Enumerable.SequenceEqual(hand.data,Bend(hand,1,11).data))throw new Exception("no bend");
     Shape closed=Fist(hand,Read(flow.handles[0]));
     for(int ms=0;ms<=ReleaseMs;ms++){
      double d=Pressure(false,1,ms);
      if(Pressure(true,d,0)!=d||Math.Abs(Pressure(true,d,PressMs)-1)>1e-8)throw new Exception("repeat");
      Shape mid=Morph(new Profile(flow.PressFrame(hand,d,true,11)),new Profile(closed),ms/(double)ReleaseMs,true);
      if(SpanOf(mid)<4)throw new Exception("hand to fist");
     }
     file.WriteLine("Hand "+hand.w+" hotspot "+hand.x+","+hand.y+" 76 release points, 181 repeat and fist samples OK");
    }
    if(Pressure(false,0,30)<.63||Pressure(true,0,30)<.42)throw new Exception("quick tap");
    file.WriteLine("quick tap OK");
    flow.dx=4;flow.dy=6;
    if(flow.Beyond(Point.Empty)||flow.Beyond(new Point(-3,5))||!flow.Beyond(new Point(4,0))||!flow.Beyond(new Point(0,-6)))throw new Exception("threshold");
    flow.held=flow.grip=true;flow.End("cancel");
    if(flow.grip||!flow.cancel)throw new Exception("cancel");
    file.WriteLine("threshold and cancel OK");
    int count=0;
    Shape ar=Read(flow.handles[0]);
    Shape fist=Fist(ar,ar);
    if(SpanOf(fist)<4)throw new Exception("fist");
    for(int j=0;j<=100;j++){
     Shape mid=Morph(new Profile(ar),new Profile(fist),j/100.0,true);
     Shape back=Morph(new Profile(mid),new Profile(ar),1,true);
     if(!System.Linq.Enumerable.SequenceEqual(back.data,Morph(new Profile(ar),new Profile(ar),1,true).data))throw new Exception("return");
     P cursor=Make(mid);Shape check=Read(cursor);DestroyCursor(cursor);
     if(check==null||check.x!=mid.x||check.y!=mid.y)throw new Exception("hotspot");
    }
    file.WriteLine("fist 101 reversals, span "+SpanOf(fist));
    foreach(int n in new int[]{1,2,12}){
     Shape a=Read(flow.handles[0]),b=Read(flow.handles[n]);
     P copy=flow.Backup(n,b);
     file.WriteLine(names[n]+" "+b.w+" hotspot "+b.x+","+b.y+" animated copy "+(n==1?false:HasFrames(copy,b)));
     if(copy!=Z&&copy!=flow.handles[n])DestroyCursor(copy);
     for(int i=0;i<100;i++){
      Shape f=Morph(new Profile(a),new Profile(b),.37,Pair(0,n));
      P h=Make(f);Shape decoded=Read(h);
      if(decoded==null||decoded.x!=f.x||decoded.y!=f.y)throw new Exception("roundtrip");
      DestroyCursor(h);count++;
      a=f;if(i%2==0)b=Read(flow.handles[0]);else b=Read(flow.handles[n]);
     }
    }
    file.WriteLine("roundtrip "+count);
    CheckDrift(flow,file);
   }
   return;
  }
  bool other;using(var gripMutex=new System.Threading.Mutex(true,@"Local\Grip.Win11.v1",out other))if(other)
  {bool first;using(var mutex=new System.Threading.Mutex(true,@"Local\Flow.Tray.1",out first))if(first){
   try{
    if(!flow.Arm()){MessageBox.Show("CursorFlow could not start the cursor recovery guard. The app will now close.","CursorFlow");return;}
    flow.Run();
    if(flow.slot<0)File.Delete(marker);
   }catch(Exception e){
    string message=e.GetType()==typeof(Exception)||e.Message=="Cursor recovery failed"
     ?e.Message:"CursorFlow encountered an error. ("+e.GetType().Name+")";
    MessageBox.Show(message,"CursorFlow");
   }
  }
 }
}
}

