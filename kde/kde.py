# Crea il sorgente per KDE da quello di Windows, come fa mac/mac.py: ogni modifica al personaggio vale per tutti.
import os
os.chdir(os.path.dirname(os.path.abspath(__file__)))
s = open('../src/PokeCursor.cs', encoding='utf-8-sig').read()


def cut(a, b, new=''):
    """Sostituisce da a (compreso) fino a b (escluso)."""
    global s
    assert s.count(a) >= 1, a
    i = s.index(a)
    s = s[:i] + new + s[s.index(b, i + len(a)):]


def r(a, b, n=1):
    global s
    assert s.count(a) == n, (s.count(a), a)
    s = s.replace(a, b)


cut('// Si compila', 'using System;', '// Creato da kde.py da src/PokeCursor.cs: modificare quello, non questo.\n')
r('class PokeCursor:Form {', 'partial class PokeCursor:Form {')
# Win32: i sostituti, con gli stessi nomi dove possibile, sono in src/Kde.cs.
cut(' const string U="user32.dll"', ' const int N=280')
r(' IntPtr dc=CreateCompatibleDC(zero);\n', '')
cut(' [StructLayout(LayoutKind.Sequential)] struct Device', ' string pref=')
cut(' static bool Desktop(IntPtr h){', ' bool Allowed(')
r('else if(line.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))', 'else if(line!="")')
cut(' EnumWindows(delegate', ' foreach(string entry', ' foreach(string s in Kde.OpenApps)names.Add(s);\n')
cut(' string startFolder=', ' void AddStartOption')
r('"Avvia con Windows"', '"Avvia con KDE"', 2)
cut(' if(String.IsNullOrEmpty(startFolder))', ' }catch(Exception err)', ' ToggleAutoStart();\n')
r(' ShowWindow(Handle,0);', ' ShowPet(false);')
r(' ShowWindow(Handle,8);', ' ShowPet(true);')
cut(' protected override void WndProc', ' Point down,anchor')
cut(" // Windows' own volume", ' void Tick(object sender')
r('Screen.FromHandle(cached==zero?GetForegroundWindow():cached).WorkingArea', 'Kde.ActiveScreen.WorkingArea')
cut(' CI ci=new CI', ' Step(p,k,dt,loading);', ' bool loading=false;Loud(Kde.Volume,Kde.Mute);\n')
cut(' IntPtr b=Compose()', ' protected override void OnShown', ' if(!Present(Compose(),new Point((int)Math.Round(screenX)-Mid,(int)Math.Round(screenY)-Mid)))Close();\n }\n')
cut(' raw=RegisterRawInputDevices', ' menu=new ContextMenuStrip()', ' raw=StartInput();\n')
cut(' var dot=menu.Items.Add("Puntatore laser")', ' menu.Items.Add("Piccolo"', ' AddInputNote();\n')
cut(' [STAThread] static void Main', ' bool first;', ' static void Main(string[] args){\n')
r(' Process.Start(Application.ExecutablePath,"guard "+Process.GetCurrentProcess().Id);\n', '')
r('DeleteDC(m.dc);', 'm.FreePlatform();')
# Stessa immagine con meno lavoro: si guardano solo i pixel attorno al personaggio e all'ombra (Sketch, in src/Kde.cs).
r(' for(int i=0;i<depth.Length;i++){depth[i]=-999;pixels[i]=0;parts[i]=0;}', ' Array.Fill(depth,-999);Array.Clear(pixels);Array.Clear(parts);')
r(' for(int j=0;j<N;j++)for(int i=0;i<N;i++){\n int k=2*j*W+i*2;', ' Sketch();\n for(int j=0;j<N;j++)for(int i=0;i<N;i++){\n if(Empty(j,ref i,dst))continue;\n int k=2*j*W+i*2;')
# Il disegno dei triangoli salta i controlli sugli indici: i limiti sono gia' garantiti dal riquadro del triangolo.
r(' for(int y=top;y<=bottom;y++)for(int x=l,k=y*W+l;x<=r;x++,k++){\n float dx=x-a.x,dy=y-a.y,u=(dx*cy-dy*cx)/det,v=(dy*bx-dx*by)/det,w=1-u-v;',
  ' fixed(float* depth=this.depth)fixed(int* pixels=this.pixels,tex=this.tex)\n for(int y=top;y<=bottom;y++){float dy=y-a.y,ucx=dy*cx,vbx=dy*bx;for(int x=l,k=y*W+l;x<=r;x++,k++){\n float dx=x-a.x,u=(dx*cy-ucx)/det,v=(vbx-dx*by)/det,w=1-u-v;')
r('pixels[k]=-16777216|tex[offset+ty*wide+tx];depth[k]=z;\n }}', 'pixels[k]=-16777216|tex[offset+ty*wide+tx];depth[k]=z;\n }}}')
r(' void DrawMud(bool nap){', ' unsafe void DrawMud(bool nap){')
open('PokeCursor.cs', 'w', encoding='utf-8').write(s)
