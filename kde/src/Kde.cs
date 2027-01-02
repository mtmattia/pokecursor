// Parte solo KDE/Linux di PokeCursor: finestra, mouse e tastiera, avvio automatico.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
partial class PokeCursor {
 static readonly IntPtr zero=IntPtr.Zero;
 // Un'app normale non puo' cambiare il cursore di sistema su Wayland: niente puntatore laser.
 static void Restore(){}
 static bool Laser(){return false;}
 // Finestre e applicazioni: le notizie arrivano da KWin (ponte.js).
 static IntPtr GetForegroundWindow(){return (IntPtr)Kde.ActiveSerial;}
 string App(IntPtr h){return Kde.ActivePid==Kde.HelperPid?null:Kde.ActiveApp;}

 // Su Wayland la forma del cursore non e' nota, quindi non si sa se trascinando si seleziona del testo.
 // Di sicuro non e' testo se KWin sta spostando o ridimensionando una finestra, o se si e' premuto sulla scrivania:
 // solo allora il personaggio si attacca al puntatore. Ogni altro trascinamento col sinistro vale come una selezione.
 static bool CanCarry{get{return Kde.Moving||Kde.ActivePid==0;}}
 bool leftDown,leftMoved;Point leftAt;double unsureAt;
 bool MaybeText(Point p,int k){
 if((k&1)==0){leftDown=leftMoved=false;return false;}
 if(!leftDown){leftDown=true;leftAt=p;}
 if(!leftMoved){leftMoved=Math.Abs(p.X-leftAt.X)>=SystemInformation.DragSize.Width/2||Math.Abs(p.Y-leftAt.Y)>=SystemInformation.DragSize.Height/2;unsureAt=t;}
 if(CanCarry)unsureAt=t;
 return leftMoved&&t-unsureAt>.12;} // il tempo che KWin dica se si muove una finestra

 // Le lingue preferite, nell'ordine di gettext: LANGUAGE (un elenco, ignorato se la lingua e' "C"), poi LC_ALL, LC_MESSAGES, LANG.
 static IEnumerable<string> Preferred(){
 string main="";
 foreach(string v in new[]{"LC_ALL","LC_MESSAGES","LANG"}){main=Environment.GetEnvironmentVariable(v)??"";if(main!="")break;}
 if(main!=""&&main!="C"&&main!="POSIX"&&!main.StartsWith("C."))foreach(string one in (Environment.GetEnvironmentVariable("LANGUAGE")??"").Split(':'))if(one!="")yield return one;
 yield return main;}

