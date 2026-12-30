# Builds the Mac source from the Windows one, so that every later change to the character reaches both.
import re,sys
s=open('../src/PokeCursor.cs',encoding='utf-8-sig').read()
def cut(a,b,new,inc=False):
    global s
    assert s.count(a)>=1,a
    i=s.index(a);j=s.index(b,i+len(a));s=s[:i]+new+s[j+(len(b) if inc else 0):]
def r(a,b,n=1):
    global s
    assert s.count(a)==n,(s.count(a),a);s=s.replace(a,b)
cut('// Si compila','using System;','// Made by mac.py from src/PokeCursor.cs: change that one, not this.\n')
r('Application.StartupPath,"modelli"','Path.GetDirectoryName(Mac.Bundle),"modelli"')
r('class PokeCursor:Form {','unsafe class PokeCursor:Form {')
cut(' const string U="user32.dll"',' const int N=',' static short GetAsyncKeyState(int k){return Mac.KeyState(k);}\n')
r(' IntPtr dc=CreateCompatibleDC(zero);\n','')
cut(' [StructLayout(LayoutKind.Sequential)] struct Device',' string pref=','')
r(' IntPtr cached;\n','')
cut(' static bool Desktop(IntPtr h){',' bool Allowed(','')
r('line.EndsWith(".exe"','line.EndsWith(".app"')
cut(' EnumWindows(delegate',' foreach(string entry',' foreach(string name in Mac.Apps())names.Add(name);\n')
cut(' string startFolder=',' void AddStartOption','')
r('"Avvia con Windows"','"Avvia con il Mac"',2)
r('try{start.Checked=AutoStart();','try{start.Checked=Mac.AutoStart;')
cut(' if(String.IsNullOrEmpty(startFolder))',' }catch(Exception err)',' Mac.AutoStart=!Mac.AutoStart;\n')
cut('{MessageBox.Show(err.Message','\n','{Mac.Log("avvio automatico: "+err.Message);}')
cut(' IntPtr h=GetForegroundWindow();',' bool show=Allowed',' if(!menu.Visible){string app=Mac.FrontApp(t);if(app!=null)focused=app;}\n')
r(' ShowWindow(Handle,0);if(laser){Restore();laser=false;}',' Mac.Show(false);')
r(' ShowWindow(Handle,8);if(wantLaser)laser=Laser();}',' Mac.Show(true);}')
r('desktopOnly,hidden,wantLaser=true,parked','desktopOnly,hidden,parked')
r(' int pressed,wheel;\n protected override',' internal int pressed,wheel;\n protected override')
cut(' protected override void WndProc',' Point down,anchor','')
r('muted,raw;','muted;')
r(' bool laser;\n','')
r(' void KeyEvent(int code',' internal void KeyEvent(int code')
r('path.AddString("Z",FontFamily.GenericSansSerif,1,10+9*v,new PointF(px+6+13*v+3*S(t*3+i),Mid-15-36*v),StringFormat.GenericDefault);','path.AddZ(10+9*v,new PointF(px+6+13*v+3*S(t*3+i),Mid-15-36*v));')
cut(' using(var picker=new ColorDialog',' }});}',' Mac.PickColor(colors[6,j],v=>{colors[6,j]=v;SetSkin(6,true);});\n');r(' }});}\n edit.DropDownItems',' });}\n edit.DropDownItems')
cut(" // Windows' own volume",' void Tick(object sender','')
cut(' void Tick(object sender','\n [STAThread]',r'''
 internal int Frames;internal int PosX{get{return (int)x;}}internal int PosY{get{return (int)y;}}
 internal void Tick(object sender,EventArgs e){
 t=watch.Elapsed.TotalSeconds;double dt=Math.Min(.08,t-last);last=t;
 Point p=Mac.Pointer();int fresh=Mac.NewClicks();
 if(!Visibility(p)){Mac.Every(75);return;}
 pressed|=fresh;
 int k=(GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?2:0)|(GetAsyncKeyState(4)<0?4:0);
 if(keyActivity||parked)Parking(p,k,Mac.WritingArea());
 overText=Mac.TextBar(t);
 {bool off;float v=Mac.Volume(t,out off);if(v>-2)Loud(v,off);}
 Step(p,k,dt,false);
 Mac.Every(!Speaking&&doze>.998f&&rest>5.5?40:16);
 Mac.Present(Compose(),(int)Math.Round(screenX)-Mid,(int)Math.Round(screenY)-Mid);Frames++;
 }
 public override void Close(){if(motor!=null)motor.Stop();Environment.Exit(0);}
 internal ToolStripItemCollection MenuItems{get{return menu.Items;}}
 ToolStripMenuItem allow;
 internal void OpenMenu(){menu.Open();allow.Enabled=!Mac.KeysAllowed;allow.Text=Mac.KeysAllowed?"Tastiera collegata":"Permetti la tastiera...";}
 internal void MenuShown(bool on){menu.Visible=on;}
 internal void Begin(){
 prev=Mac.Pointer();oldX=x=prev.X-48;oldY=y=prev.Y;motor=Purr();
 menu=new ContextMenuStrip();Configure();AddStartOption();SkinMenu();CharacterMenu();
 var audio=new ToolStripMenuItem("Suono delle fusa"){Checked=true,CheckOnClick=true};
 audio.CheckedChanged+=delegate{muted=!audio.Checked;if(muted)motor.Stop();};menu.Items.Add(audio);
 allow=new ToolStripMenuItem("Permetti la tastiera...");allow.Click+=delegate{Mac.Open("x-apple.systempreferences:com.apple.preference.security?Privacy_ListenEvent");};menu.Items.Add(allow);
 menu.Items.Add("Piccolo",null,delegate{idle=t;zoom=.95f;});
 menu.Items.Add("Normale",null,delegate{idle=t;zoom=1.27f;});
 menu.Items.Add("Grande",null,delegate{idle=t;zoom=1.55f;});
 menu.Items.Add("Esci",null,delegate{Close();});
 }
''')
i=s.index(' [STAThread] static void Main');s=s[:i]
s+='''
 static void Main(string[] args){
 if(!Mac.On){Console.WriteLine("Questa versione gira solo su Mac.");return;}
 try{
 string dir=Path.GetDirectoryName(new PokeCursor().pref);Directory.CreateDirectory(dir);
 FileStream one;try{one=new FileStream(Path.Combine(dir,"aperto.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}catch(IOException){return;}
 Mac.Run(new PokeCursor(),N,args.Length>0&&args[0]=="test");GC.KeepAlive(one);
 }catch(Exception e){Mac.Log("avvio: "+e);Console.Error.WriteLine(e);Environment.Exit(1);}}
}
'''
open('PokeCursor.cs','w',encoding='utf-8').write(s)
