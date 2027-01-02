// Everything that talks to macOS: transparent window, pointer, keys, menu, sound. Plain C calls, no extra libraries.
using System;using System.Collections.Generic;using System.Diagnostics;using System.Drawing;using System.IO;using System.Runtime.InteropServices;using System.Windows.Forms;
static unsafe class Mac{
 public static readonly bool On=OperatingSystem.IsMacOS();
 [StructLayout(LayoutKind.Sequential)] struct P2{public double x,y;}
 [StructLayout(LayoutKind.Sequential)] struct R4{public double x,y,w,h;}
 const string O="/usr/lib/libobjc.A.dylib",CG="/System/Library/Frameworks/ApplicationServices.framework/ApplicationServices",CF="/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation",M="objc_msgSend";
 [DllImport(O)] static extern IntPtr objc_getClass(string n);
 [DllImport(O)] static extern IntPtr sel_registerName(string n);
 [DllImport(O)] static extern IntPtr objc_allocateClassPair(IntPtr s,string n,IntPtr extra);
 [DllImport(O)] static extern void objc_registerClassPair(IntPtr c);
 [DllImport(O)] static extern byte class_addMethod(IntPtr c,IntPtr sel,IntPtr f,string types);
 [DllImport(O)] static extern IntPtr objc_autoreleasePoolPush();
 [DllImport(O)] static extern void objc_autoreleasePoolPop(IntPtr p);
 [DllImport(O,EntryPoint=M)] static extern IntPtr Msg(IntPtr o,IntPtr s);
 [DllImport(O,EntryPoint=M)] static extern IntPtr Msg(IntPtr o,IntPtr s,IntPtr a);
 [DllImport(O,EntryPoint=M)] static extern IntPtr Msg(IntPtr o,IntPtr s,IntPtr a,IntPtr b);
 [DllImport(O,EntryPoint=M)] static extern IntPtr Msg(IntPtr o,IntPtr s,IntPtr a,IntPtr b,IntPtr c);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgS(IntPtr o,IntPtr s,[MarshalAs(UnmanagedType.LPUTF8Str)] string a);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgD(IntPtr o,IntPtr s,double a);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgP(IntPtr o,IntPtr s,P2 a);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgR(IntPtr o,IntPtr s,R4 a);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgWin(IntPtr o,IntPtr s,R4 a,IntPtr style,IntPtr backing,IntPtr defer);
 [DllImport(O,EntryPoint=M)] static extern IntPtr MsgTimer(IntPtr o,IntPtr s,double sec,IntPtr target,IntPtr sel,IntPtr info,IntPtr repeats);
 [DllImport(O,EntryPoint=M)] static extern R4 MsgRectArm(IntPtr o,IntPtr s);
 [DllImport(O,EntryPoint="objc_msgSend_stret")] static extern void MsgRectIntel(out R4 r,IntPtr o,IntPtr s);
 static R4 Rect(IntPtr o,string s){if(RuntimeInformation.ProcessArchitecture==Architecture.Arm64)return MsgRectArm(o,Sel(s));R4 r;MsgRectIntel(out r,o,Sel(s));return r;}
 static readonly Dictionary<string,IntPtr> sels=new Dictionary<string,IntPtr>();
 static IntPtr Sel(string n){IntPtr v;if(!sels.TryGetValue(n,out v))sels[n]=v=sel_registerName(n);return v;}
 static IntPtr Cls(string n){return objc_getClass(n);}
 static IntPtr Do(IntPtr o,string s){return Msg(o,Sel(s));}
 static IntPtr Do(IntPtr o,string s,IntPtr a){return Msg(o,Sel(s),a);}
 static IntPtr Str(string s){return MsgS(Cls("NSString"),Sel("stringWithUTF8String:"),s);}
 static string Text(IntPtr s){return s==IntPtr.Zero?null:Marshal.PtrToStringUTF8(Do(s,"UTF8String"));}
 // The preferred languages of the user, best first ("it-IT", "zh-Hans-CN").
 public static List<string> Languages(){
  var l=new List<string>();IntPtr a=Do(Cls("NSLocale"),"preferredLanguages");long n=(long)Do(a,"count");
  for(long i=0;i<n;i++)l.Add(Text(Do(a,"objectAtIndex:",(IntPtr)i))??"");
  return l;}
 static bool Yes(IntPtr v){return ((long)v&0xff)!=0;}

