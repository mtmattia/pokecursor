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
cut(' const string U="user32.dll"', ' const int N=')
r(' IntPtr dc=CreateCompatibleDC(zero);\n', '')
cut(' [StructLayout(LayoutKind.Sequential)] struct Device', ' string pref=')
cut(' static bool Desktop(IntPtr h){', ' bool Allowed(')
r('else if(line.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))', 'else if(line!="")')
cut(' EnumWindows(delegate', ' foreach(string entry', ' foreach(string s in Kde.OpenApps)names.Add(s);\n')
cut(' string startFolder=', ' void AddStartOption')
r('StartWith="Windows"', 'StartWith="KDE"')
cut(' static IEnumerable<string> Preferred()', ' static readonly int SystemLanguage')
cut(' if(String.IsNullOrEmpty(startFolder))', ' }catch(Exception err)', ' ToggleAutoStart();\n')
r(' ShowWindow(Handle,0);', ' ShowPet(false);')
r(' ShowWindow(Handle,8);', ' ShowPet(true);')
cut(' protected override void WndProc', ' Point down,anchor')
cut(" // Windows' own volume", ' void Tick(object sender')
r('Screen.FromHandle(cached==zero?GetForegroundWindow():cached).WorkingArea', 'Kde.ActiveScreen.WorkingArea')
cut(' CI ci=new CI', ' Step(p,k,dt,loading);', ' bool loading=false;Loud(Kde.Volume,Kde.Mute);overText=MaybeText(p,k);\n')
# Il cursore di testo non si vede: si fa portare solo da cio' che di sicuro non e' una selezione.
r('dragging=!InPortal&&(!Dashing||t-dashAt>dashTime);', 'dragging=((k&1)==0||CanCarry)&&!InPortal&&(!Dashing||t-dashAt>dashTime);')
cut(' bool ok=Load(Compose())', ' protected override void OnShown', ' if(!Present(Compose(),new Point((int)Math.Round(screenX)-Mid,(int)Math.Round(screenY)-Mid)))Close();\n }\n')
cut(' raw=RegisterRawInputDevices', ' menu=new ContextMenuStrip()', ' raw=StartInput();\n')
cut(' var dot=Say(menu.Items.Add(""),"Puntatore laser")', ' SizeMenu();', ' AddInputNote();\n')
cut(' [STAThread] static void Main', ' bool first;', ' static void Main(string[] args){\n')
r(' Process.Start(Application.ExecutablePath,"guard "+Process.GetCurrentProcess().Id);\n', '')
r('DeleteDC(m.dc);', 'm.FreePlatform();')
open('PokeCursor.cs', 'w', encoding='utf-8').write(s)
