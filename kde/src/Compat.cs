// Il poco di System.Drawing, System.Windows.Forms e System.Media che serve al codice comune, rifatto per KDE:
// disegno con cairo; menu, icona, dialoghi e suono tramite ponte.py. Stessi nomi e stesso comportamento di Windows.
// Se il codice comune usa un membro che qui manca, la compilazione KDE fallisce: va aggiunto qui.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

static class Cairo {
 const string L="libcairo.so.2";
 [StructLayout(LayoutKind.Sequential)] public struct FontExtents{public double ascent,descent,height,maxX,maxY;}
 [DllImport(L)] public static extern IntPtr cairo_image_surface_create(int format,int w,int h);
 [DllImport(L)] public static extern IntPtr cairo_image_surface_get_data(IntPtr s);
 [DllImport(L)] public static extern int cairo_image_surface_get_stride(IntPtr s);
 [DllImport(L)] public static extern void cairo_surface_flush(IntPtr s);
 [DllImport(L)] public static extern void cairo_surface_mark_dirty(IntPtr s);
 [DllImport(L)] public static extern void cairo_surface_destroy(IntPtr s);
 [DllImport(L)] public static extern int cairo_surface_write_to_png(IntPtr s,string file);
 [DllImport(L)] public static extern IntPtr cairo_create(IntPtr s);
 [DllImport(L)] public static extern void cairo_destroy(IntPtr c);
 [DllImport(L)] public static extern void cairo_save(IntPtr c);
 [DllImport(L)] public static extern void cairo_restore(IntPtr c);
 [DllImport(L)] public static extern void cairo_translate(IntPtr c,double x,double y);
 [DllImport(L)] public static extern void cairo_scale(IntPtr c,double x,double y);
 [DllImport(L)] public static extern void cairo_new_path(IntPtr c);
 [DllImport(L)] public static extern void cairo_new_sub_path(IntPtr c);
 [DllImport(L)] public static extern void cairo_move_to(IntPtr c,double x,double y);
 [DllImport(L)] public static extern void cairo_line_to(IntPtr c,double x,double y);
 [DllImport(L)] public static extern void cairo_curve_to(IntPtr c,double a,double b,double d,double e,double x,double y);
 [DllImport(L)] public static extern void cairo_arc(IntPtr c,double x,double y,double r,double a,double b);
 [DllImport(L)] public static extern void cairo_close_path(IntPtr c);
 [DllImport(L)] public static extern void cairo_rectangle(IntPtr c,double x,double y,double w,double h);
 [DllImport(L)] public static extern void cairo_fill(IntPtr c);
 [DllImport(L)] public static extern void cairo_stroke(IntPtr c);
 [DllImport(L)] public static extern void cairo_paint(IntPtr c);
 [DllImport(L)] public static extern void cairo_clip(IntPtr c);
 [DllImport(L)] public static extern void cairo_reset_clip(IntPtr c);
 [DllImport(L)] public static extern void cairo_set_operator(IntPtr c,int op);
 [DllImport(L)] public static extern void cairo_set_fill_rule(IntPtr c,int rule);
 [DllImport(L)] public static extern void cairo_set_line_width(IntPtr c,double w);
 [DllImport(L)] public static extern void cairo_set_line_cap(IntPtr c,int cap);
 [DllImport(L)] public static extern void cairo_set_line_join(IntPtr c,int join);
 [DllImport(L)] public static extern void cairo_set_source(IntPtr c,IntPtr p);
 [DllImport(L)] public static extern void cairo_set_source_rgba(IntPtr c,double r,double g,double b,double a);
 [DllImport(L)] public static extern void cairo_set_source_surface(IntPtr c,IntPtr s,double x,double y);
 [DllImport(L)] public static extern IntPtr cairo_pattern_create_linear(double x,double y,double u,double v);
 [DllImport(L)] public static extern void cairo_pattern_add_color_stop_rgba(IntPtr p,double at,double r,double g,double b,double a);
 [DllImport(L)] public static extern void cairo_pattern_destroy(IntPtr p);
 [DllImport(L)] public static extern void cairo_select_font_face(IntPtr c,string family,int slant,int weight);
 [DllImport(L)] public static extern void cairo_set_font_size(IntPtr c,double size);
 [DllImport(L)] public static extern void cairo_font_extents(IntPtr c,out FontExtents e);
 [DllImport(L)] public static extern void cairo_text_path(IntPtr c,[MarshalAs(UnmanagedType.LPUTF8Str)] string text);
}

