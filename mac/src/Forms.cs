// Menu, timer and screens with the names PokeCursor already uses; the real work is in Mac.cs.
using System;using System.Collections.Generic;using System.Drawing;using System.IO;
namespace System.Media{public class SoundPlayer:IDisposable{
 IntPtr snd;public SoundPlayer(MemoryStream m){if(Mac.On)snd=Mac.Sound(m.ToArray());}
 public void PlayLooping(){if(snd!=IntPtr.Zero)Mac.Play(snd,true);}public void Stop(){if(snd!=IntPtr.Zero)Mac.Play(snd,false);}public void Dispose(){Stop();}}}
namespace System.Windows.Forms{
 public enum ToolTipIcon{Warning}
 public class NotifyIcon:IDisposable{public void ShowBalloonTip(int ms,string title,string text,ToolTipIcon i){Mac.Log(text);}public void Dispose(){}}
 public class Form:IDisposable{public virtual void Close(){}public void Dispose(){}}
 public class Timer{public int Interval;}
 public class ToolStripItem:IDisposable{
  internal ToolStripItemCollection owner;public string Text;public bool Enabled=true;public event EventHandler Click;
  internal virtual void Press(){Click?.Invoke(this,EventArgs.Empty);}
  public void Dispose(){owner?.list.Remove(this);}}
 public class ToolStripSeparator:ToolStripItem{}
 public class ToolStripMenuItem:ToolStripItem{
  public ToolStripMenuItem(string t){Text=t;DropDownItems=new ToolStripItemCollection();}
  public ToolStripItemCollection DropDownItems;public bool CheckOnClick;bool on;public event EventHandler CheckedChanged,DropDownOpening;
  public bool Checked{get{return on;}set{if(on==value)return;on=value;CheckedChanged?.Invoke(this,EventArgs.Empty);}}
  internal void Open(){DropDownOpening?.Invoke(this,EventArgs.Empty);}
  internal override void Press(){if(CheckOnClick)Checked=!Checked;base.Press();}}
 public class ToolStripItemCollection{
  internal List<ToolStripItem> list=new List<ToolStripItem>();
  public int Count{get{return list.Count;}}public ToolStripItem this[int i]{get{return list[i];}}
  public void Add(ToolStripItem i){i.owner=this;list.Add(i);}public void Insert(int at,ToolStripItem i){i.owner=this;list.Insert(at,i);}
  public ToolStripItem Add(string t){var i=new ToolStripMenuItem(t);Add(i);return i;}
  public ToolStripItem Add(string t,object image,EventHandler h){var i=Add(t);i.Click+=h;return i;}}
 public class ContextMenuStrip{public ToolStripItemCollection Items=new ToolStripItemCollection();public bool Visible;public event EventHandler Opening;internal void Open(){Opening?.Invoke(this,EventArgs.Empty);}}
 public static class SystemInformation{
  public static Size DragSize{get{return new Size(4,4);}}
  public static Rectangle VirtualScreen{get{var r=Screen.AllScreens[0].Bounds;foreach(var s in Screen.AllScreens)r=Rectangle.Union(r,s.Bounds);return r;}}}
 public class Screen{
  public Rectangle Bounds,WorkingArea;
  static Screen[] all;static long read;
  public static Screen[] AllScreens{get{long now=Environment.TickCount64;if(all==null||now-read>1000&&Mac.On){all=Mac.On?Mac.Screens():Fake();read=now;}return all;}}
  // Tests off the Mac use the same screen the Windows pictures were taken on.
  static Screen[] Fake(){var v=Array.ConvertAll((Environment.GetEnvironmentVariable("SCHERMO")??"1920,1080,1032").Split(','),int.Parse);return new[]{new Screen{Bounds=new Rectangle(0,0,v[0],v[1]),WorkingArea=new Rectangle(0,0,v[0],v[2])}};}
  public static Screen PrimaryScreen{get{return AllScreens[0];}}
  public static Screen FromPoint(Point p){Screen best=null;double d=1e18;foreach(var s in AllScreens){double x=Math.Max(0,Math.Max(s.Bounds.Left-p.X,p.X-s.Bounds.Right+1)),y=Math.Max(0,Math.Max(s.Bounds.Top-p.Y,p.Y-s.Bounds.Bottom+1));if(x*x+y*y<d){d=x*x+y*y;best=s;}}return best;}}}
