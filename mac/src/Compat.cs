// The part of System.Drawing that PokeCursor uses, on top of Skia, with the same pixel conventions as GDI+.
using System;using System.IO;using System.Collections.Generic;using System.Drawing;using System.Drawing.Drawing2D;using System.Drawing.Imaging;using SkiaSharp;
namespace System.Drawing.Imaging{
 public enum PixelFormat{Format32bppPArgb}
 public enum ImageLockMode{WriteOnly}
 public class BitmapData{public IntPtr Scan0;public int Stride;}}
namespace System.Drawing.Drawing2D{
 public enum SmoothingMode{Default,AntiAlias}
 public enum InterpolationMode{Default,HighQualityBilinear}
 public enum LineCap{Flat,Round,Triangle}
 public enum LineJoin{Miter,Round}
 public enum FillMode{Alternate,Winding}
 public enum CombineMode{Replace,Intersect}
 public class ColorBlend{public Color[] Colors;public float[] Positions;}
 public class GraphicsState{public int Level;}
 public class LinearGradientBrush:Brush{
  RectangleF r;double a;public ColorBlend InterpolationColors;Color c1,c2;
  public LinearGradientBrush(RectangleF rect,Color from,Color to,float angle){r=rect;a=angle*Math.PI/180;c1=from;c2=to;}
  internal override void Set(SKPaint p){
   float cx=r.X+r.Width/2,cy=r.Y+r.Height/2,dx=(float)Math.Cos(a),dy=(float)Math.Sin(a),h=(Math.Abs(r.Width*dx)+Math.Abs(r.Height*dy))/2;
   var cols=InterpolationColors!=null?InterpolationColors.Colors:new[]{c1,c2};var pos=InterpolationColors!=null?InterpolationColors.Positions:new[]{0f,1f};
   p.Shader=SKShader.CreateLinearGradient(new SKPoint(cx-dx*h,cy-dy*h),new SKPoint(cx+dx*h,cy+dy*h),Array.ConvertAll(cols,Sk.C),pos,SKShaderTileMode.Clamp);}}
 public class GraphicsPath:IDisposable{
  internal SKPathBuilder b=new SKPathBuilder();bool open;PointF at;
  public GraphicsPath(){b.FillType=SKPathFillType.EvenOdd;}
  public GraphicsPath(FillMode m){b.FillType=m==FillMode.Winding?SKPathFillType.Winding:SKPathFillType.EvenOdd;}
  public void AddBezier(float x0,float y0,float x1,float y1,float x2,float y2,float x3,float y3){
   if(!open)b.MoveTo(x0,y0);else if(Math.Abs(at.X-x0)+Math.Abs(at.Y-y0)>.001f)b.LineTo(x0,y0);
   b.CubicTo(x1,y1,x2,y2,x3,y3);open=true;at=new PointF(x3,y3);}
  public void AddBezier(PointF p,PointF q,PointF r,PointF s){AddBezier(p.X,p.Y,q.X,q.Y,r.X,r.Y,s.X,s.Y);}
  public void AddPolygon(PointF[] p){b.AddPoly(Sk.P(p),true);open=false;}
  // Only the Z of the sleep is written: it is drawn by hand, so that no font is needed.
  public void AddZ(float em,PointF o){
   float l=o.X+em*.205f,r=l+em*.56f,top=o.Y+em*.225f,bottom=top+em*.70f,k=em*.125f;
   AddPolygon(new[]{new PointF(l+.01f*em,top),new PointF(r,top),new PointF(r,top+k),new PointF(l+em*.18f,bottom-k),new PointF(r+.01f*em,bottom-k),new PointF(r+.01f*em,bottom),new PointF(l-em*.02f,bottom),new PointF(l-em*.02f,bottom-k),new PointF(l+em*.36f,top+k),new PointF(l+.01f*em,top+k)});}
  public void Dispose(){b.Dispose();}}}