 // Avvio automatico.
 static string StartFile{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"autostart","pokecursor.desktop");}}
 static string StartExec{get{return "Exec=\""+Application.ExecutablePath+"\"";}}
 bool AutoStart(){return File.Exists(StartFile)&&Array.IndexOf(File.ReadAllLines(StartFile),StartExec)>=0;}
 void ToggleAutoStart(){
 if(AutoStart()){File.Delete(StartFile);return;}
 if(File.Exists(StartFile))throw new IOException(L("Esiste un altro avvio automatico: ")+StartFile);
 Directory.CreateDirectory(Path.GetDirectoryName(StartFile));
 File.WriteAllLines(StartFile,new[]{"[Desktop Entry]","Type=Application","Name=PokeCursor",StartExec,"Icon="+Path.Combine(Application.StartupPath,"icona.png"),"X-KDE-autostart-phase=2"});}

 // Mouse e tastiera, da /dev/input: solo lettura, senza riservarsi i dispositivi, quindi gli eventi arrivano a tutti come prima.
 // Serve il gruppo "input". Dei tasti si usa solo la posizione, in memoria, per muovere le zampe: nulla viene salvato o inviato.
 struct Input{public ushort type,code;public int value;public string file;}
 static ConcurrentQueue<Input> inputs=new ConcurrentQueue<Input>();
 static ConcurrentDictionary<string,bool> open=new ConcurrentDictionary<string,bool>();
 static Dictionary<int,string> down2=new Dictionary<int,string>(); // tasto premuto -> dispositivo
 const int Key=0x1000;
 // Le domande di Windows: 1, 2 e 4 i pulsanti, 0x11 Ctrl, 0x12 Alt, 0x5b Windows; da 0x1000 in su i tasti di Linux.
 static bool IsDown(int c){return down2.ContainsKey(c);}
 static short GetAsyncKeyState(int k){
 bool on=k>=Key?IsDown(k-Key):k==1?IsDown(0x110):k==2?IsDown(0x111):k==4?IsDown(0x112):k==0x11?IsDown(29)||IsDown(97):k==0x12?IsDown(56)||IsDown(100):k==0x5b&&(IsDown(125)||IsDown(126));
 return on?short.MinValue:(short)0;}
 // Fino a 88 i codici di Linux sono gli scan code di Windows; oltre, qui ci sono i tasti "estesi" usati da Slot.
 static int Extended(int code){
 int[] from={96,97,98,100,102,103,104,105,106,107,108,109,110,111,125,126},to={0x1c,0x1d,0x35,0x38,0x47,0x48,0x49,0x4b,0x4d,0x4f,0x50,0x51,0x52,0x53,0x5b,0x5c};
 int i=Array.IndexOf(from,code);return i<0?0:to[i];}
 [DllImport("libc",EntryPoint="open")] static extern int OpenFile(string file,int flags);
 [DllImport("libc",EntryPoint="read")] static extern IntPtr ReadFile(int fd,byte[] buf,IntPtr n);
 [DllImport("libc",EntryPoint="close")] static extern int CloseFile(int fd);
 static readonly string fake=Environment.GetEnvironmentVariable("POKECURSOR_INPUT"); // solo per le prove: una pipe al posto dei dispositivi
 static volatile bool blocked; // ci sono mouse o tastiere che non si possono leggere
 static bool Bit(string file,string what,int n){
 try{string[] w=File.ReadAllText("/sys/class/input/"+Path.GetFileName(file)+"/device/capabilities/"+what).Trim().Split(' ');
 int i=w.Length-1-n/64;return i>=0&&(Convert.ToUInt64(w[i],16)>>(n%64)&1)!=0;}catch(Exception){return false;}}
 // Solo tastiere (hanno la A e lo spazio) e mouse (pulsante sinistro); restano fuori joystick, microfoni e simili.
 static bool Wanted(string file){return Bit(file,"key",30)&&Bit(file,"key",57)||Bit(file,"key",0x110);}
 // I dispositivi possono arrivare e sparire: si riguarda ogni due secondi.
 bool StartInput(){
 new Thread(delegate(){for(;;){Scan();Thread.Sleep(2000);}}){IsBackground=true}.Start();return true;}
 static void Scan(){
 bool no=false;
 try{
 foreach(string f in fake!=null?new[]{fake}:Directory.GetFiles("/dev/input","event*")){
 string file=f;
 if(open.ContainsKey(file)||fake==null&&!Wanted(file))continue;
 int fd=OpenFile(file,0x80000); // O_RDONLY | O_CLOEXEC
 if(fd<0){no=true;continue;}
 open[file]=true;
 new Thread(delegate(){ReadInput(file,fd);}){IsBackground=true}.Start();}
 }catch(Exception){no=true;}
 blocked=no;}
 static void ReadInput(string file,int fd){
 var buf=new byte[24];
 while((long)ReadFile(fd,buf,(IntPtr)24)==24){
 var e=new Input{type=BitConverter.ToUInt16(buf,16),code=BitConverter.ToUInt16(buf,18),value=BitConverter.ToInt32(buf,20),file=file};
 if(e.type==1||e.type==2&&e.code==8)inputs.Enqueue(e);
 else if(e.type==0&&e.code==3)inputs.Enqueue(new Input{type=0xffff,file=file});} // eventi persi: si riparte con i tasti alzati

 CloseFile(fd);inputs.Enqueue(new Input{type=0xffff,file=file});bool gone;open.TryRemove(file,out gone);}
 // Chiamata a ogni fotogramma: porta gli eventi nel thread principale.
 void PumpInput(){
 Input e;
 if(menu!=null&&noteText()!=shownNote){shownNote=noteText();Kde.SendMenu();}
 while(inputs.TryDequeue(out e)){
 if(e.type==0xffff){ // scollegato: i suoi tasti non sono piu' premuti
 foreach(int c in new List<int>(down2.Keys))if(down2[c]==e.file)Pressed(c,0,e.file);
 continue;}
 if(e.type==2){wheel+=120*e.value;continue;}
 Pressed(e.code,e.value,e.file);}}
 void Pressed(int code,int value,string file){
 if(value==0)down2.Remove(code);else down2[code]=file;
 if(code>=0x110){if(value==1&&code<=0x112)pressed|=1<<(code-0x110);return;}
 int ext=Extended(code);
 if(ext!=0)KeyEvent(ext,true,value!=0,Key+code);else if(code<=88)KeyEvent(code,false,value!=0,Key+code);}
 static string shownNote="";
 static string noteText(){return blocked&&open.IsEmpty?L("Clic e tasti spenti: serve il gruppo input"):open.IsEmpty?L("Nessun mouse o tastiera"):L("Clic e tasti collegati");}
 void AddInputNote(){
 var note=new ToolStripMenuItem(noteText()){Enabled=false};
 menu.Opening+=delegate{note.Text=noteText();};menu.Items.Add(note);}

 // Finestra X11 (XWayland) ARGB, senza gestore di finestre: sempre in primo piano e trasparente ai clic.
 const string X="libX11.so.6",F="libXfixes.so.3";
 [DllImport(X)] static extern IntPtr XOpenDisplay(string name);
 [DllImport(X)] static extern int XCloseDisplay(IntPtr d);
 [DllImport(X)] static extern int XDefaultScreen(IntPtr d);
 [DllImport(X)] static extern int XDisplayWidth(IntPtr d,int s);
 [DllImport(X)] static extern IntPtr XDefaultRootWindow(IntPtr d);
 [DllImport(X)] static extern int XMatchVisualInfo(IntPtr d,int s,int depth,int cls,out VisualInfo v);
 [DllImport(X)] static extern IntPtr XCreateColormap(IntPtr d,IntPtr w,IntPtr visual,int alloc);
 [DllImport(X)] static extern IntPtr XCreateWindow(IntPtr d,IntPtr parent,int x,int y,uint w,uint h,uint border,int depth,uint cls,IntPtr visual,UIntPtr mask,ref Attributes a);
 [DllImport(X)] static extern int XStoreName(IntPtr d,IntPtr w,string name);
 [DllImport(X)] static extern IntPtr XCreateGC(IntPtr d,IntPtr w,UIntPtr mask,IntPtr values);
 [DllImport(X)] static extern IntPtr XCreateImage(IntPtr d,IntPtr visual,uint depth,int format,int offset,IntPtr data,uint w,uint h,int pad,int stride);
 [DllImport(X)] static extern int XPutImage(IntPtr d,IntPtr w,IntPtr gc,IntPtr image,int sx,int sy,int x,int y,uint cx,uint cy);
 [DllImport(X)] static extern int XMoveWindow(IntPtr d,IntPtr w,int x,int y);
 [DllImport(X)] static extern int XMapRaised(IntPtr d,IntPtr w);
 [DllImport(X)] static extern int XUnmapWindow(IntPtr d,IntPtr w);
 [DllImport(X)] static extern int XFlush(IntPtr d);
 [DllImport(X)] static extern int XFree(IntPtr p);
 [DllImport(F)] static extern IntPtr XFixesCreateRegion(IntPtr d,IntPtr rects,int n);
 [DllImport(F)] static extern void XFixesSetWindowShapeRegion(IntPtr d,IntPtr w,int kind,int x,int y,IntPtr region);
 [StructLayout(LayoutKind.Sequential)] struct VisualInfo{public IntPtr visual,id;public int screen,depth,cls;public UIntPtr r,g,b;public int size,bits;}
 [StructLayout(LayoutKind.Sequential)] struct Attributes{
 public IntPtr backPixmap;public UIntPtr backPixel;public IntPtr borderPixmap;public UIntPtr borderPixel;
 public int bitGravity,winGravity,backingStore;public UIntPtr backingPlanes,backingPixel;public int saveUnder;
 public IntPtr eventMask,noPropagate;public int overrideRedirect;public IntPtr colormap,cursor;}
 IntPtr display,window,gc;VisualInfo visual;bool mapped,wanted=true;
 // Rapporto fra i pixel di XWayland e le coordinate logiche di KWin (schermi scalati).
 internal static double ScreenScale(double logicalWidth){
 IntPtr d=XOpenDisplay(null);
 if(d==zero)throw new InvalidOperationException("PokeCursor: serve XWayland (variabile DISPLAY).");
 double scale=XDisplayWidth(d,XDefaultScreen(d))/logicalWidth;XCloseDisplay(d);return scale;}
 bool CreatePetWindow(){
 display=XOpenDisplay(null);
 if(display==zero||XMatchVisualInfo(display,XDefaultScreen(display),32,4,out visual)==0)return false;
 IntPtr root=XDefaultRootWindow(display);
 var a=new Attributes{overrideRedirect=1,colormap=XCreateColormap(display,root,visual.visual,0)};
 // CWBackPixel | CWBorderPixel | CWOverrideRedirect | CWColormap
 window=XCreateWindow(display,root,-10000,-10000,N,N,0,32,1,visual.visual,(UIntPtr)(2|8|512|8192),ref a);
 XStoreName(display,window,"PokeCursor");
 XFixesSetWindowShapeRegion(display,window,2,0,0,XFixesCreateRegion(display,zero,0)); // 2 = area di input, vuota
 gc=XCreateGC(display,window,UIntPtr.Zero,zero);
 return true;}
 void ShowPet(bool show){wanted=show;if(!show&&mapped){XUnmapWindow(display,window);XFlush(display);mapped=false;}}
 bool Present(Bitmap image,Point pos){
 if(display==zero&&!CreatePetWindow())return false;
 XMoveWindow(display,window,pos.X,pos.Y);
 if(!mapped&&wanted){XMapRaised(display,window);mapped=true;sentFrames=0;}
 int l,top,w,h;
 if(Changed(image.Pixels(),out l,out top,out w,out h)){
 IntPtr im=XCreateImage(display,visual.visual,32,2,0,image.Pixels(),N,N,32,4*N);
 XPutImage(display,window,gc,im,l,top,l,top,(uint)w,(uint)h);
 XFree(im);} // solo la struttura: i pixel restano della Bitmap
 XFlush(display);return true;}
 // Si manda solo il rettangolo cambiato dal fotogramma prima; tutto intero dopo che la finestra e' apparsa e ogni tanto, per sicurezza.
 readonly int[] sentImage=new int[N*N];int sentFrames;
 unsafe bool Changed(IntPtr pixels,out int l,out int top,out int w,out int h){
 var now=new ReadOnlySpan<int>((void*)pixels,N*N);var was=new Span<int>(sentImage);
 l=top=0;w=h=N;
 if(sentFrames++%120==0){now.CopyTo(was);return true;}
 while(top<N&&now.Slice(top*N,N).SequenceEqual(was.Slice(top*N,N)))top++;
 if(top==N)return false;
 int bottom=N-1,right=-1;l=N;
 while(now.Slice(bottom*N,N).SequenceEqual(was.Slice(bottom*N,N)))bottom--;
 for(int y=top;y<=bottom;y++){
 var a=now.Slice(y*N,N);var b=was.Slice(y*N,N);
 int first=a.CommonPrefixLength(b);if(first==N)continue;
 l=Math.Min(l,first);int last=N-1;while(a[last]==b[last])last--;
 right=Math.Max(right,last);a.Slice(first,last-first+1).CopyTo(b.Slice(first));}
 w=right-l+1;h=bottom-top+1;return true;}
 void FreePlatform(){if(display!=zero){XCloseDisplay(display);display=zero;}}
 protected override void OnFrame(){PumpInput();}
}