 [DllImport(CF)] static extern void CFRelease(IntPtr o);
 [DllImport(CF)] static extern IntPtr CFDataCreate(IntPtr a,IntPtr bytes,IntPtr n);
 [DllImport(CF)] static extern IntPtr CFRunLoopGetMain();
 [DllImport(CF)] static extern void CFRunLoopAddSource(IntPtr loop,IntPtr src,IntPtr mode);
 [DllImport(CF)] static extern IntPtr CFMachPortCreateRunLoopSource(IntPtr a,IntPtr port,IntPtr order);
 [DllImport(CG)] static extern IntPtr CGEventCreate(IntPtr src);
 [DllImport(CG)] static extern P2 CGEventGetLocation(IntPtr e);
 [DllImport(CG)] static extern byte CGEventSourceButtonState(int state,uint button);
 [DllImport(CG)] static extern byte CGEventSourceKeyState(int state,ushort key);
 [DllImport(CG)] static extern ulong CGEventSourceFlagsState(int state);
 [DllImport(CG)] static extern uint CGEventSourceCounterForEventType(int state,uint type);
 [DllImport(CG)] static extern byte CGPreflightListenEventAccess();
 [DllImport(CG)] static extern byte CGRequestListenEventAccess();
 [DllImport(CG)] static extern IntPtr CGEventTapCreate(uint where,uint place,uint options,ulong mask,IntPtr callback,IntPtr info);
 [DllImport(CG)] static extern void CGEventTapEnable(IntPtr tap,byte on);
 [DllImport(CG)] static extern long CGEventGetIntegerValueField(IntPtr e,uint field);
 [DllImport(CG)] static extern ulong CGEventGetFlags(IntPtr e);
 [DllImport(CG)] static extern IntPtr CGColorSpaceCreateWithName(IntPtr name);
 [DllImport(CG)] static extern IntPtr CGColorSpaceCreateDeviceRGB();
 [DllImport(CG)] static extern IntPtr CGDataProviderCreateWithCFData(IntPtr d);
 [DllImport(CG)] static extern IntPtr CGImageCreate(IntPtr w,IntPtr h,IntPtr bpc,IntPtr bpp,IntPtr row,IntPtr space,uint info,IntPtr provider,IntPtr decode,byte interpolate,int intent);
 [DllImport(CG)] static extern void CGImageRelease(IntPtr i);
 [DllImport(CG)] static extern void CGDataProviderRelease(IntPtr i);