namespace System.Drawing.Imaging {
 enum PixelFormat{Format32bppPArgb}
 enum ImageLockMode{ReadOnly=1,WriteOnly=2,ReadWrite=3}
 class BitmapData{public IntPtr Scan0;public int Stride;}
}
namespace System.Drawing.Drawing2D {
 enum SmoothingMode{Default,AntiAlias=4}
 enum InterpolationMode{Default,HighQualityBilinear=6}
 enum LineCap{Flat,Square,Round,Triangle}
 enum LineJoin{Miter,Bevel,Round}
 enum FillMode{Alternate,Winding}
 enum CombineMode{Replace,Intersect}
 class GraphicsState{}
 class GraphicsPath:IDisposable {
 internal readonly List<Action<IntPtr>> Parts=new List<Action<IntPtr>>();
 internal FillMode Mode;PointF end;bool open;
 public GraphicsPath():this(FillMode.Alternate){}
 public GraphicsPath(FillMode mode){Mode=mode;}
 internal void Trace(IntPtr c){foreach(var part in Parts)part(c);}
 public void AddPolygon(PointF[] p){
 // Verso costante: unita a un rettangolo (Region.Union) con regola "winding" non lascia buchi.
 var q=(PointF[])p.Clone();float area=0;
 for(int i=0;i<q.Length;i++){PointF a=q[i],b=q[(i+1)%q.Length];area+=a.X*b.Y-b.X*a.Y;}
 if(area<0)Array.Reverse(q);
 open=false;Parts.Add(c=>Graphics.Polygon(c,q));}
 public void AddBezier(float x,float y,float a,float b,float d,float e,float u,float v){
 bool joined=open;PointF from=end;
 Parts.Add(c=>{if(!joined)Cairo.cairo_move_to(c,x,y);else if(from.X!=x||from.Y!=y)Cairo.cairo_line_to(c,x,y);Cairo.cairo_curve_to(c,a,b,d,e,u,v);});
 open=true;end=new PointF(u,v);}
 public void AddBezier(PointF a,PointF b,PointF c,PointF d){AddBezier(a.X,a.Y,b.X,b.Y,c.X,c.Y,d.X,d.Y);}
 public void AddString(string text,FontFamily family,int style,float size,PointF at,StringFormat format){
 open=false;
 Parts.Add(c=>{
 Cairo.cairo_select_font_face(c,family.Name,0,style&1);Cairo.cairo_set_font_size(c,size);
 Cairo.FontExtents f;Cairo.cairo_font_extents(c,out f);
 Cairo.cairo_move_to(c,at.X+size/6,at.Y+f.ascent);Cairo.cairo_text_path(c,text);});}
 public void Dispose(){}
 }
 class ColorBlend{public Color[] Colors;public float[] Positions;}
 class LinearGradientBrush:Brush {
 public ColorBlend InterpolationColors;
 readonly RectangleF r;readonly Color a,b;readonly double angle;
 public LinearGradientBrush(RectangleF rect,Color from,Color to,float degrees){r=rect;a=from;b=to;angle=degrees*Math.PI/180;}
 static void Stop(IntPtr p,double at,Color c){Cairo.cairo_pattern_add_color_stop_rgba(p,at,c.R/255.0,c.G/255.0,c.B/255.0,c.A/255.0);}
 internal override void Use(IntPtr c){
 double x=r.X+r.Width/2,y=r.Y+r.Height/2,co=Math.Cos(angle),si=Math.Sin(angle),half=(Math.Abs(r.Width*co)+Math.Abs(r.Height*si))/2;
 IntPtr p=Cairo.cairo_pattern_create_linear(x-co*half,y-si*half,x+co*half,y+si*half);
 if(InterpolationColors==null){Stop(p,0,a);Stop(p,1,b);}
 else for(int i=0;i<InterpolationColors.Colors.Length;i++)Stop(p,InterpolationColors.Positions[i],InterpolationColors.Colors[i]);
 Cairo.cairo_set_source(c,p);Cairo.cairo_pattern_destroy(p);}
 }
}
namespace System.Drawing {
 enum GraphicsUnit{Pixel=2}
 class FontFamily{public string Name;public static readonly FontFamily GenericSansSerif=new FontFamily{Name="sans-serif"};}
 class StringFormat{public static readonly StringFormat GenericDefault=new StringFormat();}
 class Icon{public static Icon ExtractAssociatedIcon(string file){return new Icon();}} // l'icona la carica ponte.py
 abstract class Brush:IDisposable{internal abstract void Use(IntPtr c);public void Dispose(){}}
 class SolidBrush:Brush {
 readonly Color color;
 public SolidBrush(Color c){color=c;}
 internal override void Use(IntPtr c){Cairo.cairo_set_source_rgba(c,color.R/255.0,color.G/255.0,color.B/255.0,color.A/255.0);}
 }
 static class Brushes{public static readonly Brush Black=new SolidBrush(Color.Black),White=new SolidBrush(Color.White),Gold=new SolidBrush(Color.Gold);}
 static class Pens{public static readonly Pen Black=new Pen(Color.Black,1);}
 class Pen:IDisposable {
 readonly SolidBrush brush;readonly float width;
 public LineCap StartCap,EndCap;public LineJoin LineJoin;
 public Pen(Color c,float w){brush=new SolidBrush(c);width=w;}
 // cairo ha un solo tipo di estremita' per linea; quella a triangolo non esiste e diventa tonda.
 internal void Stroke(IntPtr c){
 brush.Use(c);Cairo.cairo_set_line_width(c,Math.Max(width,1));
 Cairo.cairo_set_line_cap(c,StartCap==LineCap.Flat?0:StartCap==LineCap.Square?2:1);
 Cairo.cairo_set_line_join(c,LineJoin==LineJoin.Round?1:LineJoin==LineJoin.Bevel?2:0);
 Cairo.cairo_stroke(c);}
 public void Dispose(){}
 }
 class Region:IDisposable {
 internal readonly GraphicsPath Path;internal readonly List<RectangleF> Added=new List<RectangleF>();
 public Region(GraphicsPath path){Path=path;}
 public void Union(RectangleF r){Added.Add(r);}
 public void Dispose(){}
 }
 class Bitmap:IDisposable {
 internal IntPtr Surface;internal readonly int Width,Height;
 public Bitmap(int w,int h):this(w,h,PixelFormat.Format32bppPArgb){}
 public Bitmap(int w,int h,PixelFormat f){Width=w;Height=h;Surface=Cairo.cairo_image_surface_create(0,w,h);}
 internal IntPtr Pixels(){Cairo.cairo_surface_flush(Surface);return Cairo.cairo_image_surface_get_data(Surface);}
 public BitmapData LockBits(Rectangle r,ImageLockMode mode,PixelFormat f){return new BitmapData{Scan0=Pixels(),Stride=Cairo.cairo_image_surface_get_stride(Surface)};}
 public void UnlockBits(BitmapData d){Cairo.cairo_surface_mark_dirty(Surface);}
 public void Save(string file){if(Cairo.cairo_surface_write_to_png(Surface,file)!=0)throw new IOException(file);}
 public void Dispose(){if(Surface!=IntPtr.Zero){Cairo.cairo_surface_destroy(Surface);Surface=IntPtr.Zero;}}
 }
 class Graphics:IDisposable {
 IntPtr c;readonly Bitmap target;List<Rectangle> excluded;
 Graphics(Bitmap b){target=b;c=Cairo.cairo_create(b.Surface);}
 public static Graphics FromImage(Bitmap b){return new Graphics(b);}
 public SmoothingMode SmoothingMode;public InterpolationMode InterpolationMode;
 public void Dispose(){if(c!=IntPtr.Zero){Cairo.cairo_destroy(c);c=IntPtr.Zero;}}
 internal static void Polygon(IntPtr c,PointF[] p){
 Cairo.cairo_move_to(c,p[0].X,p[0].Y);for(int i=1;i<p.Length;i++)Cairo.cairo_line_to(c,p[i].X,p[i].Y);Cairo.cairo_close_path(c);}
 // ExcludeClip arriva una riga alla volta: le righe si applicano insieme, al primo disegno.
 void Begin(){
 if(excluded!=null){
 var bands=new List<Rectangle>(excluded);excluded=null;
 Cairo.cairo_new_path(c);bands.Sort((a,b)=>a.Y.CompareTo(b.Y));int y=0;
 foreach(var r in bands){
 if(r.Y>y)Cairo.cairo_rectangle(c,0,y,target.Width,r.Y-y);
 Cairo.cairo_rectangle(c,0,r.Y,r.X,r.Height);Cairo.cairo_rectangle(c,r.Right,r.Y,target.Width-r.Right,r.Height);y=r.Bottom;}
 if(y<target.Height)Cairo.cairo_rectangle(c,0,y,target.Width,target.Height-y);
 Cairo.cairo_set_fill_rule(c,0);Cairo.cairo_clip(c);}
 Cairo.cairo_new_path(c);}
 void Fill(Brush b,FillMode mode){b.Use(c);Cairo.cairo_set_fill_rule(c,mode==FillMode.Winding?0:1);Cairo.cairo_fill(c);}
 // Gli angoli GDI+ sono quelli visti sull'ellisse, non il parametro.
 static double Param(double degrees,double rx,double ry){
 double a=degrees*Math.PI/180,d=Math.Atan2(rx*Math.Sin(a),ry*Math.Cos(a))-a;
 return a+Math.Atan2(Math.Sin(d),Math.Cos(d));}
 void Ellipse(double x,double y,double w,double h,double start,double sweep){
 if(w<=0||h<=0)return;
 double from=start*Math.PI/180,to=from+2*Math.PI;
 if(sweep<360){from=Param(start,w/2,h/2);to=Param(start+sweep,w/2,h/2);}
 Cairo.cairo_save(c);Cairo.cairo_translate(c,x+w/2,y+h/2);Cairo.cairo_scale(c,w/2,h/2);
 Cairo.cairo_new_sub_path(c);Cairo.cairo_arc(c,0,0,1,from,to);Cairo.cairo_restore(c);}
 public void Clear(Color color){Begin();Cairo.cairo_save(c);Cairo.cairo_set_operator(c,1);new SolidBrush(color).Use(c);Cairo.cairo_paint(c);Cairo.cairo_restore(c);}
 public void FillEllipse(Brush b,float x,float y,float w,float h){Begin();Ellipse(x,y,w,h,0,360);Fill(b,FillMode.Winding);}
 public void DrawEllipse(Pen p,float x,float y,float w,float h){Begin();Ellipse(x,y,w,h,0,360);p.Stroke(c);}
 public void DrawArc(Pen p,float x,float y,float w,float h,float start,float sweep){Begin();Ellipse(x,y,w,h,start,sweep);p.Stroke(c);}
 public void DrawLine(Pen p,PointF a,PointF b){DrawLine(p,a.X,a.Y,b.X,b.Y);}
 public void DrawLine(Pen p,float x,float y,float u,float v){Begin();Cairo.cairo_move_to(c,x,y);Cairo.cairo_line_to(c,u,v);p.Stroke(c);}
 public void FillPolygon(Brush b,PointF[] p){Begin();Polygon(c,p);Fill(b,FillMode.Alternate);}
 public void FillPolygon(Brush b,PointF[] p,FillMode mode){Begin();Polygon(c,p);Fill(b,mode);}
 public void DrawLines(Pen pen,PointF[] p){Begin();Cairo.cairo_move_to(c,p[0].X,p[0].Y);for(int i=1;i<p.Length;i++)Cairo.cairo_line_to(c,p[i].X,p[i].Y);pen.Stroke(c);}
 public void DrawPolygon(Pen pen,PointF[] p){Begin();Polygon(c,p);pen.Stroke(c);}
 public void FillPath(Brush b,GraphicsPath p){Begin();p.Trace(c);Fill(b,p.Mode);}
 public void DrawPath(Pen pen,GraphicsPath p){Begin();p.Trace(c);pen.Stroke(c);}
 public void FillClosedCurve(Brush b,PointF[] p,FillMode mode,float tension){
 Begin();int n=p.Length;float k=tension/3;Cairo.cairo_move_to(c,p[0].X,p[0].Y);
 for(int i=0;i<n;i++){
 PointF o=p[(i+n-1)%n],s=p[i],e=p[(i+1)%n],f=p[(i+2)%n];
 Cairo.cairo_curve_to(c,s.X+(e.X-o.X)*k,s.Y+(e.Y-o.Y)*k,e.X-(f.X-s.X)*k,e.Y-(f.Y-s.Y)*k,e.X,e.Y);}
 Cairo.cairo_close_path(c);Fill(b,mode);}
 public void DrawImage(Bitmap b,float x,float y){Begin();Cairo.cairo_surface_flush(b.Surface);Cairo.cairo_set_source_surface(c,b.Surface,x,y);Cairo.cairo_paint(c);}
 public void DrawImageUnscaled(Bitmap b,int x,int y){DrawImage(b,x,y);}
 public void DrawImage(Bitmap b,RectangleF to,RectangleF from,GraphicsUnit unit){
 Begin();Cairo.cairo_surface_flush(b.Surface);Cairo.cairo_save(c);
 Cairo.cairo_rectangle(c,to.X,to.Y,to.Width,to.Height);Cairo.cairo_clip(c);
 Cairo.cairo_translate(c,to.X,to.Y);Cairo.cairo_scale(c,to.Width/from.Width,to.Height/from.Height);
 Cairo.cairo_set_source_surface(c,b.Surface,-from.X,-from.Y);Cairo.cairo_paint(c);Cairo.cairo_restore(c);}
 public void TranslateTransform(float x,float y){Begin();Cairo.cairo_translate(c,x,y);}
 public GraphicsState Save(){Begin();Cairo.cairo_save(c);return null;}
 public void Restore(GraphicsState s){excluded=null;Cairo.cairo_restore(c);}
 public void ExcludeClip(Rectangle r){if(excluded==null)excluded=new List<Rectangle>();excluded.Add(r);}
 public void ResetClip(){excluded=null;Cairo.cairo_reset_clip(c);}
 public void SetClip(RectangleF r){ResetClip();Cairo.cairo_new_path(c);Cairo.cairo_rectangle(c,r.X,r.Y,r.Width,r.Height);Cairo.cairo_clip(c);}
 public void SetClip(GraphicsPath p,CombineMode mode){
 if(mode==CombineMode.Replace)ResetClip();
 Begin();p.Trace(c);Cairo.cairo_set_fill_rule(c,p.Mode==FillMode.Winding?0:1);Cairo.cairo_clip(c);}
 public void SetClip(Region r,CombineMode mode){
 if(mode==CombineMode.Replace)ResetClip();
 Begin();r.Path.Trace(c);foreach(var a in r.Added)Cairo.cairo_rectangle(c,a.X,a.Y,a.Width,a.Height);
 Cairo.cairo_set_fill_rule(c,0);Cairo.cairo_clip(c);}
 }
}
namespace System.Media {
 // Un suono breve ripetuto senza pause: pacat (pacchetto libpulse, lo stesso di pactl) riceve i campioni finche' non viene chiuso.
 class SoundPlayer:IDisposable {
 readonly byte[] pcm;Process player;
 public SoundPlayer(MemoryStream wav){byte[] all=wav.ToArray();pcm=new byte[all.Length-44];Array.Copy(all,44,pcm,0,pcm.Length);} // 44 = intestazione WAV
 public void PlayLooping(){
 Stop();
 var info=new ProcessStartInfo("pacat"){RedirectStandardInput=true,UseShellExecute=false};
 foreach(string a in new[]{"--playback","--raw","--format=s16le","--rate=22050","--channels=1","--latency-msec=100","--client-name=PokeCursor"})info.ArgumentList.Add(a);
 Process p;
 try{p=Process.Start(info);}catch(Exception e){throw new InvalidOperationException("pacat: "+e.Message,e);}
 player=p;
 new System.Threading.Thread(delegate(){
 try{var to=p.StandardInput.BaseStream;for(;;)to.Write(pcm,0,pcm.Length);}catch(Exception){}}){IsBackground=true}.Start();}
 public void Stop(){
 var p=player;player=null;if(p==null)return;
 try{p.Kill();}catch(Exception){}
 p.Dispose();}
 public void Dispose(){Stop();}
 }
}
namespace System.Windows.Forms {
 enum FormBorderStyle{None}
 enum FormStartPosition{Manual}
 enum DialogResult{None,OK,Cancel}
 enum MessageBoxButtons{OK}
 enum MessageBoxIcon{Warning=48}
 enum ToolTipIcon{Warning=2}
 class Form:IDisposable {
 public FormBorderStyle FormBorderStyle;public FormStartPosition StartPosition;
 public bool ShowInTaskbar,TopMost;public Size Size;public Point Location;internal bool Closed;
 public void Close(){Closed=true;}
 public virtual void Dispose(){}
 protected virtual void OnShown(EventArgs e){}
 protected virtual void OnFrame(){}
 internal void Shown(){OnShown(EventArgs.Empty);}
 internal void Frame(){OnFrame();}
 }
 class Timer {
 internal static readonly List<Timer> Active=new List<Timer>();
 internal double Due;int interval=100;
 public event EventHandler Tick;
 public int Interval{get{return interval;}set{interval=value;}}
 public void Start(){Due=Kde.Now+interval;if(!Active.Contains(this))Active.Add(this);}
 public void Stop(){Active.Remove(this);}
 internal void Fire(){if(Tick!=null)Tick(this,EventArgs.Empty);Due=Math.Max(Due+interval,Kde.Now);}
 }
 static class Application {
 public static string ExecutablePath{get{return Environment.ProcessPath;}}
 public static string StartupPath{get{return AppContext.BaseDirectory.TrimEnd('/');}}
 public static void EnableVisualStyles(){}
 public static void Run(Form form){
 try{
 if(!Kde.Start())return;
 form.Shown();
 while(!form.Closed&&!Kde.Ended){
 double next=Kde.Now+100;foreach(var t in Timer.Active)next=Math.Min(next,t.Due);
 Kde.Pump(Math.Max(0,(int)Math.Ceiling(next-Kde.Now)));
 foreach(var t in Timer.Active.ToArray())if(t.Due<=Kde.Now){form.Frame();t.Fire();}
 }}finally{Kde.Stop();}}
 }
 static class Cursor{public static Point Position{get{return Kde.Pointer;}}}
 static class SystemInformation {
 public static Size DragSize{get{return new Size(20,20);}} // come la soglia di trascinamento di Qt: 10 pixel
 public static Rectangle VirtualScreen{get{Rectangle r=Kde.Screens[0].Bounds;foreach(var s in Kde.Screens)r=Rectangle.Union(r,s.Bounds);return r;}}
 }
 class Screen {
 public Rectangle Bounds{get;internal set;}
 public Rectangle WorkingArea{get;internal set;}
 public static Screen[] AllScreens{get{return Kde.Screens;}}
 public static Screen FromPoint(Point p){
 Screen best=null;long least=long.MaxValue;
 foreach(var s in Kde.Screens){
 Rectangle b=s.Bounds;long dx=Math.Max(0,Math.Max(b.Left-p.X,p.X-b.Right+1)),dy=Math.Max(0,Math.Max(b.Top-p.Y,p.Y-b.Bottom+1)),d=dx*dx+dy*dy;
 if(d<least){least=d;best=s;}}
 return best;}
 }
 class ToolStripItem:IDisposable {
 internal ToolStripItemCollection Owner;
 public string Text;public bool Enabled=true;
 public event EventHandler Click;
 internal virtual void OnClick(){if(Click!=null)Click(this,EventArgs.Empty);}
 public void Dispose(){if(Owner!=null)Owner.Remove(this);}
 }
 class ToolStripSeparator:ToolStripItem{}
 class ToolStripMenuItem:ToolStripItem {
 bool on;
 public bool CheckOnClick;public readonly ToolStripItemCollection DropDownItems=new ToolStripItemCollection();
 public event EventHandler CheckedChanged,DropDownOpening;
 public ToolStripMenuItem(string text){Text=text;}
 public bool Checked{get{return on;}set{if(on==value)return;on=value;if(CheckedChanged!=null)CheckedChanged(this,EventArgs.Empty);}}
 internal void Opening(){if(DropDownOpening!=null)DropDownOpening(this,EventArgs.Empty);}
 internal override void OnClick(){if(CheckOnClick)Checked=!Checked;base.OnClick();}
 }
 class ToolStripItemCollection {
 internal readonly List<ToolStripItem> List=new List<ToolStripItem>();
 public int Count{get{return List.Count;}}
 public ToolStripItem this[int i]{get{return List[i];}}
 public int Add(ToolStripItem item){item.Owner=this;List.Add(item);return List.Count-1;}
 public ToolStripItem Add(string text){return Add(text,null,null);}
 public ToolStripItem Add(string text,object image,EventHandler click){var i=new ToolStripMenuItem(text);if(click!=null)i.Click+=click;Add(i);return i;}
 public void Insert(int at,ToolStripItem item){item.Owner=this;List.Insert(at,item);}
 internal void Remove(ToolStripItem item){List.Remove(item);item.Owner=null;}
 }
 class ContextMenuStrip {
 public readonly ToolStripItemCollection Items=new ToolStripItemCollection();
 public event EventHandler Opening;
 public bool Visible{get{return false;}} // il menu e' di Plasma, e ponte.py non conta come app attiva
 internal void Open(){if(Opening!=null)Opening(this,EventArgs.Empty);}
 }
 class NotifyIcon:IDisposable {
 public Icon Icon;public string Text;
 bool visible;
 public ContextMenuStrip ContextMenuStrip{get{return Kde.Menu;}set{Kde.Menu=value;}}
 public bool Visible{get{return visible;}set{visible=value;if(value){Kde.SendMenu();Kde.Send("vassoio",Text);}}}
 public void ShowBalloonTip(int ms,string title,string text,ToolTipIcon icon){Kde.Send("avviso",title,text);}
 public void Dispose(){}
 }
 class ColorDialog:IDisposable {
 public bool FullOpen;public Color Color;
 public DialogResult ShowDialog(){
 int rgb;
 if(!int.TryParse(Kde.Ask("colore",(Color.ToArgb()&0xffffff).ToString("x6")),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb))return DialogResult.Cancel;
 Color=Color.FromArgb(-16777216|rgb);return DialogResult.OK;}
 public void Dispose(){}
 }
 static class MessageBox {
 public static DialogResult Show(string text,string title,MessageBoxButtons b,MessageBoxIcon i){Kde.Ask("messaggio",title,text);return DialogResult.OK;}
 }
}