namespace System.Drawing{
 public enum GraphicsUnit{Pixel}
 static class Sk{
  public static SKColor C(Color c){return new SKColor(c.R,c.G,c.B,c.A);}
  public static SKPoint[] P(PointF[] p){return Array.ConvertAll(p,q=>new SKPoint(q.X,q.Y));}
  public static SKRect R(RectangleF r){return new SKRect(r.Left,r.Top,r.Right,r.Bottom);}}
 public unsafe class Bitmap:IDisposable{
  internal SKBitmap b;public int Width,Height;
  public Bitmap(int w,int h,PixelFormat f=PixelFormat.Format32bppPArgb){Width=w;Height=h;b=new SKBitmap(new SKImageInfo(w,h,SKColorType.Bgra8888,SKAlphaType.Premul));b.Erase(SKColors.Transparent);}
  public BitmapData LockBits(Rectangle r,ImageLockMode m,PixelFormat f){return new BitmapData{Scan0=b.GetPixels(),Stride=b.RowBytes};}
  public void UnlockBits(BitmapData d){b.NotifyPixelsChanged();}
  public IntPtr Data{get{return b.GetPixels();}}
  public int Stride{get{return b.RowBytes;}}
  public void Save(string path){using(var s=File.Create(path))b.Encode(s,SKEncodedImageFormat.Png,100);}
  public void Dispose(){b.Dispose();}}
 public abstract class Brush:IDisposable{internal abstract void Set(SKPaint p);public void Dispose(){}}
 public class SolidBrush:Brush{Color c;public SolidBrush(Color color){c=color;}internal override void Set(SKPaint p){p.Color=Sk.C(c);}}
 public static class Brushes{public static readonly Brush White=new SolidBrush(Color.White),Black=new SolidBrush(Color.Black),Gold=new SolidBrush(Color.Gold),Red=new SolidBrush(Color.Red);}
 public class Pen:IDisposable{
  public Color Color;public float Width;public LineCap StartCap,EndCap;public LineJoin LineJoin;
  public Pen(Color c,float w){Color=c;Width=w;}
  public void Dispose(){}}
 public static class Pens{public static readonly Pen Black=new Pen(Color.Black,1);}
 public class Region:IDisposable{
  internal SKPath p;public Region(GraphicsPath g){p=g.b.Snapshot();}
  public void Union(RectangleF r){using(var q=new SKPathBuilder()){q.AddRect(Sk.R(r),SKPathDirection.Clockwise);using(var o=q.Detach()){var n=p.Op(o,SKPathOp.Union);p.Dispose();p=n;}}}
  public void Dispose(){p.Dispose();}}
 public class Graphics:IDisposable{
  SKCanvas c;int baseLevel;public SmoothingMode SmoothingMode;public InterpolationMode InterpolationMode;
  // GDI+ puts the centre of a pixel on whole coordinates, Skia on halves.
  const float Half=.5f;
  public static Graphics FromImage(Bitmap b){var g=new Graphics();g.c=new SKCanvas(b.b);g.baseLevel=g.c.Save();return g;}
  public void Clear(Color k){c.Clear(Sk.C(k));}
  static SKPaint Fill(Brush b){var p=new SKPaint{IsAntialias=true,Style=SKPaintStyle.Fill};b.Set(p);return p;}
  static SKPaint Stroke(Pen n){return new SKPaint{IsAntialias=true,Style=SKPaintStyle.Stroke,Color=Sk.C(n.Color),StrokeWidth=Math.Max(1,n.Width),StrokeMiter=10,
   StrokeCap=n.StartCap==LineCap.Round?SKStrokeCap.Round:SKStrokeCap.Butt,StrokeJoin=n.LineJoin==LineJoin.Round?SKStrokeJoin.Round:SKStrokeJoin.Miter};}
  void Path(SKPath p,SKPaint k){using(k){c.Save();c.Translate(Half,Half);c.DrawPath(p,k);c.Restore();}}
  static SKPath Poly(PointF[] p,FillMode m){using(var b=new SKPathBuilder()){b.FillType=m==FillMode.Winding?SKPathFillType.Winding:SKPathFillType.EvenOdd;b.AddPoly(Sk.P(p),true);return b.Detach();}}
  public void FillPolygon(Brush b,PointF[] p,FillMode m=FillMode.Alternate){using(var q=Poly(p,m))Path(q,Fill(b));}
  public void DrawPolygon(Pen n,PointF[] p){using(var q=Poly(p,FillMode.Alternate))Path(q,Stroke(n));}
  public void FillPath(Brush b,GraphicsPath p){using(var q=p.b.Snapshot())Path(q,Fill(b));}
  public void DrawPath(Pen n,GraphicsPath p){using(var q=p.b.Snapshot())Path(q,Stroke(n));}
  void Oval(float x,float y,float w,float h,SKPaint k){using(k)c.DrawOval(new SKRect(x+Half,y+Half,x+w+Half,y+h+Half),k);}
  public void FillEllipse(Brush b,float x,float y,float w,float h){Oval(x,y,w,h,Fill(b));}
  public void DrawEllipse(Pen n,float x,float y,float w,float h){if(w>0&&h>0)Oval(x,y,w,h,Stroke(n));}
  // Angles are real ones, not those of the circle before it was squeezed.
  static double Unstretch(double deg,double rx,double ry){double a=deg*Math.PI/180;if(Math.Abs(Math.Cos(a))<1e-5||Math.Abs(Math.Sin(a))<1e-5)return a;
   double s=Math.Atan2(Math.Sin(a)/Math.Abs(ry),Math.Cos(a)/Math.Abs(rx));return s+Math.Round((a-s)/(2*Math.PI))*2*Math.PI;}
  public void DrawArc(Pen n,float x,float y,float w,float h,float start,float sweep){
   if(w<=0||h<=0)return;double a=Unstretch(start,w,h),b=Unstretch(start+sweep,w,h);
   using(var q=new SKPathBuilder()){q.AddArc(new SKRect(x,y,x+w,y+h),(float)(a*180/Math.PI),(float)((b-a)*180/Math.PI));using(var p=q.Detach())Path(p,Stroke(n));}}
  public void DrawLines(Pen n,PointF[] p){using(var q=new SKPathBuilder()){q.AddPoly(Sk.P(p),false);using(var o=q.Detach())Path(o,Stroke(n));}}
  public void DrawLine(Pen n,PointF p,PointF q){DrawLine(n,p.X,p.Y,q.X,q.Y);}
  public void DrawLine(Pen n,float x0,float y0,float x1,float y1){
   if(n.StartCap==LineCap.Triangle){
    float dx=x1-x0,dy=y1-y0,d=(float)Math.Sqrt(dx*dx+dy*dy);if(d<.01f)return;dx*=n.Width/2/d;dy*=n.Width/2/d;
    using(var b=new SolidBrush(n.Color))FillPolygon(b,new[]{new PointF(x0-dx,y0-dy),new PointF(x0-dy,y0+dx),new PointF(x1-dy,y1+dx),new PointF(x1+dx,y1+dy),new PointF(x1+dy,y1-dx),new PointF(x0+dy,y0-dx)});return;}
   using(var k=Stroke(n))c.DrawLine(x0+Half,y0+Half,x1+Half,y1+Half,k);}
  public void FillClosedCurve(Brush b,PointF[] p,FillMode m,float tension){
   int n=p.Length;float k=tension/3;
   using(var q=new SKPathBuilder()){q.FillType=m==FillMode.Winding?SKPathFillType.Winding:SKPathFillType.EvenOdd;q.MoveTo(p[0].X,p[0].Y);
   for(int i=0;i<n;i++){PointF o=p[(i+n-1)%n],u=p[i],v=p[(i+1)%n],w=p[(i+2)%n];q.CubicTo(u.X+k*(v.X-o.X),u.Y+k*(v.Y-o.Y),v.X-k*(w.X-u.X),v.Y-k*(w.Y-u.Y),v.X,v.Y);}
   q.Close();using(var r=q.Detach())Path(r,Fill(b));}}
  public void TranslateTransform(float x,float y){c.Translate(x,y);}
  public GraphicsState Save(){return new GraphicsState{Level=c.Save()};}
  public void Restore(GraphicsState s){c.RestoreToCount(s.Level);}
  void Clip(SKPath p,bool fresh){if(fresh)ResetClip();c.Translate(Half,Half);c.ClipPath(p,SKClipOperation.Intersect,false);c.Translate(-Half,-Half);}
  public void SetClip(GraphicsPath p,CombineMode m){using(var q=p.b.Snapshot())Clip(q,m==CombineMode.Replace);}
  public void SetClip(Region r,CombineMode m){Clip(r.p,m==CombineMode.Replace);}
  public void SetClip(RectangleF r){ResetClip();c.ClipRect(new SKRect(r.X+Half,r.Y+Half,r.Right+Half,r.Bottom+Half),SKClipOperation.Intersect,false);}
  public void ExcludeClip(Rectangle r){c.ClipRect(new SKRect(r.Left,r.Top,r.Right,r.Bottom),SKClipOperation.Difference,false);}
  public void ResetClip(){c.RestoreToCount(baseLevel);baseLevel=c.Save();}
  public void DrawImage(Bitmap b,RectangleF to,RectangleF from,GraphicsUnit u){using(var k=new SKPaint{IsAntialias=false})using(var i=SKImage.FromBitmap(b.b))c.DrawImage(i,Sk.R(from),Sk.R(to),new SKSamplingOptions(SKFilterMode.Linear,SKMipmapMode.None),k);}
  public void DrawImage(Bitmap b,float x,float y){DrawImage(b,new RectangleF(x,y,b.Width,b.Height),new RectangleF(0,0,b.Width,b.Height),GraphicsUnit.Pixel);}
  public void DrawImageUnscaled(Bitmap b,int x,int y){DrawImage(b,x,y);}
  public void Dispose(){c.Dispose();}}}