 static readonly string home=Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
 static int logged;
 // Only faults and start-up facts are written, never keys.
 public static void Log(string s){if(!On||logged++>200)return;try{string d=Path.Combine(home,"Library","Logs");Directory.CreateDirectory(d);File.AppendAllText(Path.Combine(d,"PokeCursor.log"),DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")+"  "+s+"\n");}catch(Exception){}}

 // ---- Volume of the loudspeakers in use: only read.
 const string CA="/System/Library/Frameworks/CoreAudio.framework/CoreAudio",AT="/System/Library/Frameworks/AudioToolbox.framework/AudioToolbox";
 [StructLayout(LayoutKind.Sequential)] struct Addr{public uint what,scope,element;}
 [DllImport(CA)] static extern int AudioObjectGetPropertyData(uint id,Addr* a,uint n,void* q,uint* size,void* data);
 static uint Four(string s){return (uint)(s[0]<<24|s[1]<<16|s[2]<<8|s[3]);}
 static bool Ask(uint id,string what,string scope,uint element,void* data){var a=new Addr{what=Four(what),scope=Four(scope),element=element};uint n=4;return AudioObjectGetPropertyData(id,&a,0,null,&n,data)==0;}
 static uint speaker;static bool listening;static float level;static bool levelOff;static volatile bool ready;
 // Asked on a thread of its own: the first question can take a minute when the sound card is asleep, and the character must not freeze.
 // -2 = nothing new, -1 = unknown or just changed loudspeakers.
 public static float Volume(double t,out bool off){
  off=false;
  if(!listening){listening=true;new System.Threading.Thread(Listen){IsBackground=true}.Start();}
  if(!ready)return -2;float v=level;off=levelOff;ready=false;return v;}
 static void Listen(){
  try{
   IntPtr l;NativeLibrary.TryLoad(AT,out l); // it is what knows the main volume of every device
   while(true){if(!ready){bool off;level=ReadVolume(out off);levelOff=off;ready=true;}System.Threading.Thread.Sleep(45);}
  }catch(Exception x){Log("volume: "+x.Message);}}
 static float ReadVolume(out bool off){
  off=false;uint id=0,m=0;float v=0,w=0;
  if(!Ask(1,"dOut","glob",0,&id)||id==0)return -1;
  if(id!=speaker){speaker=id;return -1;}
  if(Ask(id,"mute","outp",0,&m))off=m!=0;
  if(Ask(id,"vmvc","outp",0,&v)||Ask(id,"volm","outp",0,&v))return v;
  if(Ask(id,"volm","outp",1,&v))return Ask(id,"volm","outp",2,&w)?(v+w)/2:v;
  return -1;}

 // ---- Pointer and keys.
 [DllImport(O,EntryPoint=M)] static extern P2 MsgGetP(IntPtr o,IntPtr s);
 // Is the pointer the text bar? Compared with the system's own by size and by the point it is held at.
 static bool bar;static double barAt=-1;
 public static bool TextBar(double t){
  if(t-barAt<.03)return bar;barAt=t;bar=false;
  IntPtr now=Do(Cls("NSCursor"),"currentSystemCursor"),text=Do(Cls("NSCursor"),"IBeamCursor");
  if(now==IntPtr.Zero||text==IntPtr.Zero)return false;
  IntPtr a=Do(now,"image"),b=Do(text,"image");if(a==IntPtr.Zero||b==IntPtr.Zero)return false;
  P2 p=MsgGetP(a,Sel("size")),q=MsgGetP(b,Sel("size")),h=MsgGetP(now,Sel("hotSpot")),i=MsgGetP(text,Sel("hotSpot"));
  return bar=Math.Abs(p.x-q.x)<1.5&&Math.Abs(p.y-q.y)<1.5&&Math.Abs(h.x-i.x)<1.5&&Math.Abs(h.y-i.y)<1.5;}
 public static Point Pointer(){IntPtr e=CGEventCreate(IntPtr.Zero);var p=CGEventGetLocation(e);CFRelease(e);return new Point((int)Math.Floor(p.x),(int)Math.Floor(p.y));}
 // Same question Windows answers: 1, 2 and 4 are the mouse buttons, 0x11 Ctrl, 0x12 Alt, 0x5b Cmd, from 0x1000 on the keys of the Mac.
 public static short KeyState(int k){
  if(!On)return 0;bool d;
  if(k==1||k==2||k==4)d=CGEventSourceButtonState(0,(uint)(k==1?0:k==2?1:2))!=0;
  else if(k>=0x1000)d=CGEventSourceKeyState(0,(ushort)(k-0x1000))!=0;
  else d=(CGEventSourceFlagsState(0)&(k==0x11?0x40000ul:k==0x12?0x80000ul:0x100000ul))!=0;
  return (short)(d?-32768:0);}
 static uint[] clicks;
 // Clicks shorter than one frame are found by counting them.
 public static int NewClicks(){
  var n=new[]{CGEventSourceCounterForEventType(0,1),CGEventSourceCounterForEventType(0,3),CGEventSourceCounterForEventType(0,25)};int r=0;
  if(clicks!=null)for(int i=0;i<3;i++)if(n[i]!=clicks[i])r|=1<<i;
  clicks=n;return r;}
 // Position of each key of the Mac, as a PC scan code (+0x100 = extended).
 static readonly int[] scan=Scan();
 static int[] Scan(){
  var s=new int[128];
  void Row(int first,params int[] k){for(int i=0;i<k.Length;i++)s[k[i]]=first+i;}
  Row(2,18,19,20,21,23,22,26,28,25,29,27,24);Row(0x10,12,13,14,15,17,16,32,34,31,35,33,30);Row(0x1e,0,1,2,3,5,4,38,40,37,41,39);Row(0x2c,6,7,8,9,11,45,46,43,47,44);
  Row(0x3b,122,120,99,118,96,97,98,100,101,109);
  int[] pairs={42,0x2b,10,0x29,50,0x56,36,0x1c,48,0x0f,49,0x39,51,0x0e,53,1,57,0x3a,56,0x2a,60,0x36,59,0x1d,62,0x11d,58,0x38,61,0x138,55,0x15b,54,0x15c,123,0x14b,124,0x14d,125,0x150,126,0x148,103,0x57,111,0x58,
   82,0x52,83,0x4f,84,0x50,85,0x51,86,0x4b,87,0x4c,88,0x4d,89,0x47,91,0x48,92,0x49,65,0x53,67,0x37,69,0x4e,75,0x135,78,0x4a,76,0x11c,117,0x153,115,0x147,119,0x14f,116,0x149,121,0x151};
  for(int i=0;i<pairs.Length;i+=2)s[pairs[i]]=pairs[i+1];return s;}
 static void Key(int code,bool down){if(code<0||code>127||scan[code]==0)return;pet.KeyEvent(scan[code]&0xff,scan[code]>0xff,down,0x1000+code);}
 public static int ScanOf(int code){return scan[code];}
 static IntPtr keyTap,wheelTap;static double rolled;
 [UnmanagedCallersOnly] static IntPtr OnEvent(IntPtr proxy,uint type,IntPtr e,IntPtr info){
  try{
   if(type>=0xfffffffe){if(keyTap!=IntPtr.Zero)CGEventTapEnable(keyTap,1);if(wheelTap!=IntPtr.Zero)CGEventTapEnable(wheelTap,1);}
   else if(type==10||type==11)Key((int)CGEventGetIntegerValueField(e,9),type==10);
   else if(type==12){
    int c=(int)CGEventGetIntegerValueField(e,9);ulong f=CGEventGetFlags(e);
    if(c==57){Key(c,true);Key(c,false);}
    else{ulong m=c==56||c==60?0x20000ul:c==59||c==62?0x40000ul:c==58||c==61?0x80000ul:c==54||c==55?0x100000ul:0;if(m!=0)Key(c,(f&m)!=0);}}
   else if(type==22){
    if(CGEventGetIntegerValueField(e,88)==0){long d=CGEventGetIntegerValueField(e,11);if(d!=0)pet.wheel+=d>0?120:-120;}
    else if(CGEventGetIntegerValueField(e,123)==0){ // trackpad: one turn for a long stroke, none for the glide after it
     double d=CGEventGetIntegerValueField(e,96);if(d*rolled<0)rolled=0;rolled+=d;if(Math.Abs(rolled)>160){pet.wheel+=rolled>0?120:-120;rolled=0;}}}
  }catch(Exception x){Log("evento: "+x);}
  return e;}
 static IntPtr Tap(ulong mask){
  IntPtr t=CGEventTapCreate(1,1,1,mask,(IntPtr)(delegate* unmanaged<IntPtr,uint,IntPtr,IntPtr,IntPtr>)&OnEvent,IntPtr.Zero);
  if(t!=IntPtr.Zero){IntPtr s=CFMachPortCreateRunLoopSource(IntPtr.Zero,t,IntPtr.Zero);CFRunLoopAddSource(CFRunLoopGetMain(),s,common);CFRelease(s);CGEventTapEnable(t,1);}
  return t;}
 public static bool KeysAllowed{get{return keyTap!=IntPtr.Zero;}}
 static double tapTry=-10;static bool asked;
 static void Taps(double t){
  if(t-tapTry<2||keyTap!=IntPtr.Zero&&wheelTap!=IntPtr.Zero)return;tapTry=t;
  bool ok=CGPreflightListenEventAccess()!=0;
  if(!ok&&!asked){asked=true;CGRequestListenEventAccess();Log("Permesso tastiera non ancora dato.");}
  if(wheelTap==IntPtr.Zero)wheelTap=Tap(1ul<<22);
  if(ok&&keyTap==IntPtr.Zero){keyTap=Tap(1ul<<10|1ul<<11|1ul<<12);Log("Tastiera: "+(keyTap!=IntPtr.Zero?"ok":"rifiutata"));}}
 public static void Open(params string[] args){try{var s=new ProcessStartInfo("/usr/bin/open"){UseShellExecute=false};foreach(var a in args)s.ArgumentList.Add(a);Process.Start(s);}catch(Exception x){Log("open: "+x.Message);}}

 // ---- Screens and applications. macOS counts from the bottom, PokeCursor from the top.
 static Rectangle Flip(R4 r,double top){return Rectangle.FromLTRB((int)r.x,(int)(top-r.y-r.h),(int)(r.x+r.w),(int)(top-r.y));}
 static double top0;
 static Screen One(IntPtr s){return new Screen{Bounds=Flip(Rect(s,"frame"),top0),WorkingArea=Flip(Rect(s,"visibleFrame"),top0)};}
 public static Screen[] Screens(){
  IntPtr a=Do(Cls("NSScreen"),"screens");int n=(int)Do(a,"count");
  if(n==0)return new[]{new Screen{Bounds=new Rectangle(0,0,1440,900),WorkingArea=new Rectangle(0,25,1440,875)}};
  top0=Rect(Do(a,"objectAtIndex:",IntPtr.Zero),"frame").h;var r=new Screen[n];for(int i=0;i<n;i++)r[i]=One(Do(a,"objectAtIndex:",(IntPtr)i));return r;}
 // The screen where one is writing, without the menu bar and the Dock.
 public static Rectangle WritingArea(){var all=Screen.AllScreens;IntPtr s=Do(Cls("NSScreen"),"mainScreen");return s==IntPtr.Zero?all[0].WorkingArea:One(s).WorkingArea;}
 static string Name(IntPtr app){
  if(app==IntPtr.Zero)return null;string id=Text(Do(app,"bundleIdentifier"));if(id=="com.apple.finder")return "";
  if((int)Do(app,"processIdentifier")==Environment.ProcessId)return null;
  string n=Text(Do(app,"localizedName"));return String.IsNullOrEmpty(n)?null:n+".app";}
 static string front;static double frontAt=-1;
 public static string FrontApp(double t){if(t-frontAt>.2){frontAt=t;front=Name(Do(Do(Cls("NSWorkspace"),"sharedWorkspace"),"frontmostApplication"));}return front;}
 public static List<string> Apps(){
  var l=new List<string>();IntPtr a=Do(Do(Cls("NSWorkspace"),"sharedWorkspace"),"runningApplications");int n=(int)Do(a,"count");
  for(int i=0;i<n;i++){IntPtr app=Do(a,"objectAtIndex:",(IntPtr)i);if((long)Do(app,"activationPolicy")!=0)continue;string s=Name(app);if(!String.IsNullOrEmpty(s))l.Add(s);}
  return l;}

 // ---- Start at login: a small file in the user's own LaunchAgents.
 static string Agent{get{return Path.Combine(home,"Library","LaunchAgents","io.github.mtmattia.pokecursor.plist");}}
 // The .app that is running. macOS starts a downloaded app that Apple has not signed from a temporary copy, so this may not be where the user keeps it.
 static string Running{get{string d=Path.GetDirectoryName(Environment.ProcessPath);return Path.GetFullPath(Path.Combine(d,"..",".."));}}
 // The .app where the user put it: next to it is the "modelli" folder, and this is the one to open at login.
 static string bundle;public static string Bundle{get{return bundle??(bundle=Original(Running));}}
 const string SEC="/System/Library/Frameworks/Security.framework/Security";
 [DllImport(SEC)] static extern byte SecTranslocateIsTranslocatedURL(IntPtr url,out byte yes,IntPtr error);
 [DllImport(SEC)] static extern IntPtr SecTranslocateCreateOriginalPathForURL(IntPtr url,IntPtr error);
 static string Original(string path){
  IntPtr pool=objc_autoreleasePoolPush();
  try{
   IntPtr url=Do(Cls("NSURL"),"fileURLWithPath:",Str(path));byte yes;
   if(SecTranslocateIsTranslocatedURL(url,out yes,IntPtr.Zero)==0||yes==0)return path;
   IntPtr o=SecTranslocateCreateOriginalPathForURL(url,IntPtr.Zero);if(o==IntPtr.Zero)return path;
   string real=Text(Do(o,"path"));CFRelease(o);return String.IsNullOrEmpty(real)?path:real.TrimEnd('/');
  }catch(Exception x){Log("posizione: "+x.Message);return path;}
  finally{objc_autoreleasePoolPop(pool);}}
 public static bool AutoStart{get{return File.Exists(Agent)&&File.ReadAllText(Agent).Contains("<string>"+System.Security.SecurityElement.Escape(Bundle)+"</string>");}
  set{if(!value){File.Delete(Agent);return;}Directory.CreateDirectory(Path.GetDirectoryName(Agent));
   File.WriteAllText(Agent,"<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n<plist version=\"1.0\"><dict>\n<key>Label</key><string>io.github.mtmattia.pokecursor</string>\n<key>ProgramArguments</key><array><string>/usr/bin/open</string><string>"+System.Security.SecurityElement.Escape(Bundle)+"</string></array>\n<key>RunAtLoad</key><true/>\n</dict></plist>\n");}}

 // ---- Colour chooser of the system, in its own process so that PokeCursor keeps moving.
 static Process picker;static StreamReader answer;static Action<int> chosen;
 public static void PickColor(int rgb,Action<int> done){
  if(picker!=null&&!picker.HasExited)return;
  int r=(rgb>>16&255)*257,g=(rgb>>8&255)*257,b=(rgb&255)*257;
  var s=new ProcessStartInfo("/usr/bin/osascript"){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true};
  s.ArgumentList.Add("-e");s.ArgumentList.Add("activate");s.ArgumentList.Add("-e");s.ArgumentList.Add("choose color default color {"+r+", "+g+", "+b+"}");
  try{picker=Process.Start(s);chosen=done;}catch(Exception x){picker=null;Log("colore: "+x.Message);}}
 static void PollColor(){
  if(picker==null||!picker.HasExited)return;var p=picker;picker=null;
  if(p.ExitCode!=0)return;var v=ParseColor(p.StandardOutput.ReadToEnd());if(v>=0)chosen(v);}
 public static int ParseColor(string s){var q=s.Trim().Split(',');int a,b,c;if(q.Length!=3||!int.TryParse(q[0].Trim(),out a)||!int.TryParse(q[1].Trim(),out b)||!int.TryParse(q[2].Trim(),out c))return -1;return (a/257)<<16|(b/257)<<8|c/257;}

 // ---- Sound.
 public static IntPtr Sound(byte[] wav){fixed(byte* p=wav){IntPtr d=Msg(Cls("NSData"),Sel("dataWithBytes:length:"),(IntPtr)p,(IntPtr)wav.Length);IntPtr s=Do(Do(Cls("NSSound"),"alloc"),"initWithData:",d);if(s!=IntPtr.Zero)Do(s,"setLoops:",(IntPtr)1);return s;}}
 public static void Play(IntPtr s,bool on){Do(s,"stop");if(on)Do(s,"play");}

 // ---- Window.
 static IntPtr app,window,layer,target,status,menuObj,common,space,pool0;static PokeCursor pet;static double period;static IntPtr clock;
 public static void Show(bool on){if(on)Do(window,"orderFrontRegardless");else Do(window,"orderOut:",IntPtr.Zero);}
 public static void Present(Bitmap b,int x,int y){
  IntPtr data=CFDataCreate(IntPtr.Zero,b.Data,(IntPtr)(b.Stride*b.Height)),prov=CGDataProviderCreateWithCFData(data);
  // 8194: blue first in memory, alpha already multiplied.
  IntPtr img=CGImageCreate((IntPtr)b.Width,(IntPtr)b.Height,(IntPtr)8,(IntPtr)32,(IntPtr)b.Stride,space,8194,prov,IntPtr.Zero,1,0);
  IntPtr tr=Cls("CATransaction");Do(tr,"begin");Do(tr,"setDisableActions:",(IntPtr)1);
  Do(layer,"setContents:",img);
  MsgP(window,Sel("setFrameOrigin:"),new P2{x=x,y=top0-y-b.Height});
  Do(tr,"commit");CGImageRelease(img);CGDataProviderRelease(prov);CFRelease(data);}
 public static void Every(int ms){
  double s=ms/1000.0;if(s==period)return;period=s;if(clock!=IntPtr.Zero)Do(clock,"invalidate");
  clock=MsgTimer(Cls("NSTimer"),Sel("timerWithTimeInterval:target:selector:userInfo:repeats:"),s,target,Sel("tick:"),IntPtr.Zero,(IntPtr)1);
  Msg(Do(Cls("NSRunLoop"),"mainRunLoop"),Sel("addTimer:forMode:"),clock,common);}
 static readonly Stopwatch since=Stopwatch.StartNew();static int faults;
 [UnmanagedCallersOnly] static void OnTick(IntPtr self,IntPtr sel,IntPtr arg){
  IntPtr pool=objc_autoreleasePoolPush();
  try{Taps(since.Elapsed.TotalSeconds);PollColor();pet.Tick(null,EventArgs.Empty);faults=0;}
  catch(Exception x){Log("fotogramma: "+x);if(++faults>50){Log("Troppi errori, chiudo.");Environment.Exit(1);}}
  objc_autoreleasePoolPop(pool);}
 static readonly List<ToolStripItem> shown=new List<ToolStripItem>();
 [UnmanagedCallersOnly] static void OnMenu(IntPtr self,IntPtr sel,IntPtr m){try{if(m!=menuObj)return;shown.Clear();pet.OpenMenu();Do(m,"removeAllItems");Fill(m,pet.MenuItems);}catch(Exception x){Log("menu: "+x);}}
 [UnmanagedCallersOnly] static void OnMenuOpen(IntPtr self,IntPtr sel,IntPtr m){pet.MenuShown(true);}
 [UnmanagedCallersOnly] static void OnMenuClose(IntPtr self,IntPtr sel,IntPtr m){pet.MenuShown(false);}
 [UnmanagedCallersOnly] static void OnHit(IntPtr self,IntPtr sel,IntPtr item){try{int i=(int)Do(item,"tag");if(i>=0&&i<shown.Count)shown[i].Press();}catch(Exception x){Log("voce: "+x);}}
 static IntPtr NewMenu(){IntPtr m=Do(Do(Cls("NSMenu"),"alloc"),"init");Do(m,"setAutoenablesItems:",IntPtr.Zero);return m;}
 static void Fill(IntPtr m,ToolStripItemCollection items){
  for(int i=0;i<items.Count;i++){
   var it=items[i] as ToolStripMenuItem;
   if(it==null){Do(m,"addItem:",Do(Cls("NSMenuItem"),"separatorItem"));continue;}
   IntPtr n=Msg(Do(Cls("NSMenuItem"),"alloc"),Sel("initWithTitle:action:keyEquivalent:"),Str(it.Text.Replace("&&","&")),Sel("hit:"),Str(""));
   it.Open();shown.Add(it);
   Do(n,"setTag:",(IntPtr)(shown.Count-1));Do(n,"setTarget:",target);Do(n,"setEnabled:",(IntPtr)(it.Enabled?1:0));Do(n,"setState:",(IntPtr)(it.Checked?1:0));
   if(it.DropDownItems.Count>0){IntPtr sub=NewMenu();Fill(sub,it.DropDownItems);Do(n,"setSubmenu:",sub);Do(sub,"release");}
   Do(m,"addItem:",n);Do(n,"release");}}
 static IntPtr Symbol(IntPtr lib,string n){return Marshal.ReadIntPtr(NativeLibrary.GetExport(lib,n));}
 public static void Run(PokeCursor m,int size,bool test){
  pet=m;pool0=objc_autoreleasePoolPush();
  IntPtr cf=NativeLibrary.Load(CF),cg=NativeLibrary.Load("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics");
  NativeLibrary.Load("/System/Library/Frameworks/AppKit.framework/AppKit");NativeLibrary.Load("/System/Library/Frameworks/QuartzCore.framework/QuartzCore");
  common=Symbol(cf,"kCFRunLoopCommonModes");
  space=CGColorSpaceCreateWithName(Symbol(cg,"kCGColorSpaceSRGB"));if(space==IntPtr.Zero)space=CGColorSpaceCreateDeviceRGB();
  app=Do(Cls("NSApplication"),"sharedApplication");Do(app,"setActivationPolicy:",(IntPtr)1);
  // Without this macOS slows down programs that have no window in front.
  IntPtr info=Do(Cls("NSProcessInfo"),"processInfo");Do(Msg(info,Sel("beginActivityWithOptions:reason:"),(IntPtr)0xEFFFFF,Str("Animazione")),"retain");
  IntPtr c=objc_allocateClassPair(Cls("NSObject"),"PokeCursorTarget",IntPtr.Zero);
  class_addMethod(c,Sel("tick:"),(IntPtr)(delegate* unmanaged<IntPtr,IntPtr,IntPtr,void>)&OnTick,"v@:@");
  class_addMethod(c,Sel("hit:"),(IntPtr)(delegate* unmanaged<IntPtr,IntPtr,IntPtr,void>)&OnHit,"v@:@");
  class_addMethod(c,Sel("menuNeedsUpdate:"),(IntPtr)(delegate* unmanaged<IntPtr,IntPtr,IntPtr,void>)&OnMenu,"v@:@");
  class_addMethod(c,Sel("menuWillOpen:"),(IntPtr)(delegate* unmanaged<IntPtr,IntPtr,IntPtr,void>)&OnMenuOpen,"v@:@");
  class_addMethod(c,Sel("menuDidClose:"),(IntPtr)(delegate* unmanaged<IntPtr,IntPtr,IntPtr,void>)&OnMenuClose,"v@:@");
  objc_registerClassPair(c);target=Do(Do(c,"alloc"),"init");
  window=MsgWin(Do(Cls("NSWindow"),"alloc"),Sel("initWithContentRect:styleMask:backing:defer:"),new R4{x=-10000,y=-10000,w=size,h=size},IntPtr.Zero,(IntPtr)2,IntPtr.Zero);
  Do(window,"setReleasedWhenClosed:",IntPtr.Zero);Do(window,"setOpaque:",IntPtr.Zero);Do(window,"setBackgroundColor:",Do(Cls("NSColor"),"clearColor"));Do(window,"setHasShadow:",IntPtr.Zero);
  Do(window,"setColorSpace:",Do(Cls("NSColorSpace"),"sRGBColorSpace")); // same colours as the pictures, or every frame is converted by the processor
  Do(window,"setIgnoresMouseEvents:",(IntPtr)1);Do(window,"setLevel:",(IntPtr)25);
  Do(window,"setCollectionBehavior:",(IntPtr)(1|16|64|256)); // every desktop, still during Mission Control, not in Cmd-Tab, also over full screen
  IntPtr view=Do(window,"contentView");layer=Do(Do(Cls("CALayer"),"layer"),"retain");Do(view,"setLayer:",layer);Do(view,"setWantsLayer:",(IntPtr)1);
  Screen.FromPoint(Point.Empty);
  m.Begin();
  status=Do(MsgD(Do(Cls("NSStatusBar"),"systemStatusBar"),Sel("statusItemWithLength:"),-1),"retain");
  IntPtr button=Do(status,"button"),icon=Do(Do(Cls("NSImage"),"alloc"),"initWithContentsOfFile:",Str(Path.Combine(Running,"Contents","Resources","PokeCursor.icns")));
  if(icon!=IntPtr.Zero){MsgP(icon,Sel("setSize:"),new P2{x=18,y=18});Do(button,"setImage:",icon);}else Do(button,"setTitle:",Str("PokeCursor"));
  menuObj=NewMenu();Do(menuObj,"setDelegate:",target);Do(status,"setMenu:",menuObj);
  Show(true);Every(16);
  Log("Avvio "+RuntimeInformation.ProcessArchitecture+", "+RuntimeInformation.OSDescription+", schermi "+Screen.AllScreens.Length);
  if(test)new System.Threading.Timer(delegate{Console.WriteLine("Finestra="+(window!=IntPtr.Zero)+" Menu="+(status!=IntPtr.Zero)+" Tastiera="+KeysAllowed+" Rotella="+(wheelTap!=IntPtr.Zero)+" Fotogrammi="+m.Frames+" X="+m.PosX+" Y="+m.PosY+" App="+Bundle+" Aperta="+Running);Environment.Exit(0);},null,4000,-1);
  Do(app,"run");}
}