// Collegamento con ponte.py: comandi in uscita, notizie in arrivo (vedi ponte.js per il formato).
static class Kde {
 static Process helper;static BlockingCollection<string> lines=new BlockingCollection<string>();
 static readonly Stopwatch clock=Stopwatch.StartNew();
 static double scale;static string reply;static int menuSize;static List<ToolStripItem> sent=new List<ToolStripItem>();
 public static bool Ended,Busy;
 public static double Now{get{return clock.Elapsed.TotalMilliseconds;}}
 public static Point Pointer;public static Screen[] Screens;public static Screen ActiveScreen;
 public static int ActivePid,ActiveSerial,HelperPid;public static string ActiveApp="";
 public static float Volume=-1;public static bool Mute,Moving;
 public static List<string> OpenApps=new List<string>();
 public static ContextMenuStrip Menu;
 public static bool Start(){
 var info=new ProcessStartInfo("python3"){RedirectStandardInput=true,RedirectStandardOutput=true,UseShellExecute=false};
 info.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory,"ponte.py"));
 helper=Process.Start(info);HelperPid=helper.Id;
 var reader=new System.Threading.Thread(delegate(){string s;while((s=helper.StandardOutput.ReadLine())!=null)lines.Add(s);lines.Add(null);}){IsBackground=true};
 reader.Start();
 double limit=Now+15000;
 while(Screens==null&&!Ended&&Now<limit)Pump(100);
 if(Busy)return false;
 if(Screens==null)throw new InvalidOperationException("PokeCursor: nessuna risposta da KWin. Servono Plasma 6, python3 e PyQt6.");
 return true;}
 public static void Stop(){
 Ended=true;
 try{helper.StandardInput.Close();if(!helper.WaitForExit(3000))helper.Kill();}catch(Exception){}}
 public static void Send(params string[] fields){
 if(helper==null||Ended)return;
 for(int i=0;i<fields.Length;i++)fields[i]=fields[i].Replace('\t',' ').Replace('\n',' ');
 try{helper.StandardInput.WriteLine(String.Join("\t",fields));helper.StandardInput.Flush();}catch(IOException){Ended=true;}}
 public static string Ask(params string[] fields){
 reply=null;Send(fields);while(reply==null&&!Ended)Pump(100);
 return reply??"";}
 public static void Pump(int ms){
 string s;
 if(!lines.TryTake(out s,ms))return;
 do{if(s==null){Ended=true;return;}Read(s);}while(reply==null&&lines.TryTake(out s,0));}
 static int Px(string v){return (int)Math.Round(int.Parse(v)*scale);}
 static Rectangle Box(string[] f,int i){return Rectangle.FromLTRB(Px(f[i]),Px(f[i+1]),(int)Math.Round((int.Parse(f[i])+int.Parse(f[i+2]))*scale),(int)Math.Round((int.Parse(f[i+1])+int.Parse(f[i+3]))*scale));}
 static void Read(string s){
 string body=s.Length>2?s.Substring(2):"";string[] f;
 switch(s[0]){
 case 'c':f=body.Split(' ');if(scale>0)Pointer=new Point(Px(f[0]),Px(f[1]));break;
 case 's':
 f=body.Split('|');scale=PokeCursor.ScreenScale(int.Parse(f[0].Split(' ')[0]));
 var list=new List<Screen>();Screen active=null;
 for(int i=1;i<f.Length;i++){var n=f[i].Split(' ');var screen=new Screen{Bounds=Box(n,0),WorkingArea=Box(n,4)};list.Add(screen);if(n[8]=="1")active=screen;}
 if(list.Count>0){Screens=list.ToArray();ActiveScreen=active??list[0];}break;
 case 'v':f=body.Split(' ');Volume=int.Parse(f[0])/100f;Mute=f[1]=="1";break;
 case 'w':
 int cut=body.IndexOf(' ');ActivePid=int.Parse(body.Substring(0,cut));ActiveApp=body.Substring(cut+1);ActiveSerial++;break;
 case 't':Moving=body=="1";break;
 case 'o':
 OpenApps.Clear();
 foreach(string item in body.Split('|')){int at=item.IndexOf(' ');if(at>0&&item.Substring(0,at)!=HelperPid.ToString())OpenApps.Add(item.Substring(at+1));}
 SendMenu();break;
 case 'm':
 int id=int.Parse(body)-menuSize;
 opened=false;lastMenu=null; // un clic chiude il menu, e Plasma puo' aver gia' cambiato la spunta
 if(id>=0&&id<sent.Count){sent[id].OnClick();SendMenu();}break;
 case 'a':opened=false;if(late)SendMenu();opened=true;break;
 case 'r':reply=body;break;
 case 'x':Busy=Ended=true;break;}}
 // Il menu si rimanda intero quando puo' essere cambiato: dopo un clic e quando si aprono o chiudono app.
 // Solo se e' diverso dall'ultimo, e mai mentre e' aperto: si chiuderebbero i sottomenu. Plasma dice quando si apre
 // ma non quando si chiude, quindi dopo un'apertura senza clic le novita' aspettano l'apertura successiva.
 static bool opened,late;static string lastMenu;
 public static void SendMenu(){
 if(Menu==null)return;
 late=opened;if(late)return;
 var old=sent;sent=new List<ToolStripItem>();menuSize+=old.Count;Menu.Open();
 var fields=new List<string>{"menu"};Flatten(Menu.Items,0,fields);
 var text=new System.Text.StringBuilder();for(int i=1;i<fields.Count;i++)if(i%4!=2)text.Append(fields[i]).Append('\t');
 if(text.ToString()==lastMenu){menuSize-=old.Count;sent=old;return;}
 lastMenu=text.ToString();Send(fields.ToArray());}
 static void Flatten(ToolStripItemCollection items,int level,List<string> fields){
 foreach(var item in items.List.ToArray()){
 var m=item as ToolStripMenuItem;if(m!=null)m.Opening();
 string state=item is ToolStripSeparator?"s":(item.Enabled?"":"d")+(m!=null&&(m.CheckOnClick||m.Checked)?"k":"")+(m!=null&&m.Checked?"c":"");
 fields.Add(level.ToString());fields.Add((menuSize+sent.Count).ToString());fields.Add(state);fields.Add(item.Text??"");
 sent.Add(item);if(m!=null)Flatten(m.DropDownItems,level+1,fields);}}
}
