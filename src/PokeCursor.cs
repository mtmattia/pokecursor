// Si compila con compila.ps1.
using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Threading;
class PokeCursor:Form {
 const string U="user32.dll", G="gdi32.dll";
 [DllImport(U)] static extern bool SetProcessDPIAware();
 [DllImport(U)] static extern short GetAsyncKeyState(int k);
 [DllImport(U)] static extern bool UpdateLayeredWindow(IntPtr w,IntPtr d,ref Point p,ref Size s,IntPtr src,ref Point o,int key,ref int blend,int flags);
 [DllImport(G)] static extern IntPtr CreateCompatibleDC(IntPtr d);
 [DllImport(G)] static extern IntPtr SelectObject(IntPtr d,IntPtr b);
 [DllImport(G)] static extern bool DeleteObject(IntPtr b);
 [DllImport(G)] static extern bool DeleteDC(IntPtr b);
 [DllImport(U)] static extern bool SetSystemCursor(IntPtr h,int id);
 [DllImport(U)] static extern bool SystemParametersInfo(int a,int b,IntPtr c,int d);
 [DllImport(U)] static extern IntPtr CreateIconIndirect(ref Info i);
 [DllImport(G)] static extern IntPtr CreateBitmap(int w,int h,int planes,int bits,byte[] buf);
 struct Info{public int icon,x,y;public IntPtr mask,color;}
 static IntPtr zero=IntPtr.Zero;
 [DllImport(G)] static extern IntPtr CreateDIBSection(IntPtr d,int[] info,uint usage,out IntPtr bits,IntPtr section,uint offset);
 [DllImport("kernel32.dll",EntryPoint="RtlMoveMemory")] static extern void CopyMemory(IntPtr to,IntPtr from,IntPtr bytes);
 // One surface for the whole run, already in dc: a new system bitmap for every frame was slow.
 IntPtr surface,surfaceBits;
 bool Load(Bitmap image){
 if(surface==zero){
 surface=CreateDIBSection(dc,new[]{40,N,-N,1|32<<16,0,0,0,0,0,0,0},0,out surfaceBits,zero,0); // 32 bits, first row on top
 if(surface==zero)return false;
 SelectObject(dc,surface);}
 var d=image.LockBits(new Rectangle(0,0,N,N),ImageLockMode.ReadOnly,PixelFormat.Format32bppPArgb);
 for(int y=0;y<N;y++)CopyMemory(new IntPtr(surfaceBits.ToInt64()+4L*N*y),new IntPtr(d.Scan0.ToInt64()+(long)d.Stride*y),(IntPtr)(4*N));
 image.UnlockBits(d);return true;}
 static void Restore(){SystemParametersInfo(0x57,0,zero,0);}
 static bool Laser(){
 using(Bitmap b=new Bitmap(32,32,PixelFormat.Format32bppPArgb)){
 using(Graphics g=Graphics.FromImage(b)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 g.FillEllipse(Brushes.Black,9,9,14,14);g.FillEllipse(Brushes.White,11,11,10,10);}
 Info i=new Info{x=16,y=16,color=b.GetHbitmap(Color.FromArgb(0)),mask=CreateBitmap(32,32,1,1,new byte[128])};
 IntPtr h=CreateIconIndirect(ref i);DeleteObject(i.mask);DeleteObject(i.color);
 return h!=zero && SetSystemCursor(h,32512);}
 }
 protected override bool ShowWithoutActivation{get{return true;}}
 protected override CreateParams CreateParams{get{var c=base.CreateParams;c.ExStyle|=0x80800A8;return c;}}
 const int N=380,Mid=N/2;
 Bitmap frame=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
 IntPtr dc=CreateCompatibleDC(zero);
 NotifyIcon tray=new NotifyIcon();
 System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer{Interval=15};
 Stopwatch watch=Stopwatch.StartNew();
 double x,y,t,last,phase,stamp=-10,idle,speed;
 int action,keys;
 [StructLayout(LayoutKind.Sequential)] struct Device{public ushort page,usage;public uint flags;public IntPtr target;}
 [StructLayout(LayoutKind.Sequential)] struct CI{public int size,flags;public IntPtr cursor;public Point pt;}
 [DllImport(U)] static extern bool RegisterRawInputDevices(Device[] d,uint n,uint cb);
 [DllImport(U)] static extern uint GetRawInputData(IntPtr h,uint cmd,byte[] buf,ref uint size,uint header);
 [DllImport(U)] static extern bool GetCursorInfo(ref CI info);
 [DllImport(U)] static extern IntPtr LoadCursor(IntPtr h,IntPtr id);
 IntPtr wait=LoadCursor(zero,(IntPtr)32514),working=LoadCursor(zero,(IntPtr)32650);
 byte[] packet=new byte[128];
 [DllImport(U)] static extern IntPtr GetForegroundWindow();
 [DllImport(U)] static extern IntPtr GetShellWindow();
 [DllImport(U)] static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport(U,CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr h,System.Text.StringBuilder buf,int size);
 [DllImport(U)] static extern bool IsWindowVisible(IntPtr hwnd);
 [DllImport(U)] static extern bool ShowWindow(IntPtr hwnd,int cmd);
 [DllImport(U)] static extern int GetWindowTextLength(IntPtr hwnd);
 delegate bool EachWindow(IntPtr h,IntPtr data);
 [DllImport(U)] static extern bool EnumWindows(EachWindow cb,IntPtr data);
 readonly int self=Process.GetCurrentProcess().Id;
 string pref=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PokeCursor","app.txt");
 SortedSet<string> disabled=new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
 bool desktopOnly,hidden,wantLaser=true,parked,keyActivity;
 Point corner;
 IntPtr cached;
 string focused="";
 // ---- Languages: the menu and the messages follow the choice in the menu or, without one, the language of the system: English when it is not one of these.
 // L looks a text up by its Italian words; add a language as one more column here and in Languages.
 const string StartWith="Windows";
 static readonly string[] Languages={"it","en","fr","de","es","zh","ja"};
 static readonly string[,] Words={
 {"Personaggio","Character","Personnage","Figur","Personaje","角色","キャラクター"},
 {"Gatto","Cat","Chat","Katze","Gato","猫","ネコ"},
 {"Solo desktop","Desktop only","Bureau uniquement","Nur Desktop","Solo escritorio","仅桌面","デスクトップのみ"},
 {"App abilitate","Enabled apps","Applications activées","Aktivierte Apps","Aplicaciones activadas","启用的应用","有効なアプリ"},
 {"App aperte","Open apps","Applications ouvertes","Geöffnete Apps","Aplicaciones abiertas","打开的应用","開いているアプリ"},
 {"Nessuna app aperta","No open apps","Aucune application ouverte","Keine geöffneten Apps","Ninguna aplicación abierta","没有打开的应用","開いているアプリはありません"},
 {"Riabilita tutte le app","Re-enable all apps","Réactiver toutes les applications","Alle Apps wieder aktivieren","Reactivar todas las aplicaciones","重新启用所有应用","すべてのアプリを再び有効にする"},
 {"Avvia con {0}","Start with {0}","Démarrer avec {0}","Mit {0} starten","Iniciar con {0}","随 {0} 启动","{0} と同時に起動"},
 {"Skin","Skin","Pelage","Fell","Pelaje","毛色","毛色"},
 {"Nero originale","Original black","Noir d'origine","Original-Schwarz","Negro original","经典黑色","オリジナルの黒"},
 {"Bianco","White","Blanc","Weiß","Blanco","白色","白"},
 {"Rosso tigrato","Orange tabby","Roux tigré","Rot getigert","Naranja atigrado","橘色虎斑","茶トラ"},
 {"Siamese","Siamese","Siamois","Siam","Siamés","暹罗","シャム"},
 {"Bianco e nero","Black and white","Noir et blanc","Schwarz-weiß","Blanco y negro","黑白","白黒"},
 {"Calico tricolore","Calico","Calico tricolore","Dreifarbig (Calico)","Calicó tricolor","三花","三毛"},
 {"Personalizzata","Custom","Personnalisé","Benutzerdefiniert","Personalizado","自定义","カスタム"},
 {"Modifica personalizzata","Edit custom","Modifier le pelage personnalisé","Eigenes Fell bearbeiten","Editar personalizado","编辑自定义毛色","カスタムを編集"},
 {"Pelo","Fur","Poils","Fell","Pelo","毛","毛"},
 {"Occhi","Eyes","Yeux","Augen","Ojos","眼睛","目"},
 {"Contorno","Outline","Contour","Umriss","Contorno","轮廓","輪郭"},
 {"Ripristina colori","Reset colours","Rétablir les couleurs","Farben zurücksetzen","Restablecer colores","恢复默认颜色","色を元に戻す"},
 {"Suono delle fusa","Purring sound","Son du ronronnement","Schnurrgeräusch","Sonido del ronroneo","呼噜声","ゴロゴロ音"},
 {"Puntatore laser","Laser pointer","Pointeur laser","Laserpointer","Puntero láser","激光笔","レーザーポインター"},
 {"Piccolo","Small","Petit","Klein","Pequeño","小","小"},
 {"Normale","Normal","Normal","Normal","Normal","中","中"},
 {"Grande","Large","Grand","Groß","Grande","大","大"},
 {"Lingua (Language)","Language","Langue (Language)","Sprache (Language)","Idioma (Language)","语言 (Language)","言語 (Language)"},
 {"Automatica (lingua del sistema)","Automatic (system language)","Automatique (langue du système)","Automatisch (Systemsprache)","Automático (idioma del sistema)","自动（系统语言）","自動（システムの言語）"},
 {"Esci","Quit","Quitter","Beenden","Salir","退出","終了"},
 {"Clic e tasti collegati","Clicks and keys connected","Clics et touches connectés","Klicks und Tasten verbunden","Clics y teclas conectados","点击和按键已连接","クリックとキー入力は有効です"},
 {"Clic e tasti spenti: serve il gruppo input","Clicks and keys off: the input group is needed","Clics et touches désactivés : groupe input requis","Klicks und Tasten aus: Gruppe input erforderlich","Clics y teclas desactivados: se necesita el grupo input","点击和按键未启用：需要 input 用户组","クリックとキー入力は無効です（input グループが必要）"},
 {"Nessun mouse o tastiera","No mouse or keyboard","Aucune souris ni aucun clavier","Keine Maus oder Tastatur","Ningún ratón ni teclado","没有鼠标或键盘","マウスやキーボードがありません"},
 {"Permetti la tastiera...","Allow the keyboard...","Autoriser le clavier...","Tastatur erlauben...","Permitir el teclado...","允许使用键盘...","キーボードを許可..."},
 {"Tastiera collegata","Keyboard connected","Clavier connecté","Tastatur verbunden","Teclado conectado","键盘已连接","キーボードは接続済みです"},
 {"Impossibile salvare le preferenze delle app.","Could not save the app preferences.","Impossible d'enregistrer les préférences des applications.","Die App-Einstellungen konnten nicht gespeichert werden.","No se pudieron guardar las preferencias de las aplicaciones.","无法保存应用偏好设置。","アプリの設定を保存できませんでした。"},
 {"Impossibile salvare le scelte del menu.","Could not save the menu choices.","Impossible d'enregistrer les choix du menu.","Die Menüauswahl konnte nicht gespeichert werden.","No se pudieron guardar las opciones del menú.","无法保存菜单选项。","メニューの選択を保存できませんでした。"},
 {"Impossibile salvare la skin.","Could not save the skin.","Impossible d'enregistrer le pelage.","Das Fell konnte nicht gespeichert werden.","No se pudo guardar el pelaje.","无法保存毛色。","毛色を保存できませんでした。"},
 {"Impossibile salvare il personaggio.","Could not save the character.","Impossible d'enregistrer le personnage.","Die Figur konnte nicht gespeichert werden.","No se pudo guardar el personaje.","无法保存角色。","キャラクターを保存できませんでした。"},
 {"{0}: modello non valido ({1})","{0}: invalid model ({1})","{0} : modèle non valide ({1})","{0}: ungültiges Modell ({1})","{0}: modelo no válido ({1})","{0}：模型无效（{1}）","{0}：モデルが無効です（{1}）"},
 {"numero fuori misura","number out of range","nombre hors limites","Zahl außerhalb des Bereichs","número fuera de rango","数值超出范围","数値が範囲外"},
 {"file mancante o incompleto","missing or incomplete file","fichier manquant ou incomplet","Datei fehlt oder ist unvollständig","archivo ausente o incompleto","文件缺失或不完整","ファイルがないか不完全"},
 {"scheletro","skeleton","squelette","Skelett","esqueleto","骨架","スケルトン"},
 {"osso di un vertice","bone of a vertex","os d'un sommet","Knochen eines Eckpunkts","hueso de un vértice","顶点的骨骼","頂点のボーン"},
 {"materiale o texture di un vertice","material or texture of a vertex","matériau ou texture d'un sommet","Material oder Textur eines Eckpunkts","material o textura de un vértice","顶点的材质或纹理","頂点のマテリアルまたはテクスチャ"},
 {"triangolo","triangle","triangle","Dreieck","triángulo","三角形","三角形"},
 {"texture","texture","texture","Textur","textura","纹理","テクスチャ"},
 {"Cartella Esecuzione automatica non disponibile.","The Startup folder is not available.","Le dossier Démarrage n'est pas disponible.","Der Autostart-Ordner ist nicht verfügbar.","La carpeta Inicio no está disponible.","“启动”文件夹不可用。","スタートアップ フォルダーを利用できません。"},
 {"Esiste un altro collegamento PokeCursor in Esecuzione automatica.","There is another PokeCursor shortcut in the Startup folder.","Un autre raccourci PokeCursor existe déjà dans le dossier Démarrage.","Im Autostart-Ordner gibt es bereits eine andere PokeCursor-Verknüpfung.","Ya existe otro acceso directo de PokeCursor en la carpeta Inicio.","“启动”文件夹中已有另一个 PokeCursor 快捷方式。","スタートアップに別の PokeCursor のショートカットがあります。"},
 {"Il collegamento non risulta attivo.","The shortcut does not appear to be active.","Le raccourci ne semble pas actif.","Die Verknüpfung ist offenbar nicht aktiv.","El acceso directo no parece estar activo.","快捷方式似乎未生效。","ショートカットが有効になっていないようです。"},
 {"Esiste un altro avvio automatico: ","There is another autostart entry: ","Un autre démarrage automatique existe déjà : ","Es gibt bereits einen anderen Autostart-Eintrag: ","Ya existe otro inicio automático: ","已有另一个自动启动项：","別の自動起動の設定があります："}};
 static IEnumerable<string> Preferred(){yield return System.Globalization.CultureInfo.CurrentUICulture.Name;}
 static readonly int SystemLanguage=FindLanguage();
 static int FindLanguage(){
 try{foreach(string name in Preferred()){
 int at=Array.IndexOf(Languages,name.Split('-','_','.','@')[0].ToLowerInvariant());
 if(at>=0)return at;}}catch(Exception){}
 return 1;}
 static Dictionary<string,string> words=FindWords(SystemLanguage);
 static Dictionary<string,string> FindWords(int language){
 var d=new Dictionary<string,string>();
 for(int i=0;i<Words.GetLength(0);i++)d.Add(Words[i,0],Words[i,language]);
 return d;}
 static string L(string italian){string s;return words.TryGetValue(italian,out s)?s:italian;}
 // The entries of the menu, to write them again when the language changes.
 readonly Dictionary<ToolStripItem,string[]> labels=new Dictionary<ToolStripItem,string[]>();
 static string Label(string[] of){return String.Format(L(of[0]),StartWith)+of[1];}
 T Say<T>(T item,string italian,string after="") where T:ToolStripItem{
 var of=new[]{italian,after};labels[item]=of;item.Text=Label(of);return item;}
 int language=-1; // -1: the one of the system
 void SetLanguage(int id){
 language=id;words=FindWords(id<0?SystemLanguage:id);
 foreach(var one in labels)one.Key.Text=Label(one.Value);}
 void LanguageMenu(){
 var all=Say(new ToolStripMenuItem(""),"Lingua (Language)");
 int[] ids={-1,1,0,2,3,4,5,6};string[] names={"","English","Italiano","Français","Deutsch","Español","简体中文","日本語"};
 var items=new ToolStripMenuItem[ids.Length];
 for(int i=0;i<ids.Length;i++){
 int at=i;items[i]=new ToolStripMenuItem(names[i]){Checked=language==ids[i]};
 if(i==0)Say(items[i],"Automatica (lingua del sistema)");
 items[i].Click+=delegate{SetLanguage(ids[at]);for(int j=0;j<items.Length;j++)items[j].Checked=j==at;SaveChoices();};
 all.DropDownItems.Add(items[i]);}
 menu.Items.Add(all);}
 ContextMenuStrip menu;
 ToolStripMenuItem apps,only;
 static bool Desktop(IntPtr h){
 if(h==GetShellWindow())return true;
 var buf=new System.Text.StringBuilder(128);GetClassName(h,buf,128);
 string c=buf.ToString();return c=="Progman"||c=="WorkerW"||c=="SHELLDLL_DefView";}
 string App(IntPtr h){
 if(Desktop(h))return "";
 uint id;GetWindowThreadProcessId(h,out id);
 if(id==0||id==self)return null;
 try{using(Process proc=Process.GetProcessById((int)id))return proc.ProcessName+".exe";}catch(Exception){return null;}}
 bool Allowed(string name){return name==""||(!desktopOnly&&!disabled.Contains(name));}
 void ReadPrefs(){
 try{if(File.Exists(pref))foreach(string line in File.ReadAllLines(pref)){
 if(line=="@desktop")desktopOnly=true;
 else if(line.EndsWith(".exe",StringComparison.OrdinalIgnoreCase))disabled.Add(line);
 }}catch(IOException){}catch(UnauthorizedAccessException){}}
 void SavePrefs(){
 try{Directory.CreateDirectory(Path.GetDirectoryName(pref));var lines=new List<string>(disabled);
 if(desktopOnly)lines.Insert(0,"@desktop");
 File.WriteAllLines(pref+".new",lines.ToArray());
 if(File.Exists(pref))File.Replace(pref+".new",pref,null);else File.Move(pref+".new",pref);}
 catch(Exception){tray.ShowBalloonTip(3000,"PokeCursor",L("Impossibile salvare le preferenze delle app."),ToolTipIcon.Warning);}}
 void ListApps(){
 while(apps.DropDownItems.Count>0)apps.DropDownItems[0].Dispose();
 var names=new SortedSet<string>(disabled,StringComparer.OrdinalIgnoreCase);
 EnumWindows(delegate(IntPtr h,IntPtr data){
 if(IsWindowVisible(h)&&GetWindowTextLength(h)>0){
 string name=App(h);if(!String.IsNullOrEmpty(name))names.Add(name);}
 return true;},zero);
 foreach(string entry in names){
 string file=entry;
 var item=new ToolStripMenuItem(file.Replace("&","&&")){CheckOnClick=true,Checked=!disabled.Contains(file)};
 item.Click+=delegate{if(item.Checked)disabled.Remove(file);else disabled.Add(file);SavePrefs();};
 apps.DropDownItems.Add(item);}
 if(names.Count==0)apps.DropDownItems.Add(L("Nessuna app aperta")).Enabled=false;
 }
 string startFolder=Environment.GetFolderPath(Environment.SpecialFolder.Startup);
 string StartLink {get{return Path.Combine(startFolder,"PokeCursor.lnk");}}
 bool AutoStart(){
 if(!File.Exists(StartLink))return false;
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(StartLink);
 return String.Equals((string)link.TargetPath,Application.ExecutablePath,StringComparison.OrdinalIgnoreCase);
 }
 void AddStartOption(){
 var start=Say(new ToolStripMenuItem(""),"Avvia con {0}");
 EventHandler refresh=delegate{
 try{start.Checked=AutoStart();start.Enabled=true;}
 catch(Exception){start.Enabled=false;}
 };
 refresh(this,EventArgs.Empty);
 menu.Opening+=delegate{refresh(this,EventArgs.Empty);};
 start.Click+=delegate{
 try{
 if(String.IsNullOrEmpty(startFolder))throw new IOException(L("Cartella Esecuzione automatica non disponibile."));
 if(AutoStart())File.Delete(StartLink);
 else {
 if(File.Exists(StartLink))throw new IOException(L("Esiste un altro collegamento PokeCursor in Esecuzione automatica."));
 dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));
 dynamic link=shell.CreateShortcut(StartLink);
 link.TargetPath=Application.ExecutablePath;
 link.WorkingDirectory=Application.StartupPath;
 link.IconLocation=Application.ExecutablePath+",0";
 link.Save();
 if(!AutoStart())throw new IOException(L("Il collegamento non risulta attivo."));
 }
 }catch(Exception err){MessageBox.Show(err.Message,start.Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
 refresh(this,EventArgs.Empty);
 };
 menu.Items.Add(start);
 }
 void Configure(){
 ReadPrefs();ReadChoices();
 only=Say(new ToolStripMenuItem(""){CheckOnClick=true,Checked=desktopOnly},"Solo desktop");
 apps=Say(new ToolStripMenuItem(""){Enabled=!desktopOnly},"App abilitate");
 only.Click+=delegate{desktopOnly=only.Checked;apps.Enabled=!desktopOnly;SavePrefs();};
 apps.DropDownOpening+=delegate{ListApps();};
 apps.DropDownItems.Add(L("App aperte"));
 menu.Items.Add(only);menu.Items.Add(apps);
 Say(menu.Items.Add("",null,delegate{only.Checked=desktopOnly=false;apps.Enabled=true;disabled.Clear();SavePrefs();}),"Riabilita tutte le app");
 menu.Items.Add(new ToolStripSeparator());
 }
 bool Visibility(Point p){
 IntPtr h=GetForegroundWindow();
 if(h!=zero && h!=cached && !menu.Visible){
 string app=App(h);if(app!=null){focused=app;cached=h;}}
 bool show=Allowed(focused);
 if(hidden==show){
 hidden=!show;parked=false;
 if(hidden){
 ShowWindow(Handle,0);if(laser){Restore();laser=false;}
 if(motor!=null)motor.Stop();purring=false;
 stamp=crash=purrEnd=waitUntil=-10;dragging=balled=false;spin=spinGoal=spinRate=0;
 }else{
 oldX=x=p.X-48*zoom;oldY=y=p.Y;prev=p;idle=t;
 ShowWindow(Handle,8);if(wantLaser)laser=Laser();}
 }
 if(hidden){wary=false;approach=retreatLeft=0;timer.Interval=75;keys=wheel=pressed=0;keyActivity=false;mode=0;pace=new Channel();rest=0;rubAt=backAt=-10;makeRoom=false;portalAt=pendingAt=dashAt=swatUntil=-10;return false;}
 return true;}
 // Imaginary keyboard: 5 rows of 12 keys, seen from the character's side.
 const int Cols=12,Slots=60,Space=53;
 double[] keyAt=NewTimes(),keySeen=NewTimes();
 bool[] keyHeld=new bool[Slots];
 double lastKey=-10;
 bool quietKeys; // tests only
 int lastPaw;
 int[] pawKey={27,32};
 double[] tapAt={-10,-10};
 Channel typeC;Channel[] pawU=new Channel[2],pawV=new Channel[2],tapC=new Channel[2];
 float typing;bool seated;
 static double[] NewTimes(){var a=new double[Slots];for(int i=0;i<Slots;i++)a[i]=-10;return a;}
 // Scan codes describe where a key is, whatever the language of the layout.
 static int Slot(int c,bool extended){
 if(extended){
 if(c==0x1c)return 35;if(c==0x1d)return 59;if(c==0x38)return 57;if(c==0x5b)return 49;if(c==0x5c)return 58;
 if(c==0x48)return 47;if(c==0x4b)return 57;if(c==0x50)return 58;if(c==0x4d)return 59;
 return c==0x35?46:c==0x47||c==0x49||c==0x52?11:23;}
 if(c>=2&&c<=13)return c-2;
 if(c>=0x10&&c<=0x1b)return 12+c-0x10;
 if(c>=0x1e&&c<=0x28)return 24+c-0x1e;
 if(c>=0x2c&&c<=0x35)return 37+c-0x2c;
 if(c>=0x3b&&c<=0x44)return c-0x3b;
 if(c>=0x47&&c<=0x49)return 9+c-0x47;
 if(c>=0x4b&&c<=0x4d)return 21+c-0x4b;
 if(c>=0x4f&&c<=0x51)return 33+c-0x4f;
 switch(c){
 case 1:case 0x29:return 0;case 0x0e:case 0x57:case 0x58:case 0x4a:case 0x37:return 11;
 case 0x0f:return 12;case 0x4e:return 23;case 0x3a:return 24;case 0x1c:case 0x2b:return 35;
 case 0x2a:case 0x56:return 36;case 0x36:return 47;case 0x1d:return 48;case 0x38:return 50;
 case 0x39:return Space;case 0x52:return 57;case 0x53:return 58;}
 return -1;}
 int[] keyCode=new int[Slots];
 // Windows repeats only the last key held, so after a moment the key itself is asked whether it is still down.
 bool Held(int s){return s>=0&&keyHeld[s]&&(quietKeys||t-keySeen[s]<.7||keyCode[s]>0&&GetAsyncKeyState(keyCode[s])<0);}
 // Each paw prefers its own half; when it is already holding a key the other paw takes the new one.
 void Press(int s,int paw){
 int other=1-paw;
 if(pawKey[paw]!=s&&Held(pawKey[paw])&&(pawKey[other]==s||!Held(pawKey[other])))paw=other;
 other=1-paw;pawKey[paw]=s;tapAt[paw]=t;lastPaw=paw;
 // Never with crossed arms: the left paw keeps the key further left.
 if(pawKey[other]!=s&&Held(pawKey[other])&&KeyU(pawKey[0])>KeyU(pawKey[1])+.01){
 int k=pawKey[0];pawKey[0]=pawKey[1];pawKey[1]=k;double a=tapAt[0];tapAt[0]=tapAt[1];tapAt[1]=a;lastPaw=other;}}
 void KeyEvent(int code,bool extended,bool pressedNow,int vk=0){
 // Volume, music and browser keys are not writing.
 if(vk>=0xa6&&vk<=0xb7)return;
 int s=Slot(code,extended);
 if(!pressedNow){if(s>=0)keyHeld[s]=false;return;}
 bool repeat=Held(s);
 // Shortcuts are not writing: it takes a few plain keys in a row to call the character to the desk.
 bool plain=!(code==0x2a||code==0x36||code==0x1d||code==0x38||extended&&(code==0x5b||code==0x5c))&&(quietKeys||GetAsyncKeyState(0x11)>=0&&GetAsyncKeyState(0x12)>=0&&GetAsyncKeyState(0x5b)>=0);
 if(plain&&!repeat){if(t-burstAt>1.6)burst=0;burst++;burstAt=t;}
 if(parked||burst>=3)keyActivity=true;
 lastKey=t;
 if(s<0)return;
 keyHeld[s]=true;keySeen[s]=t;keyCode[s]=vk;
 if(repeat)return;
 keyAt[s]=t;
 Press(s,s==Space?1-lastPaw:s%Cols<Cols/2?0:1);}
 bool AtDesk{get{return parked&&!InPortal&&Math.Abs(corner.X-x)<14*zoom&&Math.Abs(corner.Y-y)<14*zoom;}}
 // paw 0 is the character's left one.
 void Typing(double dt){
 // It sits down at the keyboard only once it has turned towards it.
 bool ready=AtDesk&&(typing>.05f||Math.Abs(Ang(.48-yaw))<.3);
 for(int s=0;s<Slots;s++)if(keyHeld[s]){
 if(!Held(s)){keyHeld[s]=false;continue;}
 lastKey=t;
 // A key still down that no paw is on goes to the first paw that gets free.
 if(pawKey[0]!=s&&pawKey[1]!=s)for(int i=0;i<2;i++)if(!Held(pawKey[i])&&t-tapAt[i]>.12){Press(s,i);break;}}
 seated=ready&&t-lastKey<3;
 typing=typeC.To(ready&&t-lastKey<2.2?1:0,18,dt);
 // On neighbouring keys the two paws open a little, or they would look like a single one.
 double ul=KeyU(pawKey[0]),ur=KeyU(pawKey[1]);
 if(pawKey[0]!=pawKey[1]&&Held(pawKey[0])&&Held(pawKey[1])&&ur-ul<.46){
 double mid=Math.Max(-.77,Math.Min(.77,(ul+ur)/2));ul=mid-.23;ur=mid+.23;}
 for(int i=0;i<2;i++){
 int s=pawKey[i];double a=t-tapAt[i];
 pawU[i].To(i==0?ul:ur,75,dt);pawV[i].To((s/Cols+.5)/5,75,dt);
 bool down=a<.075||Held(s);
 tapC[i].To(down?1:0,down?95:42,dt);}
 }
 static double KeyU(int s){return s==Space?0:(s%Cols+.5)/Cols*2-1;}
 float deskY,deskZ,deskWidth,deskDepth=11,deskRise=6;
 // u: left to right for the character. v: 0 = far row (numbers), 1 = space bar.
 V Desk(double u,double v,float up){
 return new V((float)(-u*deskWidth),(float)(deskY+(1-v)*deskDepth),(float)(deskZ+v*deskRise)+up);}
 void Quad(V a,V b,V c,V d,int color){Tri(a,b,c,color);Tri(a,c,d,color);}
 V Screen2(V p){p=World(p.x,p.y,p.z);float k=zoom*2;return new V(N+p.x*k,N+(p.y*ca-p.z*sa+19)*k,(p.y*sa+p.z*ca)*k);}
 void Tri(V a,V b,V c,int color){
 a=Screen2(a);b=Screen2(b);c=Screen2(c);
 float bx=b.x-a.x,by=b.y-a.y,cx=c.x-a.x,cy=c.y-a.y,det=bx*cy-cx*by;
 if(Math.Abs(det)<.001f)return;
 int l=Math.Max(0,(int)Math.Min(a.x,Math.Min(b.x,c.x))),r=Math.Min(W-1,(int)Math.Max(a.x,Math.Max(b.x,c.x)));
 int top=Math.Max(0,(int)Math.Min(a.y,Math.Min(b.y,c.y))),bottom=Math.Min(W-1,(int)Math.Max(a.y,Math.Max(b.y,c.y)));
 Used(l,r,top,bottom);
 for(int y=top;y<=bottom;y++)for(int x=l,i=y*W+l;x<=r;x++,i++){
 float dx=x-a.x,dy=y-a.y,u=(dx*cy-dy*cx)/det,v=(dy*bx-dx*by)/det;
 if(u<-.0001f||v<-.0001f||u+v>1.0001f)continue;
 float z=a.z+(b.z-a.z)*u+(c.z-a.z)*v;
 if(z<=depth[i])continue;
 depth[i]=z;pixels[i]=-16777216|color;}}
 static int Mix(int a,int b,float f){
 int r=(int)((a>>16&255)*(1-f)+(b>>16&255)*f),g=(int)((a>>8&255)*(1-f)+(b>>8&255)*f),l=(int)((a&255)*(1-f)+(b&255)*f);
 return r<<16|g<<8|l;}
 void DrawKeyboard(){
 float grow=Ease(typing);
 if(grow<.04f)return;
 float full=deskWidth;deskWidth*=grow;
 const double E=1.07;
 V a=Desk(-E,-.07,0),b=Desk(E,-.07,0),c=Desk(E,1.07,0),d=Desk(-E,1.07,0);
 V A=a,B=b,C2=c,D=d;A.z=B.z=C2.z=D.z=Math.Max(0,deskZ-2.2f);
 Quad(a,b,c,d,0x39404f);Quad(a,b,B,A,0x232936);Quad(b,c,C2,B,0x2b3140);Quad(d,a,A,D,0x2b3140);
 for(int s=0;s<Slots;s++){
 int row=s/Cols,col=s%Cols;
 if(row==4&&col>=3&&col<=8&&s!=Space)continue;
 double u0=col/(double)Cols*2-1,u1=u0+2.0/Cols;
 if(s==Space){u0=-.5;u1=.5;}
 double v0=row/5.0,v1=v0+.2;
 bool down=Held(s);
 float glow=down?1:1-Ease((t-keyAt[s]-.06)/.24);
 float up=1.0f-.75f*glow;
 u0+=.022;u1-=.022;v0+=.025;v1-=.025;
 V p=Desk(u0,v0,up),q=Desk(u1,v0,up),m=Desk(u1,v1,up),n=Desk(u0,v1,up);
 Quad(p,q,m,n,Mix(0xe9edf4,0xffa51f,glow>.45f?1:0));
 Quad(p,q,Desk(u1,v0,0),Desk(u0,v0,0),Mix(0x9aa3b3,0xc96a00,glow>.45f?1:0));}
 deskWidth=full;}
 void Parking(Point p,int k,Rectangle work){
 if(keyActivity&&parked)idle=t;
 if(keyActivity&&k==0&&pressed==0&&wheel==0&&!dragging){
 Point dest=new Point(work.Left+(int)Math.Ceiling(44*zoom),work.Bottom-(int)Math.Ceiling(33*zoom));
 if(!parked||dest!=corner&&!InPortal){idle=t;corner=dest;desk=work;parked=true;balled=false;StartPortal(p);}
 }
 keyActivity=false;
 // It stays in the corner, writing, resting or asleep, until a button of the mouse is pressed.
 if(parked&&!InPortal&&(k!=0||pressed!=0)){parked=balled=false;burst=0;rest=0;idle=t;lastTurn=-5;}
 }
 int pressed,wheel;
 protected override void WndProc(ref Message msg){
 if(msg.Msg==255){
 uint n=128,header=(uint)(8+2*IntPtr.Size);
 // Keyboard: only the physical position of the key is used, in memory, to move the paws. Nothing is stored.
 uint head=GetRawInputData(msg.LParam,0x10000005,packet,ref n,header);
 if(head==header && BitConverter.ToInt32(packet,0)==1){
 n=128;
 uint got=GetRawInputData(msg.LParam,0x10000003,packet,ref n,header);
 if(got>=header+8 && got<=128){
 int i=(int)header,make=BitConverter.ToUInt16(packet,i),fl=BitConverter.ToUInt16(packet,i+2);
 if(BitConverter.ToUInt16(packet,i+6)!=255)KeyEvent(make,(fl&2)!=0,(fl&1)==0,BitConverter.ToUInt16(packet,i+6));
 }}
 else if(head==header && BitConverter.ToInt32(packet,0)==0){
 n=128;
 uint len=GetRawInputData(msg.LParam,0x10000003,packet,ref n,header);
 if(len>=header+8 && len<=128 && BitConverter.ToInt32(packet,0)==0){
 int i=(int)header+4,flags=BitConverter.ToUInt16(packet,i);
 if((flags&1)!=0)pressed|=1;if((flags&4)!=0)pressed|=2;if((flags&16)!=0)pressed|=4;
 if((flags&0xc00)!=0)wheel+=BitConverter.ToInt16(packet,i+2);
 }}
 } base.WndProc(ref msg);}
 Point down,anchor,pressAt;
 int reversals;
 double vx,vy,travel,started,lastTurn=-5,purrEnd=-5,crash=-5,waitUntil=-5,spin,spinGoal;
 bool dragging,busy,purring,muted,raw;
 float stand,fall,bound,stretch,coil,flight,land,push;
 double cycle,mouseSpeed,motion1,motion2,time1,time2,fastUntil=-1;
 bool running;
 // Critically damped channels keep position and velocity across interrupted gestures.
 struct Channel{
 public float value;
 double velocity;
 public float To(double goal,double rate,double dt){
 double d=value-goal,h=(velocity+rate*d)*dt,e=Math.Exp(-rate*dt);
 value=(float)(goal+(d+h)*e);velocity=(velocity-rate*h)*e;
 if(Math.Abs(value-goal)<.0001 && Math.Abs(velocity)<.001){value=(float)goal;velocity=0;}
 return value;}
 }
 Channel left,right,rear,curl,tumble,humLevel,runBlend,steer,stride,turnRate;
 double spinRate;
 // The wheel rolls the character up. It stays a ball until the pointer really moves away or a button is pressed; at the desk, until the wheel rests.
 bool balled;double wheelAt=-10;Point ballAt;Channel ballC;
 bool Rolled{get{return spin!=0||balled;}}
 void Ball(Point p,int k,double dt){
 if(balled){
 double dx=p.X-ballAt.X,dy=p.Y-ballAt.Y;
 if(k!=0||dragging||InPortal||busy||spin==0&&(parked?t-wheelAt>1.1||lastKey>wheelAt:t-wheelAt>.35&&dx*dx+dy*dy>900*zoom*zoom))balled=false;}
 ballC.To(balled?1:0,balled?20:13,dt);}
 float doze;
 void Blend(double dt){
 double quiet=rest>0?rest+3:0;
 Typing(dt);
 sit=sitC.To(Math.Max(seated?1:0,Ease((quiet-3)/.65)*(1-Ease((quiet-7.5)/.85))),rest>0||seated?15:11,dt);
 wash=washC.To(Ease((quiet-3.85)/.48)*(1-Ease((quiet-6.92)/.45)),22,dt);
 wipe=wipeC.To(Ease((quiet-5.22)/.41)*(1-Ease((quiet-6.7)/.34))*(.83+.17*C(10*(quiet-5.7))),27,dt);
 lick=lickC.To(quiet>4.35&&quiet<5.28?.5+.5*S(quiet*20):0,44,dt);
 bool asleep=quiet>7.5&&!busy&&!dragging&&t-crash>2.55;
 doze=curl.To(asleep?1:0,asleep?6:11,dt);
 stand=rear.To(dragging?1:0,24,dt);
 double age=t-crash;
 fall=tumble.To(Ease((age-.34)/.31)*(1-Ease((age-1.97)/.38)),25,dt);
 humLevel.To(purring?1:0,23,dt);
 }
 void FinishRoll(){if(spin!=0)spinGoal=spinRate>0?Math.Ceiling(spin):Math.Floor(spin);}
 void RollStep(double dt){
 double diff=spinGoal-spin;
 if(Math.Abs(diff)<.0001){spin=spinGoal=spinRate=0;return;}
 double desired=Math.Sign(diff)*Math.Min(1.95,Math.Sqrt(2*13*Math.Abs(diff)));
 spinRate+=Math.Max(-17*dt,Math.Min(17*dt,desired-spinRate));
 double inc=spinRate*dt;
 if(inc*diff>0&&Math.Abs(inc)>=Math.Abs(diff))spin=spinGoal=spinRate=0;
 else spin+=inc;
 }
 void Pace(double dt,double gap,bool stop){
 if(stop){running=false;fastUntil=-1;}
 else if(!running && gap>14 && t<fastUntil){running=true;cycle=0;}
 else if(running){
 cycle+=dt/.29;
 if(cycle>=1){cycle-=1;if(t>=fastUntil || gap<6){running=false;cycle=0;}}
 }
 bound=runBlend.To(running?1:0,31,dt);
 float q=(float)cycle;
 coil=bound*(1-Ease(q/.26)+Ease((q-.8)/.2));
 push=bound*Ease((q-.1)/.18)*(1-Ease((q-.36)/.24));
 flight=bound*S(Math.PI*Math.Max(0,Math.Min(1,(q-.22)/.48)));
 land=bound*Ease((q-.52)/.19)*(1-Ease((q-.72)/.25));
 stretch=bound*Ease((q-.12)/.29)*(1-Ease((q-.6)/.3));
 }
 System.Media.SoundPlayer motor;
 static System.Media.SoundPlayer Purr(){
 var mem=new System.IO.MemoryStream();var w=new System.IO.BinaryWriter(mem);
 int rate=22050,n=rate*3;
 w.Write(0x46464952);w.Write(36+2*n);w.Write(0x45564157);w.Write(0x20746d66);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(2*rate);w.Write((short)2);w.Write((short)16);w.Write(0x61746164);w.Write(2*n);
 Random rnd=new Random(8);double low=0;
 for(int i=0;i<n;i++){
 double a=2*Math.PI*i/n,p=75*a+.7*Math.Sin(2*a),breath=.58-.42*Math.Cos(2*a);
 low=.92*low+.08*(rnd.NextDouble()*2-1);
 double v=breath*(.15+.85*Math.Pow(.5+.5*Math.Cos(p),3))*(.48*Math.Sin(p*4)+.27*Math.Sin(p*5)+low*1.6);
 w.Write((short)(4400*v*Math.Min(1,Math.Min(i,n-i)/700.0)));}
 mem.Position=0;return new System.Media.SoundPlayer(mem);}
 void Shake(Point p){
 if(t-lastTurn>.53||t-idle>.53){reversals=0;travel=0;vx=vy=0;started=t;lastTurn=t;anchor=prev;}
 double dx=p.X-anchor.X,dy=p.Y-anchor.Y,d=Math.Sqrt(dx*dx+dy*dy);
 if(d<5)return;
 if(dx*vx+dy*vy<-.55*d){
 reversals++;lastTurn=t;
 if(reversals>=3 && travel>285 && travel/Math.Max(.05,t-started)>920){
 crash=t;purrEnd=t;reversals=0;FinishRoll();stamp=-5;
 }else if(reversals>=2 && travel>24)purrEnd=t+1.35;
 }
 vx=dx/d;vy=dy/d;anchor=p;travel+=d;
 }
 static float Ease(double v){v=Math.Max(0,Math.Min(1,v));return (float)(v*v*(3-2*v));}
 void Gestures(Point p,int k,double dt,bool loading){
 int tap=pressed|(k&~keys);pressed=0;
 if(InPortal||shy)tap=0;
 if(tap!=0){action=(tap&4)!=0||(tap&3)==3?3:(tap&1)!=0?1:0;dragging=false;pressAt=p;crash=-5;purrEnd=t;FinishRoll();Act(p);}
 // Holding the right button keeps Litten's flame on, aimed at the pointer, instead of picking it up.
 bool torch=model>2&&action==0&&!shy;
 if(torch&&(k&2)!=0&&!InPortal){heldAt=t;down=p;pressAt=p;}
 if((k&(torch?1:3))==0||shy)dragging=false;
 else if(Math.Abs(p.X-pressAt.X)>=Math.Max(model>2?5:0,SystemInformation.DragSize.Width/2) || Math.Abs(p.Y-pressAt.Y)>=Math.Max(model>2?5:0,SystemInformation.DragSize.Height/2))dragging=!InPortal&&(!Dashing||t-dashAt>dashTime);
 if(t-idle>.55)lastTurn=-5;if(k!=0||tap!=0||p!=prev||wheel!=0||loading||FxActive)idle=t;
 if(loading)waitUntil=t+.18;
 busy=t<waitUntil && !dragging && t-crash>2.55;
 if(wheel!=0 && !dragging && !InPortal){spinGoal=wheel>0?Math.Floor(spin+.22)+1:Math.Ceiling(spin-.22)-1;wheel=0;balled=true;wheelAt=t;ballAt=p;makeRoom=false;pendingAt=-10;crash=-5;stamp=-5;purrEnd=t;}
 wheel=0;
 if(!dragging && k==0 && !busy && t-crash>2.55 && !Rolled && p!=prev && !InPortal && !shy)Shake(p);
 else if(k!=0||dragging||busy)lastTurn=-5;
 if(dragging){if(model>2){pendingAt=-10;makeRoom=false;}stamp=-5;FinishRoll();}
 bool hum=!parked && t<purrEnd && !busy && !dragging && t-crash>2.55;
 if(hum!=purring){purring=hum;if(motor!=null){try{if(hum&&!muted&&model==0)motor.PlayLooping();else motor.Stop();}catch(InvalidOperationException){muted=true;}}}
 RollStep(dt);Ball(p,k,dt);Blend(dt);
 keys=k;prev=p;
 }
 // Waiting for the computer: no ring, the eyes themselves turn into two slow swirls. dizzy grows and fades, so a flickering cursor does not make them flash.
 double dizzy,busyFor;
 void Daze(double dt){busyFor=busy?busyFor+dt:0;dizzy=Math.Max(0,Math.Min(1,dizzy+(busy?dt/.16:-dt/.28)));}
 // One eye each: centre, the two directions along its surface, radii; the other one is its mirror image.
 static readonly float[][] EyeAt={
 new[]{3.92f,14.9f,18.2f,.909f,-.417f,0,-.079f,-.172f,.982f,3.3f,3.5f},
 new[]{5.7f,21.6f,19.2f,.85f,-.526f,0,.237f,.383f,.893f,4.3f,4.3f},
 new[]{5.06f,18.9f,23.85f,.918f,-.397f,0,.028f,.065f,.997f,3.6f,4.2f},
 new[]{3.62f,15.4f,23.02f,.821f,-.572f,0,-.264f,-.379f,.887f,3.6f,3.4f}};
 void Swirls(Graphics g){
 if(model==0||tuck>.3f||InPortal)return;
 var e=EyeAt[family-1];Bone head=bones[family==1?24:family==4?5:6];float grow=Ease(dizzy);
 var at=new V[2];var ax=new V[2];var up=new V[2];
 for(int i=0;i<2;i++){int a=i==0?1:-1;V c=new V(a*e[0],e[1],e[2]);at[i]=ProjectMud(head.Apply(c));
 ax[i]=Sub(ProjectMud(head.Apply(new V(c.x+a*e[3],c.y+e[4],c.z+e[5]))),at[i]);up[i]=Sub(ProjectMud(head.Apply(new V(c.x+a*e[6],c.y+e[7],c.z+e[8]))),at[i]);}
 for(int n=0;n<2;n++){int i=at[0].z<at[1].z?n:1-n,a=i==0?1:-1;
 // Seen from behind, or hidden by the muzzle: not drawn.
 float face=(ax[i].x*up[i].y-ax[i].y*up[i].x)*a/(4*zoom*zoom*size3*size3);if(face>-.12f)continue;
 int X=(int)at[i].x,Y=(int)at[i].y;if(X<0||Y<0||X>=W||Y>=W||depth[Y*W+X]>at[i].z+5*zoom)continue;
 float rx=e[9]*grow/2,ry=e[10]*grow/2,cx=at[i].x/2,cy=at[i].y/2;
 var ring=new PointF[28];for(int j=0;j<28;j++){float c=rx*C(j*Math.PI/14),s=ry*S(j*Math.PI/14);ring[j]=new PointF(cx+ax[i].x*c+up[i].x*s,cy+ax[i].y*c+up[i].y*s);}
 var line=new PointF[44];for(int j=0;j<44;j++){float r=.80f*j/43f;double q=j/43.0*4.1*Math.PI-t*5.5;float c=rx*r*C(q),s=ry*r*S(q);line[j]=new PointF(cx+ax[i].x*c+up[i].x*s,cy+ax[i].y*c+up[i].y*s);}
 using(var b=new SolidBrush(Flat(255,family==2?0xf0dc46:0xffffff)))using(var p=new Pen(Flat(255,0x1c1a20),.95f*zoom*grow){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
 g.FillPolygon(b,ring);g.DrawPolygon(p,ring);g.DrawLines(p,line);}}}
 // The cat's eyes are painted on its head point by point: the same swirl, gold on black.
 bool Swirl(float ex,float ey,float side){
 float r=(float)Math.Sqrt(ex*ex+ey*ey),R=4.5f*Ease(dizzy);if(r>R)return false;
 double q=r/2.05-(Math.Atan2(ey,ex*side)+t*5.5)/(2*Math.PI);q-=Math.Floor(q);return q<.52;}
 // The volume of the computer: a balloon with the character's own voice, as big as the sound is loud.
 float level=-1;bool mute;double heardAt=-10,voiceFrom=-10,voiceAt=-10;Channel loudC,sideC;int voiceSide=1;
 bool Speaking{get{return t-voiceAt<1.65;}}
 void Loud(float v,bool off){
 if(v<0){level=-1;return;}
 // The first reading, or the first one after a pause, is only the starting point.
 if(level>=0&&t-heardAt<1&&(Math.Abs(v-level)>.004f||off!=mute)){
 if(!Speaking){voiceFrom=t;loudC.value=off?0:level;voiceSide=S(yaw)<0?-1:1;sideC.value=voiceSide;}
 voiceAt=t;level=v;mute=off;}
 else if(level<0||t-heardAt>=1){level=v;mute=off;}
 heardAt=t;}
 static PointF[] Arc(float x,float y,float rx,float ry,int a,int b){
 var p=new PointF[13];for(int i=0;i<13;i++){double q=(a+(b-a)*i/12.0)*Math.PI/180;p[i]=new PointF(x+rx*C(q),y+ry*S(q));}return p;}
 static PointF[] Line(params float[] v){var p=new PointF[v.Length/2];for(int i=0;i<p.Length;i++)p[i]=new PointF(v[2*i],v[2*i+1]);return p;}
 static PointF[] Join(params PointF[][] v){var p=new List<PointF>();foreach(var q in v)p.AddRange(q);return p.ToArray();}
 // Letters as pen strokes, one unit tall: the same everywhere, whatever fonts there are.
 static PointF[][] Letter(char c,out float wide){
 switch(c){
 case 'M':wide=.86f;return new[]{Line(0,1,.07f,0,.43f,.62f,.79f,0,.86f,1)};
 case 'I':wide=0;return new[]{Line(0,0,0,1)};
 case 'A':wide=.74f;return new[]{Line(0,1,.37f,0,.74f,1),Line(.15f,.66f,.59f,.66f)};
 case 'O':wide=.8f;return new[]{Arc(.4f,.5f,.4f,.5f,-90,275)};
 case 'U':wide=.66f;return new[]{Join(Line(0,0),Arc(.33f,.66f,.33f,.34f,180,0),Line(.66f,0))};
 case 'D':wide=.66f;return new[]{Join(Line(0,.5f,0,0,.2f,0),Arc(.2f,.5f,.46f,.5f,-90,90),Line(0,1,0,.45f))};
 case 'L':wide=.5f;return new[]{Line(0,0,0,1,.5f,1)};
 case 'T':wide=.66f;return new[]{Line(0,0,.66f,0),Line(.33f,0,.33f,1)};
 case 'S':wide=.6f;return new[]{Join(Arc(.3f,.25f,.28f,.25f,-35,-270),Arc(.3f,.75f,.3f,.25f,-90,145))};
 case 'P':case 'R':wide=.56f;var bow=Join(Line(0,1,0,0,.24f,0),Arc(.24f,.29f,.32f,.29f,-90,90),Line(0,.58f));return c=='P'?new[]{bow}:new[]{bow,Line(.24f,.58f,.58f,1)};
 case 'G':wide=.8f;return new[]{Join(Arc(.4f,.5f,.4f,.5f,-45,-350),Line(.8f,.56f,.46f,.56f))};
 case 'K':wide=.6f;return new[]{Line(0,0,0,1),Line(.58f,0,0,.62f),Line(.2f,.42f,.6f,1)};
 case 'H':wide=.62f;return new[]{Line(0,0,0,1),Line(.62f,0,.62f,1),Line(0,.5f,.62f,.5f)};
 case ' ':wide=.22f;return new PointF[0][];
 default:wide=0;return new[]{Line(0,0,0,.62f),Line(0,.97f,0,1)};}}
 static readonly string[] Voices={"MIAO","MUD!","LIT","SPRI GA!","PIKA PI!"};
 void Speak(double dt){
 if(!Speaking||InPortal)return;
 float loud=(float)loudC.To(mute?0:level,16,dt),grow=Ease((t-voiceFrom)/.13)*(1-Ease((t-voiceAt-1.35)/.28));
 if(grow<.05f)return;
 string word=mute||level<.004f?"SHH":guest?"OHI!":Voices[model==0?0:family]+(level>.8f&&(model==0||family==2)?"!":"");
 float h=(6.2f+12.3f*loud)*(word.Length>6?.84f:1)*zoom*grow*(1+.10f*(1-Ease((t-voiceAt)/.16))),pen=h*.19f,gap=h*.27f+pen*.6f,w=-gap,one;
 foreach(char c in word){Letter(c,out one);w+=one*h+gap;}
 float rx=(w/2+h*.35f)*1.22f+2*zoom*grow,ry=h*1.02f+1.5f*zoom*grow,edge=1.25f*zoom;
 Rectangle s=Screen.FromPoint(new Point((int)screenX,(int)screenY)).Bounds;
 // Beside the head, on the side it is looking to; on the other one at the edge of the screen, and never above it.
 float headX=Mid+(tuck>.4f?0:12*S(yaw)*zoom),left=(float)(s.Left-screenX)+Mid,right=(float)(s.Right-screenX)+Mid,room=(Math.Min(N,right)-Math.Max(0,left))/2-edge-2;
 float top=(float)(s.Top-screenY)+Mid;
 if(rx>room){float q=room/rx;h*=q;pen*=q;gap*=q;w*=q;rx*=q;ry*=q;}
 float need=11*zoom+rx*1.75f;
 if(S(yaw)*voiceSide<-.3)voiceSide=-voiceSide;
 if(voiceSide>0&&headX+need>right)voiceSide=-1;else if(voiceSide<0&&headX-need<left)voiceSide=1;
 float side2=(float)sideC.To(voiceSide,11,dt),tipX=headX+side2*11*zoom,tipY=Mid+(5*C(yaw)-(model==0?17:22)+15*Math.Max(Math.Max(doze,tuck),0))*zoom;
 float x0=tipX+side2*rx*.62f,y0=tipY-(model==0?9:14)*zoom*(.4f+.6f*grow)-ry;
 x0=Math.Max(Math.Max(0,left)+rx+edge+1,Math.Min(Math.Min(N,right)-rx-edge-1,x0));
 y0=Math.Max(Math.Max(0,top)+ry+edge+1,y0);
 float dx=tipX-x0,dy=tipY-y0;
 var tail=new[]{new PointF(x0+dx*.45f-rx*.18f,y0+ry*.55f),new PointF(tipX,tipY),new PointF(x0+dx*.45f+rx*.18f,y0+ry*.55f)};
 bool pointed=tipY>y0+ry*.9f;
 using(var g=Graphics.FromImage(frame))using(var ink=new SolidBrush(Flat(255,0x1c1a20)))using(var line=new Pen(Flat(255,0x1c1a20),2*edge){LineJoin=LineJoin.Round})using(var brush=new Pen(Flat(255,0x1c1a20),pen){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round}){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 g.FillEllipse(ink,x0-rx-edge,y0-ry-edge,2*(rx+edge),2*(ry+edge));if(pointed)g.DrawPolygon(line,tail);
 g.FillEllipse(Brushes.White,x0-rx,y0-ry,2*rx,2*ry);if(pointed)g.FillPolygon(Brushes.White,tail);
 float at=x0-w/2;int n=0;
 foreach(char c in word){var strokes=Letter(c,out one);float up=y0-h/2+h*.05f*(n++%2==0?1:-1);
 foreach(var q in strokes){var p=new PointF[q.Length];for(int i=0;i<p.Length;i++)p[i]=new PointF(at+q[i].X*h,up+q[i].Y*h);g.DrawLines(brush,p);}
 at+=one*h+gap;}}}
 void Symbols(bool nap){
 if(!nap&&dizzy<=.05&&t-crash>2.55&&!purring)return;
 using(Graphics g=Graphics.FromImage(frame)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 float px=Mid+14*S(yaw)*zoom,py=Mid+(5*C(yaw)-(model>6?39:model>0?37:28))*zoom;
 if(t-crash<2.55){
 for(int i=0;i<3;i++){double a=t*7+i*2.094;float X=Mid+20*C(a),Y=Mid-25+6*S(a);
 PointF[] star=new PointF[10];for(int j=0;j<10;j++){float r=j%2==0?6:2.7f;star[j]=new PointF(X+r*S(.628*j),Y-r*C(.628*j));}
 g.FillPolygon(Brushes.Gold,star);g.DrawPolygon(Pens.Black,star);}
 }else if(dizzy>.05){
 Swirls(g);
 }else if(nap){
 for(int i=0;i<3;i++){float v=(float)((t*.54+i/3.0)%1);
 using(var path=new GraphicsPath())using(var outline=new Pen(Color.White,2.7f){LineJoin=LineJoin.Round}){
 path.AddString("Z",FontFamily.GenericSansSerif,1,10+9*v,new PointF(px+6+13*v+3*S(t*3+i),Mid-15-36*v),StringFormat.GenericDefault);
 g.DrawPath(outline,path);using(var ink=new SolidBrush(Color.FromArgb((int)(255*S(v*Math.PI)),22,21,32)))g.FillPath(ink,path);}}
}else if(purring&&model==0){
 for(int i=-1;i<=1;i+=2)for(int j=0;j<2;j++){float r=16*zoom+j*4+S(t*19);using(var pen=new Pen(Color.FromArgb(200,245,171,45),2))g.DrawArc(pen,px-r,py+14-r,2*r,2*r,i==1?-26:154,52);}
 }}}

 float zoom=1.27f;
 bool laser;
 Point prev;
 static float S(double a){return (float)Math.Sin(a);}
 static float C(double a){return (float)Math.Cos(a);}
 const int W=2*N;
 float[] depth=new float[W*W];
 int[] pixels=new int[W*W];
 double yaw,roll;
 float lift,bob;
 const float ca=.3746066f,sa=.92718385f;
 struct V{
 public float x,y,z;
 public V(float a,float b,float c){x=a;y=b;z=c;}
 }
 byte[] parts=new byte[W*W];byte part;
 // The part of depth, pixels and parts written in this frame: all the rest is empty, so only this is cleared, smoothed and looked at.
 int usedLeft=0,usedRight=W-1,usedTop=0,usedBottom=W-1;
 static readonly float[] farRow=FarRow();
 static float[] FarRow(){var a=new float[W];for(int i=0;i<W;i++)a[i]=-999;return a;}
 void Used(int l,int r,int top,int bottom){
 if(l>r||top>bottom)return;
 if(l<usedLeft)usedLeft=l;if(r>usedRight)usedRight=r;if(top<usedTop)usedTop=top;if(bottom>usedBottom)usedBottom=bottom;}
 void Wipe(){
 int n=usedRight-usedLeft+1;
 if(n>0)for(int y=usedTop;y<=usedBottom;y++){int i=y*W+usedLeft;Buffer.BlockCopy(farRow,0,depth,i*4,n*4);Array.Clear(pixels,i,n);Array.Clear(parts,i,n);}
 usedLeft=usedTop=W;usedRight=usedBottom=-1;}
 void Edges(){
 for(int y=Math.Max(2,usedTop);y<=Math.Min(W-3,usedBottom);y++)for(int i=y*W+usedLeft,end=y*W+usedRight;i<=end;i++){
 if(parts[i]==0||pixels[i]==0||pixels[i]==(-16777216|eye))continue;
 for(int k=0;k<4;k++){
 int n=i+(k==0?-2:k==1?2:k==2?-2*W:2*W);
 if(parts[i]!=parts[n]&&depth[n]>-900&&depth[i]>depth[n]+1.2f){
 pixels[i]=-16777216|(skin==0?0x47474b:Shade(pixels[i]&0xffffff));break;}
 }}}
 float pc=1,ps,tuck,sit,wash,wipe,lick;
 Channel sitC,washC,wipeC,lickC;
 // Sine and cosine are worked out again only when the angle changes: World is called for every point of the model.
 double yawOf=Double.NaN,rollOf=Double.NaN;float cYaw,sYaw,cRoll,sRoll;
 void Angles(){
 if(yaw!=yawOf){yawOf=yaw;cYaw=C(yaw);sYaw=S(yaw);}
 if(roll!=rollOf){rollOf=roll;cRoll=C(roll);sRoll=S(roll);}}
 V World(float a,float b,float z){
 Angles();
 float d=b*pc-(z-17)*ps;z=17+b*ps+(z-17)*pc;b=d;
 float xx=a*cRoll-(z-17)*sRoll;
 return new V(xx*cYaw+b*sYaw,b*cYaw-xx*sYaw,17+a*sRoll+(z-17)*cRoll+lift);
 }
  int skin;
 readonly string[] skinNames={"Nero originale","Bianco","Rosso tigrato","Siamese","Bianco e nero","Calico tricolore","Personalizzata"};
 readonly int[,] colors={{0x080808,0xffc526,0xffffff},{0xfffdf7,0x126b83,0x363143},{0xf59a41,0x15705c,0xfff6df},{0xf5dfbd,0x78e0ff,0xffffff},{0x1e1e28,0xffd569,0xffffff},{0xfff6e5,0x58dec2,0x483a42},{0x080808,0xffc526,0xffffff}};
 const int cream=0xfff6e5,orange=0xe58230,black=0x29232c,seal=0x51383a,ginger=0xb84b22;
 int Fur=0x080808,eye=0xffc526,rim=0xffffff;
 // ---- Sound, laser and size are remembered as well.
 bool noPurr,noLaser;int size=1;
 static readonly float[] Sizes={.95f,1.27f,1.55f};
 string ChoicePath{get{return Path.Combine(Path.GetDirectoryName(pref),"scelte.txt");}}
 void ReadChoices(){
 try{if(File.Exists(ChoicePath))foreach(string line in File.ReadAllLines(ChoicePath)){
 if(line=="fusa=0")noPurr=true;
 else if(line=="laser=0")noLaser=true;
 else if(line=="misura=0")size=0;
 else if(line=="misura=2")size=2;
 else if(line.StartsWith("lingua="))SetLanguage(Array.IndexOf(Languages,line.Substring(7)));
 }}catch(IOException){}catch(UnauthorizedAccessException){}
 muted=noPurr;zoom=Sizes[size];}
 void SaveChoices(){
 try{Directory.CreateDirectory(Path.GetDirectoryName(pref));
 File.WriteAllLines(ChoicePath,new[]{"fusa="+(noPurr?0:1),"laser="+(noLaser?0:1),"misura="+size,"lingua="+(language<0?"":Languages[language])});}
 catch(Exception){tray.ShowBalloonTip(3000,"PokeCursor",L("Impossibile salvare le scelte del menu."),ToolTipIcon.Warning);}}
 void SoundMenu(){
 var audio=Say(new ToolStripMenuItem(""){Checked=!noPurr,CheckOnClick=true},"Suono delle fusa");
 audio.Click+=delegate{muted=noPurr=!audio.Checked;if(muted)motor.Stop();SaveChoices();};menu.Items.Add(audio);}
 void SizeMenu(){
 var names=new[]{"Piccolo","Normale","Grande"};var items=new ToolStripMenuItem[3];
 for(int i=0;i<3;i++){
 int at=i;items[i]=Say(new ToolStripMenuItem(""){Checked=size==i},names[i]);
 items[i].Click+=delegate{idle=t;size=at;zoom=Sizes[at];for(int j=0;j<3;j++)items[j].Checked=j==at;SaveChoices();};
 menu.Items.Add(items[i]);}}
 string SkinPath{get{return Path.Combine(Path.GetDirectoryName(pref),"skin.txt");}}
 ToolStripMenuItem skins;
 void SetSkin(int id,bool write){
 skin=id;Fur=colors[id,0];eye=colors[id,1];rim=colors[id,2];
 if(skins!=null)for(int i=0;i<7;i++)((ToolStripMenuItem)skins.DropDownItems[i]).Checked=id==i;
 if(!write)return;
 try{
 Directory.CreateDirectory(Path.GetDirectoryName(pref));
 File.WriteAllText(SkinPath+".tmp",id+" "+colors[6,0]+" "+colors[6,1]+" "+colors[6,2]);
 if(File.Exists(SkinPath))File.Replace(SkinPath+".tmp",SkinPath,null);else File.Move(SkinPath+".tmp",SkinPath);
 }catch(Exception){tray.ShowBalloonTip(3000,"PokeCursor",L("Impossibile salvare la skin."),ToolTipIcon.Warning);}
 }
 // Models. Mudkip: Pokemon X/Y, #258. Nintendo / Game Freak / Creatures Inc.
 // Litten: Pokemon Sun/Moon, #725, same owners and extraction.
 // Sprigatito: Pokemon Scarlet/Violet, #906, same owners; The Models Resource. Bones renumbered to match Litten.
 // Pikachu: Pokedex 3D Pro, #025, same owners; The Models Resource. The shiny colours are a recolouring.
 // SMD extraction: Random Talking Bush, The Models Resource. Original rest-space skin weights.
 int model;
 string ModelPath{get{return Path.Combine(Path.GetDirectoryName(pref),"personaggio.txt");}}
 ToolStripMenuItem character;
 // Who can be chosen: the cat, drawn by the code, and one entry for every model found at start in the "modelli" folder.
 // The four known names bring back their characters; any other file moves like the one whose skeleton it uses.
 class Actor{public string name,file,key;public int model;public bool guest;}
 List<Actor> cast=new List<Actor>();bool guest;
 string[] ModelFolders{get{return new[]{Path.Combine(Application.StartupPath,"modelli"),Path.Combine(Path.GetDirectoryName(pref),"modelli")};}}
 static readonly string[] Known={"mud","litten","sprig","pika"},KnownNames={"Mudkip","Litten","Sprigatito","Pikachu"};
 void FindActors(){
 cast.Clear();cast.Add(new Actor{name="Gatto",key="0"});
 var files=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(string dir in ModelFolders)try{
 if(Directory.Exists(dir))foreach(string f in Directory.GetFiles(dir))if(f.EndsWith(".bin",StringComparison.OrdinalIgnoreCase)&&!files.ContainsKey(Path.GetFileNameWithoutExtension(f)))files.Add(Path.GetFileNameWithoutExtension(f),f);
 }catch(Exception){}
 for(int i=0;i<4;i++){string f;if(files.TryGetValue(Known[i],out f)&&Skeleton(f)==i+1)
 for(int s=0;s<2;s++)cast.Add(new Actor{name=KnownNames[i]+(s==1?" Shiny":""),file=f,model=2*i+1+s,key=(2*i+1+s).ToString()});}
 foreach(var f in files){
 if(Array.IndexOf(Known,f.Key.ToLowerInvariant())>=0)continue;
 int kind=Skeleton(f.Value);if(kind==0)continue;
 for(int s=0;s<(TwoColours(f.Value,kind)?2:1);s++)cast.Add(new Actor{name=f.Key+(s==1?" Shiny":""),file=f.Value,model=2*kind-1+s,key=f.Key+"|"+s,guest=true});}}
 void SelectModel(int at,bool save){
 Actor who=cast[at];
 if(at>0)try{LoadMesh(who.file);}
 catch(Exception e){
 tray.ShowBalloonTip(4000,"PokeCursor",String.Format(L("{0}: modello non valido ({1})"),who.name,e.Message),ToolTipIcon.Warning);
 character.DropDownItems[at].Enabled=false;SelectModel(0,false);return;}
 model=who.model;guest=who.guest;stamp=-10;
 for(int i=0;i<cast.Count;i++)((ToolStripMenuItem)character.DropDownItems[i]).Checked=at==i;
 skins.Enabled=at==0;
 if(save)try{Directory.CreateDirectory(Path.GetDirectoryName(pref));File.WriteAllText(ModelPath,who.key);}
 catch(Exception){tray.ShowBalloonTip(2000,"PokeCursor",L("Impossibile salvare il personaggio."),ToolTipIcon.Warning);}
 }
 void CharacterMenu(){
 character=Say(new ToolStripMenuItem(""),"Personaggio");FindActors();
 for(int i=0;i<cast.Count;i++){int j=i;character.DropDownItems.Add(cast[i].name.Replace("&","&&"),null,delegate{SelectModel(j,true);});}
 Say(character.DropDownItems[0],"Gatto");
 menu.Items.Insert(0,character);
 string key="7";try{if(File.Exists(ModelPath))key=File.ReadAllText(ModelPath).Trim();}catch(Exception){}
 SelectModel(Math.Max(0,cast.FindIndex(delegate(Actor c){return c.key==key;})),false);}
 struct Bone{
 public int parent;
 public V pivot,X,Y,Z,O;
 public V Rot(float x,float y,float z){return new V(X.x*x+Y.x*y+Z.x*z,X.y*x+Y.y*y+Z.y*z,X.z*x+Y.z*y+Z.z*z);}
 public V Apply(V v){V a=Rot(v.x,v.y,v.z);return new V(a.x+O.x,a.y+O.y,a.z+O.z);}
 }
 struct Vertex{public V p;public int a,b,c,d;public float A,B,D,E,u,v;public byte mat;}
 int family;Bone[] bones; Vertex[] mesh; V[] proj;ushort[] tris;int[] tex;
 // Texture pages, each 256 high: body, eyes, mouth (Litten only), then the same for the shiny colours.
 // The file does not say its skeleton: only one number of bones and of pages agrees with its length. 0 = not a model.
 static readonly int[] BoneCount={0,35,52,66,32},PageCount={0,4,8,12,8};
 static int Skeleton(string file){
 try{using(var s=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))using(var br=new BinaryReader(s))
 for(int k=1;k<5;k++){
 if(s.Length<BoneCount[k]*16+8)continue;
 s.Position=BoneCount[k]*16;long n=br.ReadInt32(),m=br.ReadInt32();
 if(n>0&&n<65536&&m>0&&m<3000000&&m%3==0&&s.Length==BoneCount[k]*16+8+41*n+2*m+PageCount[k]*262144L)return k;}
 }catch(Exception){}
 return 0;}
 // Without colours of its own for the second half there is no shiny entry.
 static bool TwoColours(string file,int kind){
 try{using(var s=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))using(var br=new BinaryReader(s)){
 int half=PageCount[kind]*131072;s.Position=s.Length-2L*half;byte[] a=br.ReadBytes(half),b=br.ReadBytes(half);
 for(int i=0;i<half;i++)if(a[i]!=b[i])return true;}
 }catch(Exception){}
 return false;}
 static float Real(BinaryReader br,float low,float high){float f=br.ReadSingle();if(!(f>=low&&f<=high))throw new InvalidDataException(L("numero fuori misura"));return f;}
 string loaded;
 // Everything is checked before it replaces the model in use: a wrong file must not stop the program.
 void LoadMesh(string file){
 if(loaded==file)return;
 int kind=Skeleton(file);if(kind==0)throw new InvalidDataException(L("file mancante o incompleto"));
 var newBones=new Bone[BoneCount[kind]];float wide=kind==1||kind==4?256:512,tall=kind==3?512:256;
 using(var br=new BinaryReader(File.OpenRead(file))){
 for(int i=0;i<newBones.Length;i++){int up=br.ReadInt32();if(i>0&&(up<0||up>=i))throw new InvalidDataException(L("scheletro"));newBones[i].parent=up;newBones[i].pivot=new V(Real(br,-500,500),Real(br,-500,500),Real(br,-500,500));}
 int count=br.ReadInt32();var newTris=new ushort[br.ReadInt32()];var newMesh=new Vertex[count];
 for(int i=0;i<count;i++){
 var v=new Vertex{p=new V(Real(br,-500,500),Real(br,-500,500),Real(br,-500,500)),u=Real(br,0,1)*256,v=Real(br,0,1)*256,a=br.ReadByte(),b=br.ReadByte(),c=br.ReadByte(),d=br.ReadByte(),A=Real(br,0,1.01f),B=Real(br,0,1.01f),D=Real(br,0,1.01f),E=Real(br,0,1.01f),mat=br.ReadByte()};
 if(Math.Max(Math.Max(v.a,v.b),Math.Max(v.c,v.d))>=newBones.Length)throw new InvalidDataException(L("osso di un vertice"));
 // The expressions of a face are rows 64 points high, one below the other.
 if(v.mat>(kind==1?1:kind==4?3:2)||v.mat>0&&kind!=3&&v.v>66)throw new InvalidDataException(L("materiale o texture di un vertice"));
 if(v.mat==0){v.u*=wide/256;v.v*=tall/256;}
 newMesh[i]=v;}
 for(int i=0;i<newTris.Length;i++){newTris[i]=br.ReadUInt16();if(newTris[i]>=count)throw new InvalidDataException(L("triangolo"));}
 var newTex=new int[PageCount[kind]*65536];byte[] page=br.ReadBytes(newTex.Length*4);if(page.Length!=newTex.Length*4)throw new InvalidDataException(L("texture"));
 Buffer.BlockCopy(page,0,newTex,0,page.Length);
 bones=newBones;mesh=newMesh;tris=newTris;tex=newTex;proj=new V[count];family=kind;loaded=file;coatOf=-1;}}
 void Joint(int i,float tilt=0,float twist=0,float leanSide=0){
 Bone b=bones[i],par=bones[b.parent];
 float c=C(tilt),s=S(tilt),m=C(twist),n=S(twist),g=C(leanSide),h=S(leanSide);
 b.X=par.Rot(m*g,n*g,-h);b.Y=par.Rot(m*h*s-n*c,n*h*s+m*c,g*s);b.Z=par.Rot(m*h*c+n*s,n*h*c-m*s,g*c);
 V a=par.Apply(b.pivot),v=b.Rot(b.pivot.x,b.pivot.y,b.pivot.z);
 b.O=new V(a.x-v.x,a.y-v.y,a.z-v.z);bones[i]=b;}
 float mudZ,size3=1.35f;
 V ProjectMud(V p){
 V v=World(p.x*size3,p.y*size3,p.z*size3+mudZ);
 return new V(N+v.x*zoom*2,N+(v.y*ca-v.z*sa+19)*zoom*2,(v.y*sa+v.z*ca)*zoom*2);}
 PointF mouth;
 // Sprigatito's upper lids: how far each of the seven turns to meet the lower one.
 static readonly float[] LidDrop={.30f,.88f,1.18f,1.26f,1.17f,.82f,.30f};float lids;
 double kick;float struggle,trailP,trailR,trailPV,trailRV;
 // Joint order: parents always come first. Angles are relative to the parent; positive tilt lifts the front or swings a leg forward.
 int wrapSide=1;float Curled{get{return Ease(Math.Max(sit,doze))*(1-Ease(stand))*(1-tuck);}}
 void WrapTail(int i,float w){
 if(w<.01f)return;
 Bone b=bones[i];V at=b.Apply(b.pivot),rest=i<46?Sub(bones[i+1].pivot,b.pivot):new V(0,-1.3f,2.4f),f=Unit(b.Rot(rest.x,rest.y,rest.z));
 float len=(float)Math.Sqrt(Dot(rest,rest)),g=-mudZ/size3+1.5f,cy=-3.5f,rx=9.2f,ry=10.8f;
 double an=Math.Atan2(at.x*wrapSide/rx,-(at.y-cy)/ry);if(an<0)an=an<-1.6?3:0;
 an+=len/(.5*(rx+ry));
 V to=new V(wrapSide*rx*S(an),cy-ry*C(an),g+Math.Max(0,(at.z-g)*(i<41?.45f:.2f)));
 Turned(i,b,f,Unit(Along(f,Sub(Unit(Sub(to,at)),f),w)),at);}
 void PoseLitten(float jet,float swing,float across,float up1,float up2){
 float grip=Ease(stand),free=1-grip;
 float lie=Math.Max(doze,tuck)*free,squat=Math.Max(lie,sit*free),legs=1-squat;
 swing*=free;across*=free;up1*=free;up2*=free;
 float pitch=(.9f*sit*(1-lie)+.13f*push-.15f*land+.07f*flinch-.2f*tuck)*free+1.04f*grip;
 float limb=family==3?.72f:1;
 mudZ=limb*size3*(-9.2f*sit*(1-lie)-10.6f*doze*(1-tuck))*free+2*grip-coil*2*free+1.1f*Math.Abs(swing)+.2f*S(t*3)*(1-lie);
 Joint(2,pitch,.035f*swing,-.04f*swing);Joint(3);
 for(int i=4;i<bones.Length;i++){
 int a=(i>=13&&i<=18||i>=27&&i<=32)?1:-1;float step=a*swing,hi=a==1?up1:up2,lo=a==1?up2:up1;
 float pedal=grip*(family==3?1.4f:1)*(.16f+.30f*struggle),beat=(float)kick+(a==1?0:3.14f);
 switch(i){
 case 4:Joint(i,.06f*flinch-.05f*jet,turn*-.13f);break;
 case 5:Joint(i,.35f*lookUp-.35f*pitch+.05f*doze+.05f*tuck,-.35f*lookSide);break;
 case 6:Joint(i,.65f*lookUp+.24f-.6f*pitch+.2f*flinch+.12f*jet+.1f*doze+.1f*tuck-(family==3?.34f:.15f)*wash-.07f*lick+.03f*S(t*3)-.12f*typing-.05f*(tapC[0].value+tapC[1].value)*typing,-.65f*lookSide-.24f*wash-turn*.05f+.05f*typing*(tapC[0].value-tapC[1].value),.06f*swing+.09f*purringValue());break;
 case 9:case 10:Joint(i,.3f*flinch+.05f*S(t*3+i),0,0);break;
 case 11:case 12:Joint(i,.08f*S(phase)*gait+.2f*flinch,0,.05f*S(t*4));break;
 case 14:case 20:Joint(i,.5f*step+.9f*stretch*free-.55f*coil*free-pitch+.95f*grip-.95f*lie+hi+(a==1?((family==3?1.95f:1.35f)*wash+.25f*wipe+1.9f*claw)*free:0),0,-a*.05f-a*across);break;
 case 15:case 21:Joint(i,.35f*Math.Max(0,-step)-.2f*coil*free+2.35f*lie-1.3f*hi+(a==1?1.1f*wash*free:0)+.63f*grip);break;
 case 16:case 22:Joint(i,-.3f*step-.5f*stretch*free-1.35f*lie-1.18f*grip);break;
 case 27:case 33:Joint(i,(-.5f*step-.75f*stretch*free+.6f*coil*free)*legs-pitch+.15f*grip+.95f*squat+lo+pedal*S(beat)+grip*trailP,0,-a*.12f*squat-a*across+grip*(trailR-a*.07f));break;
 case 28:case 34:Joint(i,.25f*Math.Max(0,step)*legs-1.85f*squat-1.5f*lo-pedal*(.75f+.95f*C(beat)));break;
 case 29:case 35:Joint(i,(.35f*step+.35f*stretch)*legs+2.3f*squat+.4f*lo+pedal*(.35f+.8f*S(beat-.9f)));break;
 case 30:case 36:Joint(i,-1.4f*squat-pedal*.6f*C(beat-.9f));break;
 case 39:Joint(i,.86f*lie+.75f*sit*(1-lie)-pitch*.5f+.05f*S(t*2.4)+.25f*bound,.10f*S(t*2)+turn*.2f+.3f*lie-grip*trailR*.7f);if(family==2){if(Curled<.03f)wrapSide=S(yaw)>0?-1:1;WrapTail(i,Curled);}break;
 case 40:case 41:case 42:case 43:case 44:case 45:case 46:
 Joint(i,-.02f*lie+.035f*S(t*2.4-i*.5),.07f*S(t*2-i*.45)+turn*.05f+(family==2?0:.33f*lie+.2f*sit*(1-lie)));if(family==2)WrapTail(i,Curled);break;
 case 25:Joint(i,family==3?.05f*S(t*3.1)+.10f*S(phase*2)*gait-.25f*stretch*free+.35f*lie:0,0,family==3?.04f*S(t*2.3):0);break;
 case 48:Joint(i,family==3&&Effect!=7?-.42f*jet:0);break;
 case 49:Joint(i,family==3?.06f*S(t*2.7)+.12f*S(phase*2-.8)*gait+.2f*bound:0);break;
 case 52:case 53:case 54:case 55:case 56:case 57:case 58:case 59:case 60:case 61:case 62:case 63:case 64:case 65:
 Joint(i,-LidDrop[(i-52)%7]*lids);break;
 default:Joint(i);break;}}}
 // Pikachu, the original model turned onto four legs (conv8.py): joints only rotate, nothing is ever made longer, shorter or thinner. Joints: 5 head, 6-8 and 9-11 ears, 12-15 and 16-19 front legs, 20-24 and 25-28 hind legs, 29-31 tail.
 // One foot over a whole step: on the ground it goes back exactly as fast as the body goes forward, then it is lifted and brought ahead.
 static void Tread(double at,out float along,out float up){
 double f=at/(2*Math.PI);f-=Math.Floor(f);
 if(f<.5){along=(float)(1-4*f);up=0;}
 else{float u=(float)(f-.5)*2;along=-1+2*u*u*(3-2*u);up=S(u*Math.PI);}}
 // Two links and a foot: the ankle goes to a point, the knee bends towards a side, the foot stays level.
 void Limb(int root,V ankle,V bend,float mix,float tip){
 if(mix<.01f)return;
 Bone par=bones[bones[root].parent],foot=bones[root+2];
 V P=bones[root].pivot,E=bones[root+1].pivot,Q=bones[root+2].pivot,p=par.Apply(P),now=bones[root+1].Apply(Q);
 float l1=(float)Math.Sqrt(Dot(Sub(E,P),Sub(E,P))),l2=(float)Math.Sqrt(Dot(Sub(Q,E),Sub(Q,E)));
 V d=Sub(Along(now,Sub(ankle,now),mix),p);float len=(float)Math.Sqrt(Dot(d,d));V u=Unit(d),w=Unit(Along(bend,u,-Dot(bend,u)));
 len=Math.Max(Math.Abs(l1-l2)+.3f,Math.Min((l1+l2)*.998f,len));
 float c=Math.Max(-1,Math.Min(1,(l1*l1+len*len-l2*l2)/(2*l1*len)));
 V knee=Along(Along(p,u,l1*c),w,l1*(float)Math.Sqrt(1-c*c)),end=Along(p,u,len),b=Sub(E,P);
 Turned(root,par,Unit(par.Rot(b.x,b.y,b.z)),Unit(Sub(knee,p)),p);
 b=Sub(Q,E);Bone up=bones[root];Turned(root+1,up,Unit(up.Rot(b.x,b.y,b.z)),Unit(Sub(end,knee)),knee);
 foot.X=Unit(Along(foot.X,Sub(new V(1,0,0),foot.X),mix));foot.Y=Unit(Along(foot.Y,Sub(new V(0,C(tip),S(tip)),foot.Y),mix));
 foot.Y=Unit(Along(foot.Y,foot.X,-Dot(foot.X,foot.Y)));
 foot.Z=new V(foot.X.y*foot.Y.z-foot.X.z*foot.Y.y,foot.X.z*foot.Y.x-foot.X.x*foot.Y.z,foot.X.x*foot.Y.y-foot.X.y*foot.Y.x);
 b=foot.Rot(Q.x,Q.y,Q.z);foot.O=Sub(end,b);bones[root+2]=foot;}
 int tailSide=1;Channel tailC,flowC;
 void PosePika(float jet,float swing,float across,float up1,float up2){
 float grip=Ease(stand),free=1-grip,lie=Math.Max(doze,tuck)*free,squat=sit*(1-lie)*free,walk=gait*(1-bound)*(1-doze)*(1-squat)*free;
 across*=free;up1*=free;up2*=free;
 float pitch=(.46f+.40f*typing)*squat+(.10f*push-.12f*land+.05f*flinch-.25f*tuck+.07f*jet+.16f*bound*S(cycle*6.283))*free+1.15f*grip;
 float stepLen=5.2f/size3*Math.Max(.3f,gait)*Math.Min(1,walk*5);
 float sway=S(phase)*walk,rest0=Math.Max(squat,doze*free),leg0=bones[21].pivot.z-bones[23].pivot.z;
 Joint(1);Joint(2,pitch,.05f*sway,.05f*sway);Joint(3,.05f*coil-.05f*stretch,-.10f*sway-.10f*lookSide+turn*-.10f);Joint(4,.03f*S(t*3)*(1-lie),-.05f*sway-.12f*lookSide+turn*-.10f);
 Joint(5,.80f*lookUp-.86f*pitch+.10f*flinch-.30f*doze+.2f*tuck+.08f*grip-.10f*typing-.05f*(tapC[0].value+tapC[1].value)*typing-.05f*wash-.05f*walk*C(phase*2-.7)+.03f*S(t*3),-.50f*lookSide-.20f*wash+.10f*sway-turn*.06f+.05f*typing*(tapC[0].value-tapC[1].value),.10f*S(t*1.3)*squat+.10f*doze);
 for(int i=6;i<12;i++){int a=i<9?1:-1,j=(i-6)%3;
 Joint(i,(j==0?.40f*flinch+.30f*bound+.20f*jet:.12f*bound)+.03f*S(t*2.6+i)-.07f*walk*C(phase*2-1-j*.7),0,a*(j==0?.28f*doze+.14f*flinch-.10f*jet+.04f*S(t*2.1+a):.09f*doze));}
 Joint(12);Joint(16);Joint(20,0,-.06f*sway);
 // Hind legs: one straight piece each, swinging from the hip; the foot stays level.
 float low=99;
 for(int a=1;a>=-1;a-=2){
 int leg=a==1?21:25;float lo=a==1?up2:up1,beat=(float)kick+(a==1?0:3.14f),pedal=grip*(.18f+.34f*struggle),y2,z2;
 Tread(phase+(a==1?0:3.1416f)+3.1416f-.9f*(1-Math.Min(1,gait)),out y2,out z2);z2*=Math.Min(1,walk*5);
 float ground=free*(1-tuck)*(1-bound),step=(float)Math.Asin(Math.Max(-.8f,Math.Min(.8f,y2*stepLen*(1-rest0)/leg0)))*ground+.92f*rest0*(1-tuck);
 Joint(leg,-pitch+step+(-.95f*stretch+.75f*coil)*free+.55f*grip+.9f*tuck+pedal*S(beat)+grip*trailP,0,-a*(.30f*z2+.25f*lo+.16f*rest0)-across*.8f+grip*(trailR-a*.06f));
 Joint(leg+1);Joint(leg+2,-step*(1-.35f*rest0)-(.3f*stretch-.2f*coil)*free);Joint(leg+3);
 low=Math.Min(low,bones[leg+2].Apply(bones[leg+2].pivot).z-bones[leg+2].pivot.z);}
 // The body is as high as the foot on the ground puts it.
 mudZ=size3*(-low*free*(1-tuck)*(1-bound)-2f*tuck)+3*grip-coil*2.4f*free;
 float g=-mudZ/size3;
 for(int a=1;a>=-1;a-=2){
 int arm=a==1?13:17;float hi=a==1?up1:up2,busyArm=a==1?Math.Min(1,Math.Max(wash,claw)*1.3f)*free:0,y1,z1;
 Tread(phase+(a==1?0:3.1416f),out y1,out z1);
 // Without the ground: leaping, rolled up, washing, held by the paws.
 Joint(arm,-pitch+(1.05f*stretch-.75f*coil)*free+1.75f*grip+.8f*tuck+(a==1?1.55f*wash+.25f*wipe+1.7f*claw:0)*free,0,-a*.04f+a*.12f*grip);
 Joint(arm+1,.45f*coil*free+1.0f*tuck+(a==1?.9f*wash:0)*free+.35f*grip);Joint(arm+2,-.35f*stretch-.3f*grip);
 V sh=bones[bones[arm].parent].Apply(bones[arm].pivot),w=bones[arm+2].pivot;
 Limb(arm,new V(w.x+a*.5f*doze+a*across*7,w.y+(sh.y+.9f-w.y)*rest0+3.2f*doze+y1*stepLen*(1-rest0),g+w.z+z1*(.7f+1.3f*walk)*Math.Min(1,walk*5)+4.2f*hi-.45f*doze),new V(a*(.10f+.7f*doze),-1,.2f*doze),free*(1-tuck)*(1-bound)*(1-busyArm)*(1-typing),-.75f*z1*walk-.5f*hi+.55f*doze);}
 // The tail turns its broad side a little towards who is looking, so it is never just a line.
 if(Math.Abs(S(yaw))>.18f+.44f*flowC.value)tailSide=Math.Sign(S(yaw));
 float show=tailC.To(-tailSide*.85*C(yaw)*(1-.5*grip),9,frameTime);
 // Running, the tail streams out level behind the body and a slow soft wave travels from its root to its tip.
 float flow=flowC.To(mode==2||running||Dashing?1:0,11,frameTime)*free*(1-tuck)*(1-typing),still=1-flow;
 Joint(29,(.10f*S(t*2.2)+.22f*bound)*still-.30f*pitch*(1-grip)*still-.35f*grip+.15f*jet-.10f*doze+flow*(.36f-pitch+.09f*S(t*8)),show*(1+.2f*flow)+.12f*S(t*2)*still+turn*.20f-.12f*sway-grip*trailR*.6f+flow*.07f*S(t*6.3));
 Joint(30,(.05f*S(t*2.2-.6)+.05f*walk*C(phase*2-1.2))*still+flow*(.72f+.15f*S(t*8-1.1)),(.10f*S(t*2-.6)-.08f*sway)*still+flow*.11f*S(t*6.3-1.1));
 Joint(31,(.04f*S(t*2.2-1.2)+.06f*walk*C(phase*2-2))*still+flow*(.04f+.21f*S(t*8-2.2)),(.08f*S(t*2-1.2)-.08f*sway)*still+flow*.15f*S(t*6.3-2.2));}
 static V Sub(V a,V b){return new V(a.x-b.x,a.y-b.y,a.z-b.z);}
 static float Dot(V a,V b){return a.x*b.x+a.y*b.y+a.z*b.z;}
 static V Along(V a,V d,float f){return new V(a.x+d.x*f,a.y+d.y*f,a.z+d.z*f);}
 static V Unit(V a){return Along(new V(),a,1/(float)Math.Sqrt(Dot(a,a)+1e-9f));}
 // Smallest turn that takes direction f to direction g.
 static V Swing(V f,V g,V p){
 float c=Math.Max(-.98f,Dot(f,g));
 V k=new V(f.y*g.z-f.z*g.y,f.z*g.x-f.x*g.z,f.x*g.y-f.y*g.x);
 V x=new V(k.y*p.z-k.z*p.y,k.z*p.x-k.x*p.z,k.x*p.y-k.y*p.x);
 return Along(Along(new V(p.x*c,p.y*c,p.z*c),x,1),k,Dot(k,p)/(1+c));}
 void Turned(int i,Bone from,V f,V g,V at){
 Bone b=bones[i];b.X=Swing(f,g,from.X);b.Y=Swing(f,g,from.Y);b.Z=Swing(f,g,from.Z);
 b.O=Sub(at,b.Rot(b.pivot.x,b.pivot.y,b.pivot.z));bones[i]=b;}
 // Two rigid links from shoulder to wrist; then the paw is laid flat.
 void PawToKey(int paw,int arm,int toes,float sole){
 V key=Desk(pawU[paw].value,pawV[paw].value,1+4.2f*(1-tapC[paw].value));
 key=new V(key.x/size3,key.y/size3,(key.z-mudZ)/size3+sole);
 Bone par=bones[bones[arm].parent];
 V P=bones[arm].pivot,E=bones[arm+1].pivot,Q=bones[arm+2].pivot,p=par.Apply(P);
 V now=bones[arm+1].Apply(Q),goal=Along(now,Sub(key,now),typing);
 float l1=(float)Math.Sqrt(Dot(Sub(E,P),Sub(E,P))),l2=(float)Math.Sqrt(Dot(Sub(Q,E),Sub(Q,E)));
 V d=Sub(goal,p);float len=(float)Math.Sqrt(Dot(d,d));V u=Unit(d);
 len=Math.Max(Math.Abs(l1-l2)+.2f,Math.Min((l1+l2)*.995f,len));
 V back=new V(paw==0?.35f:-.35f,-1,0),w=Unit(Along(back,u,-Dot(back,u)));
 float c=Math.Max(-1,Math.Min(1,(l1*l1+len*len-l2*l2)/(2*l1*len)));
 V elbow=Along(Along(p,u,l1*c),w,l1*(float)Math.Sqrt(1-c*c)),wrist=Along(p,u,len);
 V bone=Sub(E,P);Turned(arm,par,Unit(par.Rot(bone.x,bone.y,bone.z)),Unit(Sub(elbow,p)),p);
 bone=Sub(Q,E);Bone up=bones[arm];Turned(arm+1,up,Unit(up.Rot(bone.x,bone.y,bone.z)),Unit(Sub(wrist,elbow)),elbow);
 V z=Along(new V(),bones[arm+1].Z,-1);Turned(arm+2,bones[arm+1],z,Unit(Along(z,Sub(new V(0,0,-1),z),typing)),wrist);
 for(int j=1;j<=toes;j++)Joint(arm+2+j);}
 static bool FarLeg(int bone,int side){return side==1?bone>=13&&bone<=15||bone>=21&&bone<=24:bone>=17&&bone<=19||bone>=25&&bone<=28;}
 const float BallR=15.4f;
 V Round(V p,int mat,float e){
 V c=family==1?new V(0,3,9):family==4?new V(0,4,11):family==3?new V(0,2,10):new V(0,2,11.5f),d=Sub(p,c);
 float r=(float)Math.Sqrt(Dot(d,d))+.01f,R=BallR/size3,to=R*(.80f+.24f*(1-(float)Math.Exp(-r*1.5f/R)))+(mat>0?.35f:0);
 return Along(p,Sub(Along(new V(0,0,(17-mudZ)/size3),d,to/r),p),e);}
 unsafe void DrawMud(bool nap){
 size3=family==4?1.36f:family>1?1.24f:1.35f;
 double age=t-stamp;
 double length=FxLength;float jet=dragging?0:Ease(age/.065)*(1-Ease((age-(length-.24))/.18));
 float walk=gait*(1-bound)*(1-doze),swing=S(phase)*walk;
 float upright=.94f*stand+.45f*sit;
 float pitchBody=upright+.13f*push-.15f*land+.09f*flinch-.22f*tuck;
 mudZ=.35f+2.7f*stand-2.8f*sit-5.3f*doze+1.15f*Math.Abs(swing)+.24f*S(t*3)-coil*2+2*tuck;
 bones[0].X=new V(1,0,0);bones[0].Y=new V(0,1,0);bones[0].Z=new V(0,0,1);bones[0].O=new V();
 Joint(1);Joint(2,pitchBody,.035f*swing,-.04f*swing);Joint(3,-.24f*upright);
  // Quarter-turn apart: sideways reach and lift of each diagonal pair.
 float across=.30f*S(phase)*pivot*(float)pivotSign,up1=.55f*Math.Max(0,C(phase))*pivot,up2=.55f*Math.Max(0,-C(phase))*pivot;
 double wink=(t+.7)%4.3;
 lids=nap||dizzy>.05||tuck>.5f||wash>.4||purring?1:fall>.5?.6f:Math.Max(wary?.3f:0,wink<.17?S(wink/.17*Math.PI):0);
 if(family==4)PosePika(jet,swing,across,up1,up2);
 else if(family>1)PoseLitten(jet,swing,across,up1,up2);
 else for(int i=4;i<35;i++){
 int a=(i<9||i>=18&&i<=22)?1:-1;
 float step=a*swing,hi=a==1?up1:up2,lo=a==1?up2:up1;
 switch(i){
 case 5:case 9:Joint(i,-.61f*step-.79f*stretch+.65f*coil-.8f*pitchBody+.9f*(doze+tuck)+lo,0,-a*.15f-a*across);break;
 case 6:case 10:Joint(i,.38f*Math.Max(0,step)-1.5f*lo);break;
 case 7:case 11:Joint(i,.43f*step+.37f*stretch);break;
 case 13:Joint(i,-.19f+.08f*S(t*5)-.55f*tuck-.5f*stand,.26f*S(t*3)+turn*.48f+1.36f*doze);break;
 case 14:Joint(i,-.12f+.09f*S(t*4),.25f*S(t*3-.8)+doze*.88f);break;
 case 17:Joint(i,.07f*flinch-.05f*jet-.15f*doze,turn*-.13f);break;
 case 19:case 31:Joint(i,.65f*step+.96f*stretch-.58f*coil+.64f*stand+1.18f*doze+1.05f*tuck+hi+(a==1?1.42f*wash+.33f*wipe+1.9f*claw:0),0,-a*.12f-a*across);break;
 case 20:case 32:Joint(i,-.31f*Math.Max(0,-step)-1.4f*hi+(a==1?.7f*wash:0));break;
 case 21:case 33:Joint(i,-.48f*step-.6f*stretch-.5f*stand);break;
 case 24:Joint(i,.9f*lookUp-pitchBody*.9f+.25f*flinch-.15f*jet-.28f*doze+.1f*tuck-.18f*wash-.07f*lick+.03f*S(t*3),-.9f*lookSide-.24f*wash-turn*.05f,.07f*swing+.09f*purringValue());break;
 case 25:Joint(i,.11f*S(phase)*walk+.2f*flinch+.21f*jet+.6f*tuck,0,.09f*S(t*4));break;
 case 26:Joint(i,.1f*S(phase-.6)*walk+.12f*jet,0,.12f*S(t*4-.6));break;
 case 28:Joint(i,.365f-.495f*jet*(Effect==1?.6f:1));break;
 default:Joint(i);break;}}
 if(typing>.01f&&!(family>1&&dragging))for(int i=0;i<2;i++){
 if(family==1)PawToKey(i,i==0?19:31,1,1.2f);else if(family==4)PawToKey(i,i==0?13:17,0,1.6f);else PawToKey(i,i==0?14:20,2,family==2?2.1f:2.8f);}
 if(family==4){V m=ProjectMud(bones[5].Apply(Along(bones[5].pivot,new V(0,8.5f,2.6f),1)));mouth=new PointF(m.x/2,m.y/2);
 for(int i=0;i<2;i++){V c=ProjectMud(bones[5].Apply(Along(bones[5].pivot,new V(i==0?6.2f:-6.2f,3.9f,3.3f),1)));collar[i]=new PointF(c.x/2,c.y/2);collarZ[i]=c.z/2;}}
 else if(family>1){V m=ProjectMud(bones[6].Apply(family==2?new V(0,22.4f,14.7f):new V(0,20.4f,18.1f)));mouth=new PointF(m.x/2,m.y/2);
 if(family==3)for(int i=0;i<2;i++){V c=ProjectMud(bones[5].Apply(new V(i==0?5f:-5f,9f,10.8f)));collar[i]=new PointF(c.x/2,c.y/2);collarZ[i]=c.z/2;}}
 else{
 V upper=ProjectMud(bones[24].Apply(new V(0,15.7f,14.55f)));V lower=ProjectMud(bones[28].Apply(new V(0,13.4f,10.6f)));V lips=new V(upper.x*.53f+lower.x*.47f,upper.y*.53f+lower.y*.47f,0);mouth=new PointF(lips.x/2,lips.y/2);}
 for(int i=0;i<mesh.Length;i++){
 Vertex v=mesh[i];V a=bones[v.a].Apply(v.p),b=bones[v.b].Apply(v.p),c=bones[v.c].Apply(v.p),d=bones[v.d].Apply(v.p);
 V at=new V(a.x*v.A+b.x*v.B+c.x*v.D+d.x*v.E,a.y*v.A+b.y*v.B+c.y*v.D+d.y*v.E,a.z*v.A+b.z*v.B+c.z*v.D+d.z*v.E);
 proj[i]=ProjectMud(tuck>.01f?Round(at,v.mat,Ease(tuck)):at);}
 bool two=family==2,three=family==3,four=family==4;
 int face=nap||dizzy>.05||tuck>.5f||wash>.4||purring?2:lids>.45f||wary||fall>.5f?1:0,grin=jet>.2f?2:dragging?1:0,glow4=jet>.2f?1+(int)(t*16)%2:purring?1+(int)(t*7)%2:0;
 int expression=two?(nap||dizzy>.05||tuck>.5f||wash>.4||purring?2*64*256:fall>.5?3*64*256:jet>.2||wary?128:0):nap||dizzy>.05||tuck>.5f||fall>.5?2*64*256:wash>.4||purring?64*256+128:jet>.2?128:0;
 int farLegs=0;if(four&&tuck<.3f&&Math.Abs(S(yaw))>.3f){float zl=ProjectMud(bones[20].Apply(new V(4,0,8))).z,zr=ProjectMud(bones[20].Apply(new V(-4,0,8))).z;farLegs=zl<zr?1:2;}
 int corners=tris.Length,skinOffset=four?(model==8?262144:0):three?(model==6?393216:0):two?(model==4?262144:0):model==2?131072:0;
 fixed(float* dep=depth)fixed(int* pix=pixels,page=tex)fixed(Vertex* ver=mesh)fixed(V* pro=proj)fixed(ushort* tri=tris)
 for(int i=0;i<corners;i+=3){
 V* a=pro+tri[i],b=pro+tri[i+1],c=pro+tri[i+2];
 float ax=a->x,ay=a->y,bx=b->x-ax,by=b->y-ay,cx=c->x-ax,cy=c->y-ay,det=bx*cy-cx*by;
 if(Math.Abs(det)<.001f)continue;
 int l=Math.Max(0,(int)Math.Min(ax,Math.Min(b->x,c->x))),r=Math.Min(W-1,(int)Math.Max(ax,Math.Max(b->x,c->x)));
 int top=Math.Max(0,(int)Math.Min(ay,Math.Min(b->y,c->y))),bottom=Math.Min(W-1,(int)Math.Max(ay,Math.Max(b->y,c->y)));
 Used(l,r,top,bottom);
 Vertex* A=ver+tri[i],B=ver+tri[i+1],D=ver+tri[i+2];int mat=A->mat;
 float au=A->u,bu=B->u,du=D->u,av=A->v,bv=B->v,dv=D->v,az=a->z,bz=b->z,cz=c->z;
 if(farLegs>0&&mat==0&&FarLeg(A->a,farLegs)&&FarLeg(B->a,farLegs)&&FarLeg(D->a,farLegs)){au=bu=du=204;av=bv=dv=20;}
 int offset=skinOffset+(four?mat*65536+(mat==0?0:16384*(mat==1?face:mat==2?grin:glow4)):three?(mat==1?262144:mat==2?327680:0):two?(mat==1?131072+expression:mat==2?196608+(jet>.2?128:0):0):mat==1?65536+expression:0);
 int wide=(two||three)&&mat==0?512:256,high=three&&mat==0?511:255;float over=mat>0&&!three?.15f:0;
 float sign=det<0?-1:1,size=Math.Abs(det),low=-.00011f*size,sum=1.00022f*size;
 for(int y=top;y<=bottom;y++){
 float dy=y-ay,ucx=dy*cx,vbx=dy*bx;bool inside=false;
 for(int x=l,k=y*W+l;x<=r;x++,k++){
 float dx=x-ax,un=dx*cy-ucx,vn=vbx-dx*by,us=un*sign,vs=vn*sign;
 // Clearly outside: known before the divisions, which are the slow part.
 if(us<low||vs<low){if(inside)break;continue;}
 if(us+vs>sum)continue;
 float u=un/det,v=vn/det;
 // Along a row u and v only grow or only shrink: once out, out until the end.
 if(u<-.0001f||v<-.0001f){if(inside)break;continue;}
 float w=1-u-v;
 if(w<-.0001f)continue;
 inside=true;
 float z=az*w+bz*u+cz*v+over;
 if(z<=dep[k])continue;
 int tx=(int)(au*w+bu*u+du*v)&(wide-1),ty=(int)(av*w+bv*u+dv*v)&high;
 pix[k]=-16777216|page[offset+ty*wide+tx];dep[k]=z;
 }}}
 if(tuck>.05f)ball(0,0,17,BallR*.90f*Ease(tuck)*Ease(tuck),Coat());}
 // The colour most of the body has: it closes the gaps between the parts gathered on the ball.
 int coat,coatOf=-1;
 int Coat(){
 if(coatOf==model)return coat;coatOf=model;var n=new Dictionary<int,int>();int best=0,wide=family==2||family==3?512:256;
 int from=family==1?(model==2?131072:0):family==3?(model==6?393216:0):model%2==0?262144:0;
 foreach(var v in mesh)if(v.mat==0){int c=tex[from+((int)v.v&(family==3?511:255))*wide+((int)v.u&(wide-1))]&0xffffff,q;n.TryGetValue(c,out q);n[c]=++q;if(q>best){best=q;coat=c;}}
 return coat;}
 float purringValue(){return humLevel.value*S(t*28);}

 // Click effects. Mudkip: 0 jet, 1 bubbles, 2 whirlpool. Litten: 3 small fire, 4 flamethrower (as long as the button is held), 5 fire whirl.
 double heldAt=-10;
 int Effect{get{return (family-1)*3+(action==1?0:action==0?1:2);}}
 double FxLength{get{switch(Effect){case 0:return .85;case 1:return 1.5;case 2:return 1.45;case 3:return 1.0;case 6:return .95;case 9:return .75;case 10:return Math.Max(.6,heldAt-stamp+.12);case 11:return 1.15;case 7:return Math.Max(.85,heldAt-stamp+.12);case 4:return Math.Max(.6,heldAt-stamp+.12);default:return 1.45;}}}
 double FxTail{get{return Effect==4?.42:Effect==7?.46:0;}}
 bool FxActive{get{return model>0&&!dragging&&t-stamp<FxLength;}}
 static Color Al(double alpha,int rgb){return Color.FromArgb(alpha>=128?255:alpha>=44?120:0,Color.FromArgb(-16777216|rgb));}
 static void Dot(Graphics g,Color c,float x,float y,float rx,float ry){if(c.A<3||rx<.15f||ry<.15f)return;using(var b=new SolidBrush(c))g.FillEllipse(b,x-rx,y-ry,2*rx,2*ry);}
 static float Rnd(double n){double v=Math.Sin(n*12.9898+4.137)*43758.5453;return (float)(v-Math.Floor(v));}
 static LinearGradientBrush Bands(LinearGradientBrush b){
 Color p=Color.FromArgb(255,24,16,52),q=Color.FromArgb(255,54,28,92),z=Color.FromArgb(255,92,46,138);
 b.InterpolationColors=new ColorBlend{Colors=new[]{p,p,q,q,z,z},Positions=new[]{0,.42f,.421f,.72f,.721f,1f}};return b;}
 static int Ramp(float f,params int[] c){return c[(int)(Math.Max(0,Math.Min(.9999f,f))*c.Length)];}
 const int WaterC=0x35b0f2,FireC=0xff7a1c,VineC=0x58ab3f,LeafC=0x5cbb36,PetalC=0xe58fd0;
 static Color Flat(double alpha,int rgb){return Color.FromArgb(alpha>=70?255:0,Color.FromArgb(-16777216|rgb));}
 void Drop(Graphics g,float x,float y,float r,float fade){
 r*=Ease(fade*1.4f);Dot(g,Flat(255,WaterC),x,y,r,r);}
 void Flame(Graphics g,float x,float y,float w,float h,float seed,float fade){
 {
 float k=1,ww=w*k*fade,hh=h*fade;
 float tip=S(t*13+seed)*w*.38f*k,lean2=S(t*9+seed*2)*w*.18f;
 using(var path=new GraphicsPath()){
 path.AddBezier(x,y,x-ww*1.35f,y,x-ww*1.05f+lean2,y-hh*.52f,x+tip,y-hh);
 path.AddBezier(x+tip,y-hh,x+ww*.75f+lean2,y-hh*.62f,x+ww*1.35f,y,x,y);
 using(var b=new SolidBrush(Flat(255,FireC)))g.FillPath(b,path);}}}
 // Points along the throw: f runs from mouth to target, side is measured across it.
 float aimX,aimY,aimLen;
 PointF Throw(float f,float side,float arc){
 float ux=aimX/aimLen,uy=aimY/aimLen;
 return new PointF(mouth.X+aimX*f-uy*side,mouth.Y+aimY*f+ux*side-arc*4*f*(1-f));}
 void Ribbon(Graphics g,float f0,float f1,float arc,float w0,float w1,float speed2,float scale,Color c){
 if(f1-f0<.02f)return;
 var pts=new PointF[34];
 for(int e=0;e<2;e++)for(int j=0;j<17;j++){
 float f=f0+(f1-f0)*j/16f;
 float w=(w0+(w1-w0)*f*f)*scale;
 w*=1+.16f*S(15*f-t*speed2+e*2)+.09f*S(31*f-t*speed2*1.7+e);
 w*=Math.Min(1,(j+2)/5f)*Math.Min(1,(17-j)/(f1<.99f?4f:2.6f));
 pts[e==0?j:33-j]=Throw(f,e==0?-w:w,arc);}
 using(var b=new SolidBrush(c))g.FillClosedCurve(b,pts,FillMode.Winding,.35f);}
 void Splash(Graphics g,float x,float y,double from,double until,float power){
 const int n=22;const double life=.36,rate=n/life;
 long first=(long)Math.Floor(t*rate);
 for(int j=n-1;j>=0;j--){
 long id=first-j;double born=id/rate;if(born<from||born>until)continue;
 float age=(float)(t-born),f=age/(float)life;if(f>=1)continue;
 float ang=Rnd(id)*6.283f,sp=(24+46*Rnd(id+.4))*power*zoom;
 float xx=x+C(ang)*sp*age,yy=y+S(ang)*sp*.42f*age-(52+48*Rnd(id+.7))*power*zoom*age+260*zoom*age*age;
 Drop(g,xx,yy,zoom*(.8f+1.5f*Rnd(id+.2))*(1-.45f*f),1-Ease((f-.72)/.28));}}
 void WaterJet(Graphics g,double a,double len){
 float f1=Ease(a/.17),f0=Ease((a-(len-.33))/.21),arc=aimLen*.10f;
 float fade=1-Ease((a-(len-.16))/.16);
 float w1=Math.Min(10.5f*zoom,aimLen*.23f);
 Ribbon(g,f0,f1,arc,1.7f*zoom,w1*fade,46,1,Flat(255*fade,WaterC));
 // Loose drops leave the edge and fall.
 for(int j=0;j<16;j++){
 double cyc=t*2.7+j*.61803;float f=(float)(cyc%1);long id=(long)cyc*16+j;
 if(f<f0||f>f1||f<.25f)continue;
 float side=(Rnd(id)>.5f?1:-1)*(1.6f*zoom+w1*f*f)*(1.05f+.6f*Rnd(id+.3)*f);
 var p=Throw(f,side,arc);Drop(g,p.X,p.Y+9*zoom*(f-.25f)*(f-.25f),zoom*(.6f+1.1f*Rnd(id+.6)),fade);}
 double hit=stamp+.15,end=stamp+len-.24;
 if(t>hit){
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,on=Ease((t-hit)/.08)*fade;
 for(int j=0;j<2;j++){float v=(float)((t*2.6+j*.5)%1),r=zoom*(4+13*v);
 using(var pen=new Pen(Flat(190*(1-v)*on,WaterC),1.7f))g.DrawEllipse(pen,tx-r,ty-r*.42f+2*zoom,2*r,.84f*r);}
 for(int j=0;j<7;j++){float an=j*.9f+(float)t*5;Dot(g,Flat(165*on,WaterC),tx+C(an)*5*zoom,ty+S(an)*2.5f*zoom,zoom*(2.4f+S(t*31+j*2)),zoom*(1.9f+.8f*S(t*27+j)));}
 Splash(g,tx,ty,hit,end,1);}}
 void Bubbles(Graphics g,double a,double len){
 for(int j=0;j<15;j++){
 double born=.02+j*.048;float life=.62f+.32f*Rnd(j+stamp),age=(float)(a-born);
 if(age<0||age>life+.13f)continue;
 float f=Math.Min(1,age/life),go=1-(1-f)*(1-f);
 float size=zoom*(1.8f+4.4f*Rnd(j*1.7+stamp))*Ease(age/.16);
 float side=((Rnd(j*2.3+stamp)*2-1)*15*go+S(t*7+j*2)*1.8f)*zoom;
 var p=Throw(go*(.72f+.36f*Rnd(j*.9)),side,0);p.Y-=7*zoom*f*f;
 if(age>life){
 float v=(age-life)/.13f;
 using(var pen=new Pen(Flat(240*(1-v),WaterC),1.3f))for(int i=0;i<6;i++){float an=i*1.047f+j,r=size*(1+.55f*v),q=r+size*.35f;
 g.DrawLine(pen,p.X+C(an)*r,p.Y+S(an)*r,p.X+C(an)*q,p.Y+S(an)*q);}
 continue;}
 float w=size*(1+.07f*S(t*17+j)),h=size*(1-.07f*S(t*17+j));
 Dot(g,Flat(255,WaterC),p.X,p.Y,w,h);}}
 void Whirl(Graphics g,double a,double len,bool fire){
 float grow=Ease((a-.12)/.3),fade=1-Ease((a-(len-.3))/.3);
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,bottom=ty+17*zoom,H=43*zoom*grow;
 // The throw that feeds it.
 float f1=Ease(a/.15),f0=Ease((a-.42)/.25);
 if(f0<1){
 float ax=aimX,ay=aimY,al=aimLen;aimY+=15*zoom;aimLen=(float)Math.Sqrt(aimX*aimX+aimY*aimY)+.01f;
 Ribbon(g,f0,f1,aimLen*.08f,1.4f*zoom,4*zoom,48,1,Flat(255,fire?FireC:WaterC));
 aimX=ax;aimY=ay;aimLen=al;}
 if(grow<.02f)return;
 const int n=17;
 for(int pass=0;pass<3;pass++)for(int i=0;i<n;i++){
 float h=i/(n-1f),r=zoom*(3.2f+12.8f*(float)Math.Pow(h,1.25))*(.45f+.55f*grow)*(1+.07f*S(t*21-h*9))*(1+.35f*(1-fade));
 float x=tx+S(t*6.5-h*3.6)*3.4f*zoom*h,y=bottom-h*H,q=r*.33f;
 int col=fire?FireC:WaterC;float spin2=(float)(t*(fire?-820:-690)+h*250);
 if(pass==0){using(var pen=new Pen(Flat(255*fade,col),1.3f*zoom*grow))g.DrawArc(pen,x-r,y-q,2*r,2*q,180,180);}
 else if(pass==2)for(int k=0;k<1;k++){
 // Only the part of each turn that passes in front is bright.
 using(var pen=new Pen(Flat(255*fade,col),2.5f*zoom){StartCap=LineCap.Round,EndCap=LineCap.Round}){
 float start=((spin2+k*150)%360+360)%360,sweep=k==0?150:80;
 float lo=Math.Max(start,-4),hi=Math.Min(start+sweep,184);
 if(hi>lo+4)g.DrawArc(pen,x-r,y-q,2*r,2*q,lo,hi-lo);
 lo=Math.Max(start-360,-4);hi=Math.Min(start-360+sweep,184);
 if(hi>lo+4)g.DrawArc(pen,x-r,y-q,2*r,2*q,lo,hi-lo);}}}
 for(int j=0;j<18;j++){
 double cyc=t*1.5+j*.61803;float h=(float)(cyc%1);long id=(long)cyc*18+j;
 float an=(float)(t*11+j*2.4),r=zoom*(6+15*h)*(.9f+.35f*Rnd(id));
 float x=tx+C(an)*r,y=bottom-h*H*1.12f+S(an)*r*.33f;
 float v=fade*grow*S(h*Math.PI);
 if(fire)Dot(g,Flat(245*v,FireC),x,y,zoom*(.6f+.8f*Rnd(id+.3)),zoom*(.7f+1.1f*Rnd(id+.3)));
 else Drop(g,x,y,zoom*(.6f+1.2f*Rnd(id+.3)),v);}
 if(fire)for(int j=0;j<5;j++)Flame(g,tx+(j-2)*3.4f*zoom,bottom+(1.6f-Math.Abs(j-2)*.7f)*zoom,2.5f*zoom*grow,(8+3*S(t*15+j*2))*zoom*grow,j*1.9f,fade);
 else{
 for(int j=0;j<2;j++){float v=(float)((t*2+j*.5)%1),r=zoom*(5+13*v)*grow;using(var pen=new Pen(Flat(200*(1-v)*fade,WaterC),1.6f))g.DrawEllipse(pen,tx-r,bottom-r*.34f,2*r,.68f*r);}
 Splash(g,tx,bottom,stamp+.16,stamp+len-.4,.75f);}}
 void SmallFire(Graphics g,double a,double len){
 const float fly=.24f;
 float tx=mouth.X+aimX,ty=mouth.Y+aimY;
 if(a<fly+.12){
 for(int j=9;j>=0;j--){
 float f=(float)(a-j*.012)/fly;if(f<0||f>1)continue;
 var p=Throw(f,S(t*40+j)*.8f*zoom*j*.2f,aimLen*.16f);float r=zoom*(4.1f-.33f*j);
 Dot(g,Flat(255,FireC),p.X,p.Y,r,r);}}
 double b=a-fly;if(b<0)return;
 float burn=Ease(b/.13)*(1-Ease((a-(len-.26))/.26)),pop=(float)(b/.22);
 if(pop<1)using(var pen=new Pen(Flat(230*(1-pop),FireC),2)){float r=zoom*(3+11*pop);g.DrawEllipse(pen,tx-r,ty-r*.5f+4*zoom,2*r,r);}
 float y=ty+6*zoom,fl=1+.13f*S(t*19);
 Flame(g,tx-3.7f*zoom,y,2.9f*zoom*burn,8.2f*zoom*burn*(1+.2f*S(t*17+1)),1,1);
 Flame(g,tx+3.9f*zoom,y,2.7f*zoom*burn,7.4f*zoom*burn*(1+.2f*S(t*15+4)),4,1);
 Flame(g,tx,y+.8f*zoom,4.6f*zoom*burn,14.5f*zoom*burn*fl,2.5f,1);
 for(int j=0;j<8;j++){float f=(float)((t*1.7+j*.61803)%1);
 Dot(g,Flat(245*(1-f)*burn,FireC),tx+(S(j*4.1)*5+S(t*8+j)*1.6f)*zoom,y-(4+17*f)*zoom,zoom*.75f,zoom*.95f);}
 float gone=(float)((a-(len-.26))/.26);
 if(gone>0)for(int j=0;j<3;j++)Dot(g,Flat(150*S(gone*Math.PI),0x8a8690),tx+S(j*2.2+gone*2)*3*zoom,y-(5+(9+3*j)*gone)*zoom,zoom*(1.8f+1.6f*gone),zoom*(1.6f+1.4f*gone));}
 void FlameThrower(Graphics g,double len){
 const int n=62;const double life=.42,rate=n/life;
 long first=(long)Math.Floor(t*rate);
 float w1=Math.Min(11.5f*zoom,aimLen*.27f);
 for(int layer=0;layer<1;layer++)for(int j=n-1;j>=0;j--){
 long id=first-j;double born=id/rate;if(born<stamp+.02||born>stamp+len)continue;
 float f=(float)((t-born)/life);if(f>=1)continue;
 float side=(Rnd(id)*2-1)*(.6f*zoom+w1*f*f)*(layer==0?1:.62f)+S(t*23-f*9)*1.5f*zoom*f;
 var p=Throw(1.1f*(1-(1-f)*(1-f*.55f)),side,0);
 p.Y-=(6+7*Rnd(id+.5))*zoom*f*f;
 float r=zoom*(1.2f+5.6f*(float)Math.Pow(f,.8))*(1-.62f*Ease((f-.72)/.28))*(layer==0?1:.55f);
 float al=(1-Ease((f-.66)/.34));
 r*=al;Dot(g,Flat(255,FireC),p.X,p.Y,r,r*1.08f);}
 for(int j=0;j<12;j++){
 double cyc=t*1.9+j*.61803;float f=(float)(cyc%1);long id=(long)cyc*12+j;
 double born=t-f/1.9;if(born<stamp||born>stamp+len)continue;
 var p=Throw(.35f+.8f*f,(Rnd(id)*2-1)*(3+13*f)*zoom,0);
 Dot(g,Flat(250*(1-f),FireC),p.X,p.Y-13*zoom*f*f,zoom*.8f,zoom*.8f);}}
 // Sprigatito: 6 a handful of razor leaves, 7 two living vines (as long as the button is held), 8 leaf whirlwind.
 void Leaf(Graphics g,float x,float y,float size,float angle,float turn3,float fade,int kind){
 size*=Ease(fade*1.4f);if(size<.4f)return;
 // turn3 tumbles the leaf: seen edge-on it gets thin, and shows its paler side.
 float c=C(angle),s=S(angle),wide=size*(.14f+.36f*Math.Abs(C(turn3)));
 Func<float,float,PointF> at=(u,v)=>new PointF(x+u*c-v*s,y+u*s+v*c);
 using(var path=new GraphicsPath()){
 path.AddBezier(at(-size,0),at(-size*.45f,-wide*1.5f),at(size*.35f,-wide*1.35f),at(size,0));
 path.AddBezier(at(size,0),at(size*.35f,wide*1.35f),at(-size*.45f,wide*1.5f),at(-size,0));
 using(var b=new SolidBrush(Flat(255,kind==2?PetalC:LeafC)))g.FillPath(b,path);
 }}
 void RazorLeaf(Graphics g,double a,double len){
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,head=(float)Math.Atan2(aimY,aimX);
 for(int j=0;j<6;j++){
 float f=(float)((a-.02-j*.045)/.24);if(f<0)continue;
 float bow=(j%2==0?1:-1)*(5+3.5f*(j/2))*zoom,land3=f-1;
 if(f<1){
 var p=Throw(f,bow*S(f*Math.PI),0);
 Leaf(g,p.X,p.Y,5.2f*zoom*Ease(f/.2f+.3f),head+bow/zoom*.09f*C(f*Math.PI)+.2f*S(t*30+j),(float)t*16+j,1,j%3==1?1:0);
 }else{
 // They burst on the point, then flutter down.
 float v=Math.Min(1.4f,land3*.24f/.5f),an=j*1.047f+.4f,out2=(float)(1-Math.Exp(-v*3.6));
 float x=tx+C(an)*13*zoom*out2+S(t*6+j)*1.8f*zoom*v,y=ty+S(an)*8*zoom*out2+(9*v*v-3*S(Math.Min(1,v)*Math.PI))*zoom;
 Leaf(g,x,y,4.6f*zoom,an+(float)t*3*(j%2*2-1),(float)t*8+j,1-Ease((a-(len-.25))/.25),j%3==1?1:0);}}
 float hit=(float)((a-.26)/.24);
 if(hit>0&&hit<1)using(var pen=new Pen(Flat(235*(1-hit),LeafC),1.8f*zoom*(1-hit)+.4f)){
 float r=zoom*(4+11*hit);g.DrawEllipse(pen,tx-r,ty-r*.6f,2*r,1.2f*r);
 for(int j=0;j<5;j++){float an=j*1.257f+.3f;g.DrawLine(pen,tx+C(an)*r*.8f,ty+S(an)*r*.6f,tx+C(an)*r*1.3f,ty+S(an)*r*.95f);}}}
 // Two living vines: they slip out at the sides of the neck and sway, draw back, then strike dead straight at the pointer, bulb first.
 PointF[] collar=new PointF[2];float[] collarZ=new float[2];float vineSide=1;
 void Vines(Graphics g,double a,double len){
 const float strike=.40f,flight2=.11f;
 float gone=(float)(a-len),grow=Ease(a/.22)*(1-Ease((gone-.14)/.30));
 if(grow<.02f)return;
 float shot=(float)Math.Pow(Math.Max(0,Math.Min(1,(a-strike)/flight2)),1.7)*(1-Ease(gone/.24)),recoil=Ease((a-.27)/.11)*(1-Ease((a-strike)/.05));
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,mx=(collar[0].X+collar[1].X)/2,my=(collar[0].Y+collar[1].Y)/2;
 float dx=tx-mx,dy=ty-my,d=(float)Math.Sqrt(dx*dx+dy*dy)+.01f,ux=dx/d,uy=dy/d,nx=-uy,ny=ux;
 if(a<.12)vineSide=(collar[0].X-collar[1].X)*nx+(collar[0].Y-collar[1].Y)*ny>=0?1:-1;
 float twang=(float)(a>strike+flight2?Math.Exp(-(a-strike-flight2)*11):0);
 const int n=36;var at=new PointF[n+1];
 for(int k=0;k<2;k++){
 // The vine on the far side of the neck passes behind the body, and leans out further to be seen.
 float hid=Ease((collarZ[1-k]-collarZ[k])/zoom/8-.3f);bool far=hid>.1f;
 float s=k==0?vineSide:-vineSide,bx=collar[k].X,by=collar[k].Y,reach=zoom*(25+13*hid-9*recoil)*grow;
 // Swaying: forward, out to its own side and up, like a snake raising its head.
 float ox=ux*.80f+nx*s*.66f,oy=uy*.80f+ny*s*.66f-.18f;ox+=ux*1.1f*hid;oy+=uy*1.1f*hid+.12f*hid;float ol=(float)Math.Sqrt(ox*ox+oy*oy)+.01f;ox/=ol;oy/=ol;
 float ex=tx+nx*s*3.5f*zoom-bx,ey=ty+ny*s*3.5f*zoom-by;
 for(int i=0;i<=n;i++){
 float v=i/(float)n,w=zoom*(1-shot)*grow*(v*(6.2f+3.5f*recoil)*S(v*6.4f-t*11+k*2.1f)+2.4f*S(v*3.14f)*S(t*6+k*1.7f));
 float x=ox*reach*v-oy*w,y=oy*reach*v+ox*w;
 float q=zoom*S(v*Math.PI)*(2.6f*twang*S(t*62+k)+.18f*S(v*9-t*12+k))*shot;
 at[i]=new PointF(bx+x+(ex*v-x)*shot+nx*q,by+y+(ey*v-y)*shot+ny*q);}
 {
 float w=zoom*2.8f,up=0;
 using(var pen=new Pen(Flat(255,VineC),w){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
 for(int i=0;i<n;i++){
 if(far){int X=(int)(at[i+1].X*2),Y=(int)(at[i+1].Y*2);if(X>=0&&Y>=0&&X<W&&Y<W&&pixels[Y*W+X]!=0)continue;}
 g.DrawLine(pen,at[i].X,at[i].Y+up,at[i+1].X,at[i+1].Y+up);}}
 // The bulb rides on the tip: round where the vine enters, pointed ahead, with two seams.
 float angle=(float)Math.Atan2(at[n].Y-at[n-4].Y,at[n].X-at[n-4].X),c=C(angle),z=S(angle),r=3.6f*zoom*grow*(.72f+.28f*shot+.22f*recoil),hx=at[n].X,hy=at[n].Y;
 if(far){int X=(int)(hx*2),Y=(int)(hy*2);if(X>=0&&Y>=0&&X<W&&Y<W&&pixels[Y*W+X]!=0)continue;}
 Func<float,float,PointF> on=(u,v)=>new PointF(hx+(u*c-v*z)*r,hy+(u*z+v*c)*r);
 using(var path=new GraphicsPath()){
 path.AddBezier(on(1.35f,0),on(.75f,-.45f),on(.55f,-1.05f),on(-.15f,-1));
 path.AddBezier(on(-.15f,-1),on(-1.3f,-.95f),on(-1.3f,.95f),on(-.15f,1));
 path.AddBezier(on(-.15f,1),on(.55f,1.05f),on(.75f,.45f),on(1.35f,0));
 using(var b=new SolidBrush(Flat(255,VineC)))g.FillPath(b,path);}}}
 void LeafWhirl(Graphics g,double a,double len){
 float grow=Ease((a-.12)/.3),fade=1-Ease((a-(len-.3))/.3);
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,bottom=ty+17*zoom,H=43*zoom*grow,head=(float)Math.Atan2(aimY+15*zoom,aimX);
 for(int j=0;j<7;j++){
 float f=(float)((a-.02-j*.03)/.2);if(f<0||f>1)continue;
 var p=Throw(f,(j%3-1)*4*zoom*S(f*Math.PI),0);
 Leaf(g,p.X,p.Y+15*zoom*f,4*zoom,head,(float)t*14+j,1,j%3==0?2:j%2);}
 if(grow<.02f)return;
 // Back half, air, front half.
 for(int pass=0;pass<2;pass++){
 for(int i=0;i<11;i++){
 float h=i/10f,r=zoom*(3.5f+13*(float)Math.Pow(h,1.2))*(.45f+.55f*grow),x=tx+S(t*6.5-h*3.6)*3.4f*zoom*h,y=bottom-h*H,q=r*.33f;
 float start=(float)((t*(-700)+h*250)%360+360)%360;
 if(pass==0){using(var pen=new Pen(Flat(255*fade,LeafC),.9f*zoom*grow))g.DrawArc(pen,x-r,y-q,2*r,2*q,190,160);}
 else using(var pen=new Pen(Flat(255*fade,LeafC),1.2f*zoom){StartCap=LineCap.Round,EndCap=LineCap.Round}){
 float lo=Math.Max(start,0),hi=Math.Min(start+120,180);if(hi>lo+4)g.DrawArc(pen,x-r,y-q,2*r,2*q,lo,hi-lo);
 lo=0;hi=Math.Min(start-240,180);if(hi>lo+4)g.DrawArc(pen,x-r,y-q,2*r,2*q,lo,hi-lo);}}
 for(int j=0;j<30;j++){
 float h=(float)((t*.55+j*.61803)%1),an=(float)(-t*(9+3*Rnd(j+.3)))+6.283f*Rnd(j*1.3+.1),front=S(an);
 if((front>0)!=(pass==1))continue;
 float r=zoom*(4.5f+14*(float)Math.Pow(h,1.2))*(.5f+.5f*grow)*(1+.6f*(1-fade));
 float x=tx+S(t*6.5-h*3.6)*3.4f*zoom*h+C(an)*r,y=bottom-h*H*1.08f+front*r*.33f;
 float v=fade*Math.Min(1,S(h*Math.PI)*2.2f);
 Leaf(g,x,y,zoom*(2.6f+2.2f*Rnd(j))*(.8f+.2f*front),(float)Math.Atan2(-C(an)*.33f,S(an))+.5f*S(t*5+j),(float)t*7+j*1.3f,v,j%4==0?2:j%2);}}
 float ring=(float)((t*2)%1),rr=zoom*(5+13*ring)*grow;
 using(var pen=new Pen(Flat(170*(1-ring)*fade,LeafC),1.5f))g.DrawEllipse(pen,tx-rr,bottom-rr*.34f,2*rr,.68f*rr);}
 // Pikachu: 9 (left) a small discharge right at the pointer while the cheeks light up, 10 (right, as long as it is held) the thunder out of both cheeks, 11 a bolt out of a small cloud.
 // Straight strokes with hard corners, white hot inside and yellow at the edge. Where the bolt turns, a thinner branch goes straight on.
 const int BoltC=0xffc400,HotC=0xfffde6,CloudC=0x5d6478;
 List<PointF[]> bolts=new List<PointF[]>();List<float> thick=new List<float>();
 void Strand(PointF a,PointF b,float w,float wild,int n,double id,int forks){
 float dx=b.X-a.X,dy=b.Y-a.Y,d=(float)Math.Sqrt(dx*dx+dy*dy);if(d<3||w<.25f)return;
 float ux=dx/d,uy=dy/d,side=Rnd(id)<.5f?1:-1;var p=new PointF[n+1];p[0]=a;p[n]=b;
 for(int j=1;j<n;j++){
 // Long and short strokes in turn, never the same: that is what makes it look like a discharge.
 float f=(j+(j%2==1?.22f:-.12f)+.22f*(Rnd(id+j*3.7)-.5f))/n,s=side*(j%2==1?1:-1)*wild*(.45f+.75f*Rnd(id+j*1.9));
 p[j]=new PointF(a.X+dx*f-uy*s,a.Y+dy*f+ux*s);}
 bolts.Add(p);thick.Add(w);
 for(int k=0;k<forks;k++){
 int j=1+(int)(Rnd(id+k*7.1)*(n-1.01f));PointF u=p[j-1],v=p[j];float ex=v.X-u.X,ey=v.Y-u.Y,l=(float)Math.Sqrt(ex*ex+ey*ey)+.01f,go=d*(.14f+.16f*Rnd(id+k*2.3));
 // Halfway between the old direction and that of the whole bolt.
 ex=ex/l+ux*.5f;ey=ey/l+uy*.5f;l=(float)Math.Sqrt(ex*ex+ey*ey)+.01f;
 Strand(v,new PointF(v.X+ex/l*go,v.Y+ey/l*go),w*.5f,wild*.38f,3,id+k*13+5,0);}}
 // A stroke that ends in a needle; "more" makes the yellow edge around the white.
 void Needle(Graphics g,Color c,float more){
 using(var b=new SolidBrush(c))for(int i=0;i<bolts.Count;i++){
 var p=bolts[i];int n=p.Length-1;float w=thick[i];
 using(var pen=new Pen(c,1){LineJoin=LineJoin.Round})
 for(int j=0;j<n;j++){
 float q0=w*(1-.55f*j/n)*.5f+more,q1=(j==n-1?0:w*(1-.55f*(j+1)/n)*.5f)+more*(j==n-1?.35f:1),dx=p[j+1].X-p[j].X,dy=p[j+1].Y-p[j].Y,l=(float)Math.Sqrt(dx*dx+dy*dy)+.01f;dx/=l;dy/=l;
 // Each stroke runs a little past the corner: the corner stays sharp.
 float e=j==n-1?more*1.6f:q1*.45f,s=j==0?more*.5f:q0*.45f;
 g.FillPolygon(b,new[]{new PointF(p[j].X-dx*s-dy*q0,p[j].Y-dy*s+dx*q0),new PointF(p[j+1].X+dx*e-dy*q1,p[j+1].Y+dy*e+dx*q1),new PointF(p[j+1].X+dx*e+dy*q1,p[j+1].Y+dy*e-dx*q1),new PointF(p[j].X-dx*s+dy*q0,p[j].Y-dy*s-dx*q0)},FillMode.Winding);}}}
 void Burst(Graphics g,float x,float y,float r,int points,double id,Color c){
 if(r<1)return;var p=new PointF[points*2];float t0=6.283f*Rnd(id);
 for(int j=0;j<p.Length;j++){float q=j%2==1?r*.36f:r*(.62f+.5f*Rnd(id+j)),an=t0+j*3.1416f/points;p[j]=new PointF(x+C(an)*q,y+S(an)*q*.86f);}
 using(var b=new SolidBrush(c))g.FillPolygon(b,p);}
 // From here on nothing is drawn over the character.
 void Behind(Graphics g){
 for(int y=0;y<N;y++){int from=-1;
 for(int x=0;x<=N;x++){bool on=x<N&&pixels[(y*W+x)*2]!=0;if(on&&from<0)from=x;else if(!on&&from>=0){g.ExcludeClip(new Rectangle(from,y,x-from,1));from=-1;}}}}
 // The cheeks are charged: tiny sparks jump around them, below and beside, never over the eyes.
 void Charge(Graphics g,double id,float size){
 if(C(yaw)<-.3f)return;
 int near=collarZ[0]>collarZ[1]?0:1;
 for(int c=0;c<2;c++){
 if(c!=near&&collarZ[near]-collarZ[c]>12*zoom)continue;
 bolts.Clear();thick.Clear();for(int j=0;j<3;j++){float an=-.25f+j*1.25f+.9f*Rnd(id+j*3.3+c*9),r0=3.9f*zoom,r1=r0+(1.6f+2.2f*Rnd(id+j+c*5))*size*zoom;
 Strand(new PointF(collar[c].X+C(an)*r0,collar[c].Y+S(an)*r0),new PointF(collar[c].X+C(an)*r1,collar[c].Y+S(an)*r1),.95f*zoom,.9f*zoom,2,id+j*7+c*31,0);}
 Needle(g,Flat(255,0xff9d00),.5f*zoom);Needle(g,Flat(255,HotC),0);}}
 // Cuddled, the others do not purr: eyes shut and a small heart that floats up. Pikachu's cheeks light up too, with tiny sparks around them.
 double heartAt=-10;
 static void Heart(Graphics g,Color c,float x,float y,float r){
 using(var p=new GraphicsPath())using(var b=new SolidBrush(c)){
 p.AddBezier(x,y+r*.95f,x-r*1.55f,y-r*.05f,x-r*.85f,y-r*1.15f,x,y-r*.38f);
 p.AddBezier(x,y-r*.38f,x+r*.85f,y-r*1.15f,x+r*1.55f,y-r*.05f,x,y+r*.95f);g.FillPath(b,p);}}
 void Cuddle(){
 if(purring&&t-heartAt>1.5)heartAt=t;
 double u=(t-heartAt)/1.35;bool love=u>=0&&u<1&&!dragging&&!InPortal&&t-crash>2.55;
 if(!purring&&!love)return;
 using(var g=Graphics.FromImage(frame)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 if(family==4&&purring&&(long)Math.Floor(t*11)%3!=2)Charge(g,Math.Floor(t*11)*17.3,.8f);
 if(love){
 float grow=Ease(u/.18)*(1-Ease((u-.78)/.22)),r=5.4f*zoom*grow*(1+.08f*S(t*9)),X=mouth.X+(7*S(u*5)-3*S(yaw))*zoom*.6f,Y=mouth.Y-(27+15*(float)u)*zoom;
 if(r>.4f){Heart(g,Color.White,X,Y,r+1.7f*zoom*grow);Heart(g,Flat(255,0xf0465a),X,Y,r);}}}}
 void Thunder(Graphics g,double a,double len,bool sky){
 float tx=mouth.X+aimX,ty=mouth.Y+aimY,cloudY=Math.Max(15*zoom,ty-72*zoom),cloudX=Math.Max(23*zoom,Math.Min(N-23*zoom,tx));
 int near=collarZ[0]>collarZ[1]?0:1;bolts.Clear();thick.Clear();
 double frame2=Math.Floor(t*18),id=frame2*17.3;
 // Real strokes come in bursts: on, a gap, on again.
 bool on=sky?a>.30&&a<.40||a>.45&&a<.52||a>.57&&a<len-.18:a>.05&&a<len-.06&&((long)frame2%5!=4||a<.2);
 if(on){
 float w=(sky?4.6f:2.7f)*zoom*(.8f+.35f*Rnd(id+1));
 if(sky)Strand(new PointF(cloudX+(Rnd(id+2)-.5f)*10*zoom,cloudY+3*zoom),new PointF(tx,ty),w,8.5f*zoom,5,id,3);
 else if(Effect==10)for(int c=0;c<2;c++){
 // One bolt from each cheek. The one on the far side passes behind the head.
 int from=c==0?1-near:near;bool hid=c==0&&collarZ[near]-collarZ[from]>12*zoom;
 float X=collar[from].X,Y=collar[from].Y;Strand(new PointF(X,Y),new PointF(tx,ty),w*.88f,6.2f*zoom,aimLen>70*zoom?6:4,id+c*37,1);
 Strand(new PointF(X,Y),new PointF(tx,ty),w*.36f,8.5f*zoom,aimLen>70*zoom?7:5,id+91+c*23,0);
 if(hid){var was=g.Save();Behind(g);Needle(g,Flat(255,BoltC),1.15f*zoom);Needle(g,Flat(255,HotC),0);g.Restore(was);bolts.Clear();thick.Clear();}}
 // Sparks jumping off the point that was hit.
 bool tiny=Effect==9;int n=sky?6:tiny?5:4;for(int j=0;j<n;j++){float an=(j+Rnd(id+j*2.7))*6.283f/n,r0=(sky?9:tiny?3:5)*zoom,r1=r0+(sky?15:tiny?12:9)*zoom*(.5f+.7f*Rnd(id+j*4.1));
 Strand(new PointF(tx+C(an)*r0,ty+S(an)*r0*.8f),new PointF(tx+C(an)*r1,ty+S(an)*r1*.8f),(sky?1.9f:tiny?1.7f:1.4f)*zoom,(tiny?3f:2.2f)*zoom,3,id+j*5+40,0);}
 Needle(g,Flat(255,BoltC),1.15f*zoom);Burst(g,tx,ty,(sky?13:tiny?7:8)*zoom,sky?9:7,id+3,Flat(255,BoltC));
 Needle(g,Flat(255,HotC),0);Burst(g,tx,ty,(sky?8.5f:tiny?4.2f:5)*zoom,sky?9:7,id+3,Flat(255,HotC));}
 if(a>.02&&a<len-.05)Charge(g,id,1);
 if(sky){
 // The cloud swells before the stroke and shrinks away after it.
 float puff=Ease(a/.22)*(1-Ease((a-(len-.2))/.2)),shake=on?(Rnd(id)-.5f)*1.6f*zoom:0;
 if(puff>.03f)for(int pass=0;pass<2;pass++){
 Color c=pass==0?Color.White:Flat(255,CloudC);float m=pass==0?1.7f*zoom*puff:0;
 float[] cx={-13,-5,5,13,0},cy={1.5f,-4,-5,1,2.5f},cr={6.2f,8,8.6f,6.6f,7};
 for(int j=0;j<5;j++){float r=cr[j]*zoom*puff*(1+.04f*S(t*6+j))+m;Dot(g,c,cloudX+shake+cx[j]*zoom*puff,cloudY+cy[j]*zoom*puff-3*zoom,r,r*.86f);}}}}
 void Water(){
 double a=t-stamp,len=FxLength;
 if(a<.02||a>len+FxTail||dragging)return;
 aimX=(float)(Mid+down.X-screenX)-mouth.X;aimY=(float)(Mid+down.Y-screenY)-mouth.Y;
 aimLen=(float)Math.Sqrt(aimX*aimX+aimY*aimY);
 if(aimLen<2)return;
 using(var g=Graphics.FromImage(frame)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 if(C(yaw)<-.14f){
 for(int y=0;y<N;y++){
 int lo=N,hi=0;
 for(int x=0;x<N;x++){if(pixels[(y*W+x)*2]!=0){lo=Math.Min(lo,x);hi=x;}}
 if(lo<=hi)g.ExcludeClip(new Rectangle(lo,y,hi-lo+1,1));}}
 switch(Effect){
 case 0:WaterJet(g,a,len);break;
 case 1:Bubbles(g,a,len);break;
 case 2:Whirl(g,a,len,false);break;
 case 6:RazorLeaf(g,a,len);break;
 case 7:Vines(g,a,len);break;
 case 8:LeafWhirl(g,a,len);break;
 case 3:SmallFire(g,a,len);break;
 case 9:case 10:Thunder(g,a,len,false);break;
 case 11:Thunder(g,a,len,true);break;
 case 4:FlameThrower(g,len);break;
 default:Whirl(g,a,len,true);break;}}
 }
 void SkinMenu(){
 skins=Say(new ToolStripMenuItem(""),"Skin");
 for(int i=0;i<7;i++){int j=i;var item=Say(new ToolStripMenuItem(""),skinNames[j]);
 item.Click+=delegate{SetSkin(j,true);};skins.DropDownItems.Add(item);}
 skins.DropDownItems.Add(new ToolStripSeparator());
 var edit=Say(new ToolStripMenuItem(""),"Modifica personalizzata");
 string[] fields={"Pelo","Occhi","Contorno"};
 for(int i=0;i<3;i++){int j=i;
 Say(edit.DropDownItems.Add("",null,delegate{
 using(var picker=new ColorDialog{FullOpen=true,Color=Color.FromArgb(-16777216|colors[6,j])}){
 if(picker.ShowDialog()!=DialogResult.OK)return;
 colors[6,j]=picker.Color.ToArgb()&0xffffff;SetSkin(6,true);
 }}),fields[j],"...");}
 Say(edit.DropDownItems.Add("",null,delegate{for(int i=0;i<3;i++)colors[6,i]=colors[0,i];SetSkin(6,true);}),"Ripristina colori");
 skins.DropDownItems.Add(edit);menu.Items.Add(skins);
 try{
 if(File.Exists(SkinPath)){
 var fieldsSaved=File.ReadAllText(SkinPath).Split(' ');
 int[] n=Array.ConvertAll(fieldsSaved,Int32.Parse);
 if(n.Length==4&&n[0]>=0&&n[0]<7&&Array.TrueForAll(n,v=>v>=0&&v<=0xffffff)){
 for(int i=0;i<3;i++)colors[6,i]=n[i+1];SetSkin(n[0],false);return;}
 }}catch(Exception){}
 SetSkin(0,false);
 }
 static int Shade(int col){
 int lum=3*(col>>16)+6*((col>>8)&255)+(col&255);
 return lum<1100?0x47474b:((col>>1)&0x7f7f7f)+0x242424;
 }
 int Tail(float f){
 if(skin==2)return f>.87f||Math.Abs(f-.62f)<.065f||Math.Abs(f-.31f)<.065f?ginger:Fur;
 if(skin==3)return seal;
 if(skin==4&&f>.78f)return cream;
 if(skin==5)return f>.83f?cream:f>.47f?black:orange;
 return Fur;}
 int Foot(float v){
 if(skin==3&&v>.52f)return seal;
 if((skin==4||skin==2)&&v>.72f)return cream;
 return Fur;}
 int Ear(int side){
 if(skin==3)return seal;
 if(skin==5)return side<0?orange:black;
 return Fur;}
 int Face(float x,float y,float z,float ex,float ey){
 float a=Math.Abs(x);int c=Fur;
 if(skin==2){
 if(z>5.3f && (a<1.35f||Math.Abs(a-4.4f)<1.15f&&z>6.8f))c=ginger;
 if(a>8.6f&&y>0&&Math.Abs(z+1)<.95f)c=ginger;
 if(z< -2.7f-.55f*a)c=cream;
 }else if(skin==3){
 if(y>0 && x*x*.68f+z*z<84)c=seal;
 }else if(skin==4){
 if(y>0&&z<4-2.45f*a||z< -6)c=cream;
 }else if(skin==5){
 if(z> -4&&x< -1.4f+.32f*z)c=orange;
 if(z> -3&&x>1.3f-.36f*z)c=black;
 if(y<0&&z>1)c=black;
 }
 if(skin>=1&&skin<=5&&y>0){
 if(Math.Abs(ex)<3.15f&&ex*ex+ey*ey<8.95f)c=black;
 if(a<1.5f&&z< -1.85f&&z> -3.4f+a)c=0xbf6271;
 }
 return c;}
 int Body(float x,float y,float z){
 if(skin==2){
 float line=Math.Abs(y-.24f*x);
 if(z>1.5f&&(line<1.55f||Math.Abs(line-6)<1.35f||Math.Abs(line-12)<1.1f))return ginger;
 if(z< -5)return cream;
 }
 if(skin==4&&(z< -4.7f||y>11&&Math.Abs(x)<6))return cream;
 if(skin==5){
 if((y+8)*(y+8)+(x+3)*(x+3)*.52f+(z-5)*(z-5)*.49f<60)return black;
 if((y-4)*(y-4)+(x-3)*(x-3)*.65f+(z-4)*(z-4)*.52f<53)return orange;
 if((y-6)*(y-6)+(x+7)*(x+7)+(z-1)*(z-1)<28)return orange;}
 return Fur;
 }


 void ball(float a,float b,float z,float radius,int color){sphere(World(a,b,z),radius,color);}
 bool sleeping;
 unsafe void sphere(V p,float radius,int color){
 float scale=zoom*2, cx=N+p.x*scale,cy=N+(p.y*ca-p.z*sa+19)*scale,cz=(p.y*sa+p.z*ca)*scale,r=radius*scale;
 int l=Math.Max(0,(int)(cx-r)),h=Math.Min(W-1,(int)(cx+r)),top=Math.Max(0,(int)(cy-r)),bottom=Math.Min(W-1,(int)(cy+r));
 Used(l,h,top,bottom);
 fixed(float* dep=depth)fixed(int* pix=pixels)fixed(byte* par=parts)
 for(int y=top;y<=bottom;y++){
 float dy=y-cy,rr=r*r-dy*dy;
 if(rr<=0)continue;
 float half=(float)Math.Sqrt(rr)+1;int from=Math.Max(l,(int)(cx-half)),to=Math.Min(h,(int)(cx+half)+1);
 for(int x=from,i=y*W+from;x<=to;x++,i++){
 float dx=x-cx,d=rr-dx*dx;
 if(d<=0)continue;
 float dz=(float)Math.Sqrt(d),v=cz+dz;
 if(v<=dep[i])continue;
 dep[i]=v;par[i]=part;
 pix[i]=unchecked((int)0xff000000)|color;
 }}}

 unsafe void oval3(float a,float b,float z,float w,float len,float height,int color){
 V p=World(a,b,z);
 float co=cYaw,si=sYaw,cr=cRoll,sr=sRoll,pc=this.pc,ps=this.ps,scale=zoom*2;
 float cx=N+p.x*scale,cy=N+(p.y*ca-p.z*sa+19)*scale,cz=(p.y*sa+p.z*ca)*scale,r=Math.Max(w,Math.Max(len,height))*scale;
 int l=Math.Max(0,(int)(cx-r)),h=Math.Min(W-1,(int)(cx+r)),top=Math.Max(0,(int)(cy-r)),bottom=Math.Min(W-1,(int)(cy+r));
 float X=(-sa*si*cr+ca*sr)/w,Y=(sa*co*pc+(ca*cr+sa*si*sr)*ps)/len,Z=((ca*cr+sa*si*sr)*pc-sa*co*ps)/height,A=X*X+Y*Y+Z*Z;
 // The outline on the screen is an ellipse, E*dx*dx+2*F*dx*dy+G*dy*dy=1: each row is looked at only there, plus a margin for the rounding.
 double x1=co*cr/w,y1=(si*pc-co*sr*ps)/len,z1=(-co*sr*pc-si*ps)/height;
 double x2=(-ca*si*cr-sa*sr)/w,y2=(ca*co*pc+(-sa*cr+ca*si*sr)*ps)/len,z2=((-sa*cr+ca*si*sr)*pc-ca*co*ps)/height;
 double s1=x1*X+y1*Y+z1*Z,s2=x2*X+y2*Y+z2*Z,E=x1*x1+y1*y1+z1*z1-s1*s1/A,F=x1*x2+y1*y2+z1*z2-s1*s2/A,G=x2*x2+y2*y2+z2*z2-s2*s2/A;
 bool head=color==-1,coat=part==0&&color==Fur&&w>6&&(skin==2||skin==4||skin==5),swirl=dizzy>.05&&fall<=.5&&t-crash>2.55;
 int plain=unchecked((int)0xff000000)|color;
 // No point of it comes nearer than this: where something nearer is already drawn there is nothing to work out.
 double e1=X*w*w,e2=Y*len*len,e3=Z*height*height;float nearest=cz+(float)Math.Sqrt(e1*e1+e2*e2+e3*e3)*1.001f*scale+.1f;
 fixed(float* dep=depth)fixed(int* pix=pixels)fixed(byte* par=parts)
 for(int y=top;y<=bottom;y++){
 float dy=(y-cy)/scale;
 double most=F*dy*F*dy-E*(G*dy*dy-1.004);
 if(most<0)continue;
 double half=Math.Sqrt(most)/E,middle=-F*dy/E;
 int from=Math.Max(l,(int)(cx+(middle-half)*scale)-1),to=Math.Min(h,(int)(cx+(middle+half)*scale)+2);
 if(from>to)continue;
 Used(from,to,y,y);
 float k1=ca*dy*si,k2=sa*dy*sr,k3=ca*dy*co,k4=-sa*dy*cr;
 for(int x=from,i=y*W+from;x<=to;x++,i++){
 if(dep[i]>=nearest)continue;
 float dx=(x-cx)/scale,ax=dx*co-k1,along=dx*si+k3,rise=k4-ax*sr;
 float xx=(ax*cr-k2)/w,yy=(along*pc+rise*ps)/len,zz=(rise*pc-along*ps)/height;
 float B=xx*X+yy*Y+zz*Z,D=B*B-A*(xx*xx+yy*yy+zz*zz-1);
 if(D<0)continue;
 float q=((float)Math.Sqrt(D)-B)/A,v=cz+q*scale;
 if(v<=dep[i])continue;
 dep[i]=v;par[i]=part;
 if(head){
 float fx=(xx+q*X)*w,fy=(yy+q*Y)*height,fz=(zz+q*Z)*height;
 float ex=fx-(fx<0?-5:5),ey=(.14f+.145f*flinch)*fy-.99f*fz,d2=ex*ex+ey*ey;
 int c=Face(fx,fy,fz,ex,ey); if(fy>0 && (swirl?Swirl(ex,ey,fx<0?-1:1):sleeping?Math.Abs(ex)<2.95f && Math.Abs(ey+1.15f-.23f*ex*ex)<.55f:d2<9+3.6f*flinch && d2>4.5f+2.25f*flinch))c=eye;
 pix[i]=unchecked((int)0xff000000)|c;
 }else if(coat)pix[i]=-16777216|Body(a+(xx+q*X)*w,b+(yy+q*Y)*len,z+(zz+q*Z)*height-19-bob);
 else pix[i]=plain;
 }}}

 double oldX,oldY;
 float gait,turn;
 int[] rows=new int[W*W],columns=new int[W];
 // Each point takes the side that more than half of the square around it is on. Row by row, and only where there is something.
 unsafe void Smooth(){
 int d=(int)(zoom*3.2f),size=2*d+1,l=Math.Max(d,usedLeft-d),r=Math.Min(W-d-1,usedRight+d),top=Math.Max(d+1,usedTop-d),bottom=Math.Min(W-1-d,usedBottom+d);
 if(usedRight<usedLeft)return;
 bool patched=skin>0&&skin<6;int coat=-16777216|Fur,first=usedTop,last=usedBottom;
 Array.Clear(columns,0,W);
 fixed(int* pix=pixels,row=rows,col=columns)fixed(float* dep=depth){
 for(int y=first;y<=last;y++){
 int* q=pix+y*W,o=row+y*W;int sum=0;
 for(int x=l-d;x<l+d;x++)if(q[x]!=0)sum++;
 for(int x=l;x<=r;x++){if(q[x+d]!=0)sum++;o[x]=sum;if(q[x-d]!=0)sum--;}}
 for(int y=Math.Max(first,top-d);y<top+d&&y<=last;y++){int* o=row+y*W;for(int x=l;x<=r;x++)col[x]+=o[x];}
 for(int y=top;y<=bottom;y++){
 if(y+d>=first&&y+d<=last){int* o=row+(y+d)*W;for(int x=l;x<=r;x++)col[x]+=o[x];}
 for(int x=l,k=y*W+l;x<=r;x++,k++){
 if(col[x]*2<size*size)pix[k]=0;
 else if(pix[k]==0){int fill=coat;if(patched){for(int j=1;j<=d;j++){int n=j*W;if(dep[k-n]>-900){fill=pix[k-n];break;}if(dep[k+n]>-900){fill=pix[k+n];break;}if(dep[k-j]>-900){fill=pix[k-j];break;}if(dep[k+j]>-900){fill=pix[k+j];break;}}}pix[k]=fill;}}
 if(y-d>=first&&y-d<=last){int* o=row+(y-d)*W;for(int x=l;x<=r;x++)col[x]-=o[x];}
 }}
 Used(l,r,top,bottom);}
 // For each row the first and the last point that are not empty: outside there is only the shadow, so the large window costs little.
 int[] rowLeft=new int[W],rowRight=new int[W];bool nearSides;
 unsafe void Sketch(){
 int l=W,r=-1;
 for(int y=0;y<W;y++){rowLeft[y]=W;rowRight[y]=-1;}
 fixed(int* all=pixels)for(int y=usedTop;y<=usedBottom;y++){
 int* row=all+y*W;int a=usedLeft,b=usedRight;
 while(a<=b&&row[a]==0)a++;
 if(a>b)continue;
 while(row[b]==0)b--;
 rowLeft[y]=a;rowRight[y]=b;l=Math.Min(l,a);r=Math.Max(r,b);}
 // The border is looked for up to 6 points away without stopping at the sides: near them everything is looked at.
 nearSides=r>=0&&(l<8||r>=W-8);}
 // An empty point near the character belongs to its white border.
 static unsafe int Border(int* all,int m,int border){
 int* q=all+m;
 return m>W*6&&m<W*(W-6)&&(q[-6]!=0||q[6]!=0||q[-W*6]!=0||q[W*6]!=0||q[-4-W*4]!=0||q[4-W*4]!=0||q[-4+W*4]!=0||q[4+W*4]!=0)?border:0;}
 unsafe void Render(){
 Wipe();
 float run=gait;
 bool nap=doze>.74f;
 Stance();
 bob=(1-doze)*(S(phase)*S(phase)*run*.48f+S(t*2)*.34f+humLevel.value*.37f*S(t*52))+doze*(-7+.55f*S(t*2.7));
 float walking=gait*(1-bound);float sway=walking*S(phase+.3),hips=turn*5-1.6f*sway,chest=1.2f*sway;
 float rump=18.2f+bob+walking*S(2*phase-.8)-coil*4+land*3,shoulder=19.2f+bob+walking*S(2*phase+.8)-coil*3+push*4-land*4;
 // Sitting tall; lower when the paws are busy on the keyboard.
 float upright=sit*(1-doze)*(1-typing)*(1-tuck);
 shoulder+=stand*12+sit*2.7f+upright*3.6f; rump+=stand*1.5f-sit*8*(1-doze)-upright*1.2f;
 shoulder+=(16-shoulder)*tuck; rump+=(16-rump)*tuck;
 float drawBack=flinch*3.25f+brace*1.25f; rump-=brace*1.6f;shoulder+=flinch*1.3f+brace*.4f;
 if(model==0){deskY=14;deskZ=1.5f;deskWidth=14;}
 else if(model<3){deskY=11;deskZ=1.5f;deskWidth=14;}
 else if(model<7){deskY=10;deskZ=1.5f;deskWidth=14;}
 else{deskY=7;deskZ=4;deskWidth=12;}
 if(model>0){DrawMud(nap);oldX=x;oldY=y;}else{
 part=0;
 for(int j=0;j<4;j++){
 int a=(j%2)*2-1,b=j<2?1:-1;
 double q=phase/(2*Math.PI)+(a<0?.5:0)+(b<0?.58:0);q-=Math.Floor(q);
 float f=(float)Math.Min(1,q/.46),arc=S(f*Math.PI);
 float reach=(q<.46?2*f*f*(3-2*f)-1:1-(float)((q-.46)/.54)*2)*gait;
 float raw=q<.46?2*f*f*(3-2*f)-1:1-(float)((q-.46)/.54)*2;
 float bend=arc*arc*Math.Max(gait,pivot*.8f);
 float strike=b==1?(a>0?left.value:right.value):0;
 float baseX=b==1?chest:hips,baseZ=b==1?shoulder:rump;
 float px=a*4.8f+baseX,py=b*11.4f,tx=a*5.7f+baseX*.55f,ty=b*11+reach*7,tz=3.65f+bend*4;
 tx+=raw*pivot*(float)pivotSign*b*4.2f; // turning on the spot: feet step sideways around the body
 if(bound>.001f){
 float stagger=a*1.6f*bound;
 py+=b*(stretch*5-coil*3);
 ty+=(b*11-ty)*bound+b*(stretch*(b>0?24:16)-coil*6)+stagger+land*(b>0?5:10);
 tz+=(3.65f-tz)*bound+flight*(b>0?5:8)+(b>0?push*8:land*8);
 bend=bend*(1-bound)+coil*.8f;
 }
 if(b==1){
 py-=stand*4;ty+=(20-ty)*stand;tz+=(33+gait*S(phase)*.45f-tz)*stand;
 strike*=1-stand;tx-=a*stand*.7f;
 }else{ty+=stand*6;py+=stand*5;}
 if(b>0){
 py-=5*sit+.6f*upright+drawBack-reachOut;ty-=4.2f*upright;
 ty-=1.6f*brace;
 if(a==1){
 tx+=(4.8f-tx)*wash;
 ty+=(19-ty)*wash+wipe*1.2f;
 tz+=(22-tz)*wash+wipe*10;
 }
 }else{
 py+=sit*4-1.6f*brace;
 ty+=sit*8+upright*3.5f;tx+=a*1.6f*upright;
 }
 if(strike>.002f){
 V on;Nearest(px,py,baseZ,x,y,yaw,out on);
 tx+=(on.x-tx)*strike;ty+=(on.y-1.15f-ty)*strike;tz+=(on.z-tz)*strike+(a>0?upLeft.value:upRight.value)*(1-stand);}
 if(b==1&&a==1&&claw>0){ty+=10*claw;tz+=27*claw;}
 ty+=(b*7-ty)*doze;tz+=(4-tz)*doze;
 py+=(b*4-py)*tuck;ty+=(b*4-ty)*tuck;tz+=(12-tz)*tuck;
 if(b==1&&typing>.001f){
 int w=a>0?0:1;V key=Desk(pawU[w].value,pawV[w].value,4.1f+4.2f*(1-tapC[w].value));
 tx+=(key.x-tx)*typing;ty+=(key.y-ty)*typing;tz+=(key.z-tz)*typing;}
 // Two links of 9.5 units. Move the shoulder and bend the joint, never scale the limb.
 float ik=b==1?Math.Max(Ease(strike*3),Math.Max(Ease(typing),a==1?claw:0)):0;
 float dyL=ty-py,dzL=tz-baseZ,dxL=tx-px;
 float len=(float)Math.Sqrt(dxL*dxL+dyL*dyL+dzL*dzL);
 if(len>19 && ik>.001f){
 float fix=19/len;
 tx=px+dxL*fix;ty=py+dyL*fix;tz=baseZ+dzL*fix;}
 float norm=(float)Math.Sqrt(dyL*dyL+dzL*dzL)+.001f;
 float joint=(float)Math.Sqrt(Math.Max(0,90.25f-len*len*.25f));
 float jy=b*joint*dzL/norm,jz=-b*joint*dyL/norm;
 if(b==1&&a==1&&wash>.02f)part=3;
 for(int i=0;i<=18;i++){
 float v=i/18f,k=1-v;
 float curve=4*v*k*(1-strike)*(1-.76f*stretch);
 float xx=px*k+tx*v+a*.95f*curve;
 float yy=py*k+ty*v-b*curve*(1.15f+2.6f*bend)+b*S(v*6.28)*curve*(b>0?1.1f:1.75f);
 float zz=baseZ*k+tz*v;if(b>0){zz-=stand*3.1f*4*v*k;yy+=stand*(1.15f+2.6f*bend)*curve;}
 float tent=2*Math.Min(v,k);
 xx+=(px*k+tx*v-xx)*ik;yy+=(py*k+ty*v+jy*tent-yy)*ik;zz+=(baseZ*k+tz*v+jz*tent-zz)*ik;
 ball(xx,yy,zz,2.45f+3.65f*k*k+.75f*v*v*v,Foot(v));}
 if(strike>.6f){V tip=Screen2(new V(tx,ty+1.15f,tz));tapX=tip.x/2;tapY=tip.y/2;}
 oval3(tx,ty+1.15f,tz,3.42f,4.35f,3.55f,Foot(1));part=0;
 }
 oldX=x;oldY=y;
 float front=16-7*doze-1.2f*upright+reachOut*.8f,head=31.2f+bob-10.2f*doze+3.4f*upright;
 front+=stretch*8-coil*4-stand*10;head+=stand*11-coil*4-land*5-stretch*3+push*2;
  float hx=chest*.6f-turn*1.8f+wash*1.35f-6*doze;
 front-=flinch*5.8f+brace*1.25f;head+=2.15f*flinch;front-=sit*7;head+=sit*2-wash*4-lick*1.4f;
 front+=(5-front)*tuck;head+=(18-head)*tuck;hx*=1-tuck;
 head+=walking*.75f*S(phase*2+.1);
 for(int i=0;i<=26;i++){
 float v=i/26f,k=1-v;
 float side=hips*k+chest*v+(1.45f-turn*3)*S(Math.PI*v);
 float waist=S(Math.PI*v);
 float offset= -11+22*v+stand*(6-10*v)+(2*v-1)*(stretch*6-coil*3);
 offset+=reachOut*v+.4f*upright*(1-v)-(sit*5+.6f*upright)*v;
 offset-=brace*1.15f*(1-v)+drawBack*v*v;offset*=1-.56f*tuck;
 float h=rump*k+shoulder*v-.9f*flinch*v+(1.25f+coil*4-stretch*1.2f)*waist+1.8f*v*v;
 float w=8.75f-1.05f*waist-.6f*v+4*tuck+sit*k;
 oval3(side,offset,h,w,4.7f+3.6f*C(Math.PI*v)*C(Math.PI*v)-1.4f*flinch*v*v,w+.6f,Fur);} oval3((hips+chest)*.5f+.9f-turn*1.6f,-.5f-sit*2-1.5f*upright+reachOut*.4f,(rump+shoulder)*.5f-1.35f-1.35f*doze,8.05f+4.95f*doze+7.25f*tuck,13.5f-stand*4+stretch*6-coil*2+2.5f*doze+2.1f*tuck,9.15f-1.15f*doze+6.6f*tuck,Fur);
 for(int i=0;i<=10;i++){
 float v=i*.1f;
 oval3(chest*(1-v)+hx*v,(9-2*stand-sit*4-drawBack+reachOut)*(1-v)+front*v+stretch*4*(1-v)-1.3f*flinch*S(Math.PI*v),shoulder+1+(head-shoulder-1)*v,8.4f-.95f*S(v*Math.PI),8.6f-.85f*flinch,6,Fur);} if(upright>.02f){
 // Folded hind legs: a thigh on each side.
 part=4;
 for(int a=-1;a<=1;a+=2)oval3(hips+a*(6.2f+1.4f*upright),-5.2f,rump-3.2f+4*(1-upright),1+3.9f*upright,2+6*upright,2+5*upright,Fur);
 }
 part=1;for(int i=0;i<=40;i++){
 float f=i/40f;
 float wrap=Math.Max(tuck,Ease((doze-.14*f)/.86));
 float tailX=hips*(1-f)+f*(7+4*S(t*2+f*2)+turn*7+gait*3*S(phase-3*f));
 float tailY=-13-6*S(f*2.1f)-stretch*(5+19*f);
 float tailZ=rump+2+brace*f*5+(28-stretch*22)*f;
 // Sitting: down to the floor and round one flank, stopping by the hind foot; only the tip stirs.
 float seat=sit*(1-wrap),bow=f*2.25f,ring=13.5f+2.6f*S(f*2.6f)+1.6f*f*f*S(t*2.1);
 tailX+=(hips*(1-f)-ring*S(bow)-tailX)*seat;tailY+=(-4.5f-ring*C(bow)*.92f-tailY)*seat;
 tailZ+=(3.1f+(rump-8.5f)*(float)Math.Pow(1-f,5)+1.5f*f*f*(1+S(t*2.1+1))-tailZ)*seat;
 float angle=wrap*f*3.9f;
 ball(tailX*(1-wrap)-16*S(angle),tailY*(1-wrap)-16*wrap*C(angle),tailZ+(5+9*tuck-tailZ)*wrap,2.85f-1.65f*f*(1-wrap),Tail(f));}
 part=2;double yawBody=yaw,rollBody=roll;
 head+=headDip;
 if(Math.Abs(headTurn)+Math.Abs(headTilt)>.002f){
 // Express the same head centre in axes turned by headTurn and tilted by headTilt.
 float cr=C(roll),sr=S(roll),ax=hx*cr-(head-17)*sr,up=hx*sr+(head-17)*cr,bx=ax*C(headTurn)-front*S(headTurn);
 front=ax*S(headTurn)+front*C(headTurn);roll+=headTilt;cr=C(roll);sr=S(roll);
 hx=bx*cr+up*sr;head=17-bx*sr+up*cr;yaw+=headTurn;}
 sleeping=nap||fall>.5||purring||wash>.45;
 if(lick>.05f)oval3(hx+1,front+10,head-5-lick,1.8f,1+lick*2,1.2f,0xff8493);
 oval3(hx,front,head,12.7f,11.8f,10.6f,-1);
 for(int a=-1;a<=1;a+=2)for(int i=0;i<=16;i++){
 float f=i/16f;
 oval3(hx+a*(7.2f+.25f*f),front-1-5*flinch*f,head+5+(11-8*tuck-2*flinch)*f,5.45f-3.85f*f,5-3.7f*f,3-1.4f*f,Ear(a));}
 yaw=yawBody;roll=rollBody;
 part=0;Smooth();Edges();}
 DrawKeyboard();
 var bits=frame.LockBits(new Rectangle(0,0,N,N),ImageLockMode.WriteOnly,PixelFormat.Format32bppPArgb);
 int* dst=(int*)bits.Scan0;
 Sketch();
 int border=-16777216|(model>0?0xffffff:rim);
 int shadeX=(int)(20*zoom)+1,shadeY=(int)(8.1f*zoom)+1;
 fixed(int* all=pixels)for(int j=0;j<N;j++){
 int* line=dst+j*N;
 for(int i=0;i<N;i++)line[i]=0;
 if(Math.Abs(j-Mid-20*zoom)<=shadeY)for(int i=Mid-shadeX;i<=Mid+shadeX;i++){
 float X=(i-Mid)/zoom,Y=(j-Mid)/zoom-20;float v=Math.Max(0,1-X*X/390-Y*Y/65);line[i]=(int)(46*Math.Max(0,Math.Min(1,(v-.30f-lift*.006f)*9*zoom))/(1+Math.Max(0,lift)*.05f))<<24;}
 // What these two rows and the six above and below reach: further out there is not even the border.
 int a=W,z=-1;
 if(nearSides){a=0;z=W-1;}
 else{
 for(int y=Math.Max(0,2*j-6);y<=Math.Min(W-1,2*j+7);y++){if(rowLeft[y]<a)a=rowLeft[y];if(rowRight[y]>z)z=rowRight[y];}
 if(z<0)continue;}
 for(int i=Math.Max(0,(a-7)/2),end=Math.Min(N-1,(z+6)/2);i<=end;i++){
 int k=2*j*W+i*2,n=0,c0=all[k],c1=all[k+1],c2=all[k+W],c3=all[k+W+1];
 if(c0==0)c0=Border(all,k,border);if(c1==0)c1=Border(all,k+1,border);if(c2==0)c2=Border(all,k+W,border);if(c3==0)c3=Border(all,k+W+1,border);
 if(c0!=0)n++;if(c1!=0)n++;if(c2!=0)n++;if(c3!=0)n++;
 if(n==0)continue;
 int r=(c0>>16&255)+(c1>>16&255)+(c2>>16&255)+(c3>>16&255),g=(c0>>8&255)+(c1>>8&255)+(c2>>8&255)+(c3>>8&255),b=(c0&255)+(c1&255)+(c2&255)+(c3&255);
 line[i]=(n*255/4)<<24|(r/4)<<16|(g/4)<<8|b/4;
 }}
 frame.UnlockBits(bits);Symbols(nap);if(model==0)Impact();else{Water();Cuddle();}Speak(frameTime);
 }
 double screenX,screenY;double frameTime=.016;
 float tapX,tapY; // where the paw is, for tests
 void Impact(){
 double elapsed=t-impactAt;
 if(elapsed<0||elapsed>.26||dragging)return;
 float v=(float)(elapsed/.26),r=zoom*(3+11*(1-(1-v)*(1-v))),cx=(float)(Mid+down.X-screenX),cy=(float)(Mid+down.Y-screenY);
 using(Graphics g=Graphics.FromImage(frame)){
 g.SmoothingMode=SmoothingMode.AntiAlias;
 using(var edge=new Pen(Color.FromArgb((int)(135*(1-v)),50,38,24),2.8f))
 using(var ring=new Pen(Color.FromArgb((int)(250*(1-v)),255,233,165),1.6f)){
 for(int j=0;j<2;j++){g.DrawArc(edge,cx-r,cy-r*.38f,2*r,.76f*r,8+j*180,161);g.DrawArc(ring,cx-r,cy-r*.38f,2*r,.76f*r,8+j*180,161);}
 for(int j=0;j<7;j++){float a=j*.8976f;
 float X=cx+r*1.16f*C(a),Y=cy+r*.44f*S(a)-8*S(v*Math.PI);
 g.DrawLine(ring,X,Y,X+3*C(a),Y-2);}}}}
 // Accumulate approach in screen coordinates, excluding motion of the cat itself.
 double approach,approachStart,lastIn=-10,scareStart=-10,retreatLeft;
 bool wary,backStep;
 Channel recoilBody,recoilHead;
 float flinch,brace;
 void Approach(double mx,double my,double dx,double dy,double dt,bool blocked){
 double length=Math.Sqrt(dx*dx+dy*dy),motion=Math.Sqrt(mx*mx+my*my);
 double facingX=S(yaw),facingY=ca*C(yaw);
 double scale=Math.Sqrt(facingX*facingX+facingY*facingY);
 double fx=facingX/scale,fy=facingY/scale;
 double forward=dx*fx+dy*fy;
 double inward=Math.Sqrt((dx-mx)*(dx-mx)+(dy-my)*(dy-my))-length;
 bool slow=mouseSpeed<210;
 bool close=length<75*zoom && forward>length*.58;
 if(blocked||!slow||t-lastIn>.55||motion>0&&inward<-.4*motion){
 approach=0;
 if(blocked||!slow||t-lastIn>.55||inward<-1.5){wary=false;retreatLeft=0;}
 }
 if(!blocked&&slow&&motion>0&&inward>.52*motion&&(close||wary&&forward>0)){
 if(approach==0)approachStart=t;
 lastIn=t;approach+=inward/zoom;
 if(!wary&&approach>=3.7&&t-approachStart>=.075){
 wary=true;scareStart=t;retreatLeft=6*zoom;
 }
 if(wary)retreatLeft=Math.Min(33*zoom,retreatLeft+inward);
 }
 if(Backing)wary=true;
 double age=t-scareStart;
 flinch=recoilHead.To(wary?1+.21*Math.Exp(-Math.Pow((age-.14)/.09,2)):0,wary?29:12,dt);
 brace=recoilBody.To(wary?Ease((age-.10)/.19):0,wary?23:12,dt);
 if(wary&&age>.23&&retreatLeft>0){
 double step=Math.Min(retreatLeft,(52+retreatLeft*3)*zoom*dt*Ease((age-.23)/.12));
 x-=fx*step;y-=fy*step;retreatLeft-=step;backStep=step>.001;
 }
 }
 // ---- Bunting. Come slowly near the cat, from any side: it draws back a little and watches. Only then, and only once the pointer
 // stays still, it walks up nose first and sniffs it, rubs cheek and ear on it, drags its whole flank along it, turns round and
 // does the other side, purring.
 double backAt=-10,backLeft,backDone,stillFor,rubSniff;
 bool Backing{get{return backAt>0;}}
 void StopBack(){backAt=-10;wary=false;rubDone=t;rubIn=0;}
 void DrawBack(Point p,double mx,double my,double range,bool free,double dt){
 double age=t-backAt,motion=Math.Sqrt(mx*mx+my*my);
 double inward=Math.Sqrt((p.X-mx-x)*(p.X-mx-x)+(p.Y-my-y)*(p.Y-my-y))-range;
 if(!free||mouseSpeed>300||range>170*zoom||age>4){StopBack();return;}
 if(motion>0&&inward>0)backLeft=Math.Max(0,Math.Min(42*zoom-backDone,backLeft+inward));
 double swing=Ang(Math.Atan2(p.X-x,(p.Y-y)/ca)-yaw)*(1-Math.Exp(-dt*8));yaw+=swing;rubStep=Math.Abs(swing)*9;
 if(age>.23&&backLeft>0&&range>1){
 double step=Math.Min(backLeft,(52*zoom+backLeft*3)*dt*Ease((age-.23)/.12));
 x-=(p.X-x)/range*step;y-=(p.Y-y)/range*step;backLeft-=step;backDone+=step;backStep=step>.001;}
 stillFor=motion>0||backLeft>0?0:stillFor+dt;
 if(stillFor<.35)return;
 backAt=-10;wary=false;rubAt=t;rubPass=0;rubX=p.X;rubY=p.Y;
 double dx=p.X-x;rubDir=Math.Abs(dx)>9*zoom?Math.Sign(dx):S(yaw)>=0?1:-1;
 RubLeg(.5);rubWalk*=1.5;rubSniff=1;}
 double rubAt=-10,rubStart,rubDone=-10,rubSeen=-10,rubX,rubY,rubFromX,rubFromY,rubYaw0,rubWalk;
 float rubIn,headTurn,headTilt,headDip,rubLean;int rubPass,rubDir=1;
 Channel turnC2,tiltC2,dipC2,leanC2;
 bool Rubbing{get{return rubAt>0;}}
 // time, lateral, forward, height of the spot touching the pointer; head turn, tilt, dip; body lean.
 static readonly float[,] RubKeys={
 {0,0,28.6f,27,0,0,-1.5f,0},{.22f,0,27.2f,29,0,.08f,-1,0},{.55f,8.6f,24.2f,29,.40f,.30f,-1.5f,.02f},{.85f,11.2f,18,33,.05f,.46f,-3,.04f},
 {1.12f,6,26,28,.36f,.12f,1,.02f},{1.45f,10.8f,19.5f,34,.02f,.48f,-2.5f,.05f},{1.80f,10.4f,12.5f,34,-.30f,.34f,.5f,.08f},
 {2.15f,9.6f,5,23,-.30f,.10f,1.5f,.11f},{2.60f,9.2f,-4,20,-.12f,0,1,.11f},{3.00f,8,-12,21,0,0,0,.07f},{3.30f,3.5f,-17,24,0,0,0,0}};
 const double RubPassTime=3.30;
 static float RubKey(double s,int c){
 int n=RubKeys.GetLength(0),i=0;while(i<n-2&&s>RubKeys[i+1,0])i++;
 float a=RubKeys[i,0],b=RubKeys[i+1,0],h=b-a,u=(float)Math.Max(0,Math.Min(1,(s-a)/h)),p=RubKeys[i,c],q=RubKeys[i+1,c];
 float m0=i>0?(q-RubKeys[i-1,c])/(b-RubKeys[i-1,0])*h:0,m1=i<n-2?(RubKeys[i+2,c]-p)/(RubKeys[i+2,0]-a)*h:0;
 float u2=u*u,u3=u2*u;
 return (2*u3-3*u2+1)*p+(u3-2*u2+u)*m0+(3*u2-2*u3)*q+(u3-u2)*m1;}
 // Where the cat must stand for that spot to be under the pointer.
 void RubSpot(double s,double facing,out double ox,out double oy){
 double keep=yaw;yaw=facing;V w=World(-rubDir*RubKey(s,1),RubKey(s,2),RubKey(s,3));yaw=keep;
 ox=-zoom*w.x;oy=-zoom*(w.y*ca-(w.z-lift)*sa+19);}
 void RubLeg(double wait){
 rubStart=t;rubFromX=x-rubX;rubFromY=y-rubY;rubYaw0=yaw;double ox,oy;RubSpot(0,rubDir*1.32,out ox,out oy);
 double way=Math.Sqrt((ox-rubFromX)*(ox-rubFromX)+(oy-rubFromY)*(oy-rubFromY)/(ca*ca))/zoom,swing=Math.Abs(Ang(rubDir*1.32-yaw));
 rubWalk=Math.Max(wait,Math.Max(.2+way/145,swing/5.5));}
 void StopRub(){rubAt=-10;rubDone=t;rubIn=0;idle=t;}
 void Rub(Point p,double mx,double my,double range,bool free,double dt){
 double motion=Math.Sqrt(mx*mx+my*my);
 if(Backing)DrawBack(p,mx,my,range,free,dt);
 else if(!Rubbing){
 double inward=Math.Sqrt((p.X-mx-x)*(p.X-mx-x)+(p.Y-my-y)*(p.Y-my-y))-range;
 if(motion>0){if(inward>.2*motion)rubIn+=(float)(inward/zoom);else if(inward<0)rubIn=Math.Max(0,rubIn+2*(float)(inward/zoom));rubSeen=t;}
 // Once invited it stops washing and gets up.
 bool invited=rubIn>9&&rest>0;if(invited)rest=0;
 if(t-rubSeen>.7&&!invited||mouseSpeed>210||!free||t-rubDone<1.2||range>110*zoom)rubIn=0;
 if(rubIn>9&&wash<.12f){
 rubIn=0;backAt=scareStart=t;backLeft=20*zoom;backDone=stillFor=0;rest=0;makeRoom=false;mode=0;pace=new Channel();}
 }else{
 double follow=1-Math.Exp(-dt*13);rubX+=(p.X-rubX)*follow;rubY+=(p.Y-rubY)*follow;
 if(!free||mouseSpeed>(t-rubStart<rubWalk+rubSniff?155:620)||Math.Sqrt((p.X-rubX)*(p.X-rubX)+(p.Y-rubY)*(p.Y-rubY))>42*zoom)StopRub();}
 float h=0,q=0,d=0,l=0;
 if(Rubbing){
 double a=t-rubStart,s=a-rubWalk-rubSniff,goal=rubDir*1.32,ox,oy;
 if(s>=RubPassTime){
 if(++rubPass>=2)StopRub();
 else{rubDir=-rubDir;rubSniff=0;RubLeg(.75);a=0;s=-rubWalk;goal=rubDir*1.32;}}
 if(Rubbing){
 double wasX=x,wasY=y,wasYaw=yaw,near=Ease(a/rubWalk);
 yaw=rubYaw0+Ang(goal-rubYaw0)*Ease(a/(rubWalk*.92));
 RubSpot(Math.Max(0,s),goal,out ox,out oy);
 x=rubX+rubFromX+(ox-rubFromX)*near;y=rubY+rubFromY+(oy-rubFromY)*near;
 double fwd=(x-wasX)*S(yaw)+(y-wasY)/ca*C(yaw);backStep=fwd<-.05*zoom;
 rubStep=Math.Abs(Ang(yaw-wasYaw))*9;
 float side2=-rubDir;double k=Math.Max(0,s);
 if(s>-.15){h=side2*RubKey(k,4);q=-side2*RubKey(k,5);d=RubKey(k,6);l=-side2*RubKey(k,7);}
 else if(rubSniff>0&&a>rubWalk*.7){h=.07f*S(t*5);d=-1.5f+1.7f*S(t*17);} // sniffing
 if(s>.15)purrEnd=t+(rubPass==1&&s>RubPassTime-.3?1.1:.2);}}
 headTurn=turnC2.To(h,17,dt);headTilt=tiltC2.To(q,17,dt);headDip=dipC2.To(d,17,dt);rubLean=leanC2.To(l,12,dt);}
 double rubStep;
 // ---- Movement. mode 0 stands and looks, 1 walks softly after a slow pointer, 2 runs.
 const double Leash=62;
 int mode;
 bool turning,makeRoom,ripStarted;
 double pointerV,rest,impactAt=-10,pendingAt=-10,portalAt=-10,burstAt=-10,restYaw=.48;
 int burst,side=1,pendingAction;
 float lookUp,lookSide;Channel lookUpC,lookSideC;
 float pivot,claw,hop,hopPitch;
 double pivotSign=1,dragVX,dragVY,swayP,swayR,swayPV,swayRV;
 Channel pivotC,pace;
 Rectangle desk;
 static double Ang(double a){return Math.Atan2(Math.Sin(a),Math.Cos(a));}
 // The desktop is torn open, the character jumps in, then comes out of the left border.
 const double RipIn=1.0,RipOut=.95;
 double PortalAge{get{return (t-portalAt)*1.7;}}
 bool InPortal{get{return PortalAge<RipIn+RipOut;}}
 // Below the pointer the cat, seen from the front, rises towards it: Step adds a little distance there.
 // How far it stays from the pointer: enough to see what is being clicked, near enough for the effects to fit in the window.
 new double Margin(double dx,double dy){return model>0?Math.Min(Mid-42,112*zoom):Math.Max(46,72*Math.Sqrt(dx*dx+dy*dy)/Math.Max(1,Math.Sqrt(dx*dx+dy*dy/(ca*ca))))*zoom;}
 double Follow(double dt,double gap,bool hold){
 if(hold){mode=0;pace=new Channel();return 0;}
 double fast=330*zoom,first=(model>0?46:Leash)*zoom;
 if(mode==0){
 if(gap>150*zoom||gap>first&&pointerV>fast)mode=2;
 else if(gap>20*zoom&&pointerV<fast)mode=1;}
 else if(gap<1.2)mode=0;
 else if(mode==1&&(gap>150*zoom||gap>first&&pointerV>fast*1.2))mode=2;
 else if(mode==2&&gap<24*zoom&&pointerV<fast*.6)mode=1;
 double goal=mode==2?Math.Min(3600*zoom,gap*11+130*zoom):mode==1?Math.Min(235*zoom,14*zoom+gap*3.6):0;
 return Math.Min(gap,Math.Max(0,pace.To(goal,mode==0?30:20,dt))*dt);}
 // The rest clock starts once the character has taken its place, and is never cut short: when it has to go, it finishes washing and gets up.
 bool RestClock(double dt,bool leave,bool now){
 if(rest<=0)return false;
 if(now){rest=0;return false;}
 if(leave){if(rest>.8&&rest<3.95)rest+=3*dt;else rest=0;}
 else if(model>0||rest>.8||t-stamp>2.2)rest+=dt; // after a tap it waits, attentive, before washing
 else rest=Math.Min(.8,rest+dt);
 return rest>0;}
 // ---- Text. With the text bar under the pointer the character keeps off the line: it waits above it, or below where there is no room.
 // While text is being selected it leaves the whole selection free, and clicks belong to the text: no paw, no effect, no carrying.
 bool overText,textPress,shy;
 double textAt=-10,textEnd=-10;int keysBefore;
 Point selA,selB;int textSide=-1;double spotX,spotY;
 bool Selecting{get{return textPress||textEnd>0;}}
 void Reading(Point p,int k,Rectangle area){
 if(overText)textAt=t;
 bool text=t-textAt<.2,fresh=pressed!=0||(k&~keysBefore)!=0;keysBefore=k;
 if(fresh&&!dragging){
 textPress=text&&!InPortal&&!parked;textEnd=-10;
 if(textPress){selA=selB=p;crash=-5;purrEnd=t;pendingAt=-10;balled=makeRoom=false;FinishRoll();}}
 // A drag begun beside the text has reached it and is selecting: let go at once and leave the selection free, from where it began.
 if(text&&!fresh&&(k&1)!=0&&!textPress&&!InPortal&&!parked){
 textPress=true;textEnd=dashAt=pendingAt=-10;selA=pressAt;crash=-5;purrEnd=t;swatUntil=Math.Min(swatUntil,t-.2);dragging=balled=makeRoom=false;FinishRoll();}
 if(textPress){selB=p;if(k==0&&!fresh){textPress=false;textEnd=t;}}
 else if(textEnd>0){
 // The selection stays readable until the pointer goes on to something else.
 int far=(int)(70*zoom);
 if(!text||p.X<Math.Min(selA.X,selB.X)-far||p.X>Math.Max(selA.X,selB.X)+far||p.Y<Math.Min(selA.Y,selB.Y)-far||p.Y>Math.Max(selA.Y,selB.Y)+far)textEnd=-10;}
 bool was=shy;shy=(textPress||text&&!dragging&&(k==0||fresh))&&!parked&&!InPortal;
 if(!shy)return;
 pressed=0;
 bool sel=Selecting;
 double up=50*zoom,down2=31*zoom,free=(sel?9:17)*zoom,top=(sel?Math.Min(selA.Y,selB.Y):p.Y)-12,bottom=(sel?Math.Max(selA.Y,selB.Y):p.Y)+13;
 double above=top-free-down2,below=bottom+free+up;
 bool roomUp=above-up>=area.Top,roomDown=below+down2<=area.Bottom;
 if(!was)textSide=y>=below-6&&roomDown?1:-1;
 // The selection grows away from where it began: stay behind it.
 if(textPress&&Math.Abs(p.Y-selA.Y)>14)textSide=p.Y>selA.Y?-1:1;
 if(textSide<0&&!roomUp&&roomDown)textSide=1;else if(textSide>0&&!roomDown&&roomUp)textSide=-1;
 if(!roomUp&&!roomDown){
 // Nearly the whole screen is selected: to the emptier edge.
 spotX=p.X-area.Left>area.Right-p.X?area.Left+50*zoom:area.Right-50*zoom;spotY=Math.Max(area.Top+up,Math.Min(area.Bottom-down2,y));return;}
 // It moves only as much as needed, so that it is not a distraction.
 double slack=(sel?400:60)*zoom,reach=(textPress?4000:sel?260:105)*zoom;
 spotY=textSide<0?Math.Max(area.Top+up,Math.Max(above-slack,Math.Min(above,y))):Math.Min(area.Bottom-down2,Math.Min(below+slack,Math.Max(below,y)));
 spotX=Math.Max(area.Left+45*zoom,Math.Min(area.Right-45*zoom,Math.Max(p.X-reach,Math.Min(p.X+reach,x))));}
 bool InTheWay{get{return shy&&(textSide<0?y>spotY+6*zoom:y<spotY-6*zoom);}}
 void Act(Point p){
 if(parked||shy)return;
 if(model==0){Paw(p);return;}
 down=p;
 double dx=p.X-x,dy=p.Y-y,range=Math.Sqrt(dx*dx+dy*dy);
 if(range>150*zoom){pendingAt=t;pendingAction=action;rest=0;mode=2;return;}
 pendingAt=-10;stamp=t;rest=0;makeRoom=true;}
 // The cat always touches the pointer. Close by it only stretches a front paw (left click, paw on the left of the screen);
 // further away it dashes up, feet on the ground, and arrives with the paw on it.
 const float Arm=18.6f,MaxLean=12;
 double dashAt=-10,dashTime=.3,dashStep,contactAt=-10,fromX,fromY,toX,toY,toYaw,stepFrom=-10;
 float reachOut;
 bool Dashing{get{return t-dashAt<dashTime+.08;}}
 bool Swatting{get{return model==0&&t<swatUntil+.16;}}
 // Where, along the line of sight through the pointer, a paw is closest to its shoulder.
 float Nearest(float sx,float sy,float sz,double bodyX,double bodyY,double facing,out V best){
 double ox=(down.X-bodyX)/zoom,oy=(down.Y-bodyY)/zoom,c=Math.Cos(facing),n=Math.Sin(facing);
 float least=1e9f;best=new V();
 for(float z=4;z<=40;z+=.5f){
 double wy=(oy-19+z*sa)/ca;
 float a=(float)(ox*c-wy*n),b=(float)(ox*n+wy*c);
 float d=(float)Math.Sqrt((a-sx)*(a-sx)+(b-sy)*(b-sy)+(z-sz)*(z-sz)),cost=d+1.5f*Math.Max(0,sy+5-b);
 if(cost<least){least=cost;best=new V(a,b,z);}}
 return least;}
 // How far the chest must lean out for the paw to arrive; more than MaxLean means it cannot.
 float Need(double bodyX,double bodyY,double facing,float seat){
 float need=0;V v;
 for(int k=-1;k<=1;k+=2){
 bool uses=k>0?(mirrored?pawRight:pawLeft):(mirrored?pawLeft:pawRight);
 if(!uses)continue;
 float l=0;for(;l<=MaxLean+30;l+=1)if(Nearest(4.8f*k,11.4f-5.6f*seat+l,19.6f+6.3f*seat,bodyX,bodyY,facing,out v)<=Arm)break;
 need=Math.Max(need,l);}
 return need;}
 void Paw(Point p){
 if(Dashing)return;
 double dx=p.X-x,dy=p.Y-y,range=Math.Sqrt(dx*dx+dy*dy);
 makeRoom=false;
 pendingAt=-10;stamp=t;down=p;mode=0;pace=new Channel();
 pawLeft=action!=0;pawRight=action!=1;mirrored=C(yaw)>0;
 fromX=toX=x;fromY=toY=y;toYaw=yaw;stepFrom=t;dashAt=-10;contactAt=t+.15;
 if(rest>0&&sit>.6f&&doze<.3f&&Need(x,y,yaw,1)<=MaxLean)rest=.7;
 else{
 if(sit>.3f||doze>.3f)contactAt+=.10;
 rest=0;
 double ux=range>1?dx/range:0,uy=range>1?dy/range:0,go=Math.Max(0,range-Margin(dx,dy));
 if(range>12*zoom)toYaw=Math.Atan2(dx,dy/ca);
 mirrored=Math.Cos(toYaw)>0;
 for(int i=0;i<40;i++,go+=zoom){toX=x+ux*go;toY=y+uy*go;if(Need(toX,toY,toYaw,0)<=MaxLean-2||go>=range)break;}
 if(go>23*zoom){
 dashAt=t;dashTime=.12+Math.Min(.38,go/zoom/1500);contactAt=t+dashTime+.05;}}
 swatUntil=contactAt+.07;impactAt=contactAt;
 if(rest<=0)makeRoom=true;} // having touched it, it steps back
 // Lift, tap, stay down as long as the button is held, come back.
 double swatUntil=-10;bool pawLeft,pawRight,mirrored;
 Channel upLeft,upRight,reachC;
 void Swat(int k,double dt){
 if(model>0||dragging||InPortal)swatUntil=Math.Min(swatUntil,t-.2);
 if(k!=0&&t>=swatUntil&&t-swatUntil<.09)swatUntil=t;
 double a=t-contactAt+.15,b=t-swatUntil;
 bool on=model==0&&b<.4;
 double reach=on?(.7*Ease(a/.09)+.3*Ease((a-.08)/.07))*(1-Ease(b/.20)):0;
 double up=on?8*Ease(a/.08)*(1-Ease((a-.09)/.06))+4*S(Math.PI*Math.Max(0,Math.Min(1,b/.20))):0;
 bool l=mirrored?pawRight:pawLeft,q=mirrored?pawLeft:pawRight;
 left.To(l?reach:0,95,dt);right.To(q?reach:0,95,dt);
 upLeft.To(l?up:0,95,dt);upRight.To(q?up:0,95,dt);
 reachOut=reachC.To(on&&reach>0?Math.Min(MaxLean,Need(x,y,yaw,sit*(1-doze)))*Math.Min(1,reach*1.15):0,60,dt);}
 void StartPortal(Point p){
 portalAt=t;side=S(yaw)>=0?1:-1;
 if(x+100*zoom>desk.Right)side=-1;else if(x-100*zoom<desk.Left)side=1;
 stamp=crash=purrEnd=waitUntil=impactAt=pendingAt=dashAt=swatUntil=-10;rest=0;rubAt=backAt=-10;makeRoom=dragging=false;mode=0;ripStarted=true;FinishRoll();}
 // Short scripted moves write the pose directly; the pointer cannot interrupt them.
 void Choreography(double dt){
 claw=hop=hopPitch=0;
 if(InPortal){
 double a=PortalAge;
 if(a<RipIn){
 yaw+=Ang(side*1.2-yaw)*(1-Math.Exp(-dt*24));
 claw=Ease(a/.13)*(1-Ease((a-.17)/.09));
 double u=Math.Max(0,Math.Min(1,(a-.52)/.30));
 coil=Ease((a-.36)/.12)*(1-Ease((a-.50)/.07));
 stretch=flight=S(Math.PI*u);bound=Math.Max(coil,Ease(u*6));if(a>.85)bound=0;
 push=S(Math.PI*Math.Min(1,u*2));land=0;hop=8*S(Math.PI*u);hopPitch=.34f*C(Math.PI*u)*Ease(u*8);
 }else{
 a-=RipIn;x=corner.X;y=corner.Y;
 if(ripStarted){yaw=1.25;turnRate=new Channel();ripStarted=false;}
 double u=Math.Max(0,Math.Min(1,(a-.16)/.44));
 flight=.5f*S(Math.PI*u);stretch=.8f*S(Math.PI*u);coil=0;push=0;
 land=Ease((u-.9)/.1)*(1-Ease((a-.68)/.2));bound=Math.Max(Ease(1-(a-.7)/.18)*(u<1?1:land),0);
 hop=(float)(96*u*(1-u));hopPitch=.38f*C(Math.PI*u)*(1-Ease((a-.58)/.1));
 }
 gait=0;oldX=x;oldY=y;return;}
 dashStep=0;
 if(model==0&&Dashing){
 double u=Math.Max(0,Math.Min(1,(t-dashAt)/dashTime)),wasX=x,wasY=y;
 yaw+=Ang(toYaw-yaw)*(1-Math.Exp(-dt*24));u=.5*u+.5*Ease(u);
 x=fromX+(toX-fromX)*u;y=fromY+(toY-fromY)*u;
 // The legs run for the ground covered.
 dashStep=Math.Sqrt((x-wasX)*(x-wasX)+(y-wasY)*(y-wasY)/(ca*ca))/zoom;}
 }
 // Whole-body attitude, needed both to draw and to hang the character from the pointer.
 void Stance(){
 double age=t-crash,mag=Math.Abs(spin);
 tuck=Math.Max(Ease(mag/.20)*Ease(Math.Abs(spinGoal-spin)/.2),ballC.value);
 double pitch=-Math.Sign(spin)*Math.PI*2*Ease((mag%1-.085)/.83)+hopPitch+swayP*stand;
 pc=C(pitch);ps=S(pitch);
 roll=fall*1.52+(age<.55?.29*S(age*29)*(1-fall)*Ease(age/.12)*(1-Ease((age-.39)/.16)):0)+swayR*stand+rubLean;
 lift=-(model>0?17-BallR:.6f)*tuck-fall*5+flight*9+hop;}
 // While it is carried the body trails behind the movement and swings back like a pendulum.
 void Sway(double mx,double my,double dt){
 double ease=1-Math.Exp(-dt*11);
 dragVX+=((dragging?mx/Math.Max(.004,dt)/zoom:0)-dragVX)*ease;
 dragVY+=((dragging?my/Math.Max(.004,dt)/zoom/ca*.55:0)-dragVY)*ease;
 double si=S(yaw),co=C(yaw),ahead=dragVX*si+dragVY*co,across=dragVX*co-dragVY*si;
 double goalP=-(model>2?.38:model==0?.13:.85)*Math.Tanh(ahead/620),goalR=-(model>2?.36:model==0?.09:.75)*Math.Tanh(across/620);
 int n=1+(int)(dt/.008);double h=dt/n;
 for(int i=0;i<n;i++){
 swayPV+=(95*(goalP-swayP)-6.2*swayPV)*h;swayP+=swayPV*h;
 swayRV+=(95*(goalR-swayR)-6.2*swayRV)*h;swayR+=swayRV*h;
 // The hanging hind legs are a second, looser pendulum.
 trailPV+=(float)((70*(Math.Max(-.75,Math.Min(.75,-.10*swayPV+1.1*goalP))-trailP)-5*trailPV)*h);trailP+=(float)(trailPV*h);
 trailRV+=(float)((70*(Math.Max(-.6,Math.Min(.6,-.10*swayRV+1.1*goalR))-trailR)-5*trailRV)*h);trailR+=(float)(trailRV*h);}
 double fuss=dragging?Math.Min(1,Math.Sqrt(dragVX*dragVX+dragVY*dragVY)/420):0;
 struggle+=(float)((fuss-struggle)*(1-Math.Exp(-dt*(fuss>struggle?9:2.2))));
 kick+=dt*(5.5+7*struggle);}
 void Step(Point p,int k,double dt,bool loading){
 frameTime=dt;
 double mx=p.X-prev.X,my=p.Y-prev.Y,motion=Math.Sqrt(mx*mx+my*my);
 // The hand's speed, over three frames because the positions do not come evenly, and on a 4K screen the same gesture covers twice the points.
 Rectangle full=Screen.FromPoint(p).Bounds;double dense=Math.Max(1,Math.Min(full.Width,full.Height)/1080.0);
 mouseSpeed=Math.Max((motion+motion1+motion2)/Math.Max(.015,dt+time1+time2)/(zoom*dense),mouseSpeed*Math.Exp(-dt*13));
 motion2=motion1;motion1=motion;time2=time1;time1=dt;
 pointerV+=(motion/Math.Max(.004,dt)-pointerV)*(1-Math.Exp(-dt*9));
 Reading(p,k,Screen.FromPoint(p).WorkingArea);
 bool wasDragging=dragging;
 Gestures(p,k,dt,loading);Daze(dt);
 if(wasDragging&&!dragging)makeRoom=true;
 Point dest=parked?corner:shy?new Point((int)spotX,(int)spotY):p;
 double dx=dest.X-x,dy=(dest.Y-y)/ca,range=Math.Sqrt(dx*dx+dy*dy*ca*ca);
 double delta=Ang(Math.Atan2(dx,dy)-yaw);
 rubStep=0;backStep=false;Rub(p,mx,my,range,model==0&&!shy&&!parked&&!InPortal&&!Dashing&&!Swatting&&!dragging&&!busy&&k==0&&!Rolled&&t-crash>2.55&&t-stamp>.6&&doze<.4f&&mode<2&&!running,dt);
 bool scripted=InPortal||Dashing||Rubbing,frozen=t-crash<2.55||busy||purring;
 double margin=parked||shy?0:Margin(dx,dy*ca)+(model==0?zoom*Math.Max(16*dy,-34*dy)*ca/Math.Max(1,range):0),gap=Math.Max(0,range-margin);
 if(t-pendingAt<1.2&&!shy&&gap<20*zoom&&!scripted&&!parked){action=pendingAction;Act(p);}
 Approach(mx,my,dx,dy*ca,dt,model==0||shy||scripted||makeRoom||parked||k!=0||dragging||frozen||Rolled||running||t-stamp<.48||doze>.12f);
 if(wary)frozen=true;
 // Rest: sit, wash, sleep.
 bool acting=InTheWay||(model>0||rest<=0)&&(k!=0||t-stamp<.6||Swatting)||dragging||FxActive||scripted||Rolled||frozen;
 if(parked){
 if(t-lastKey<2.4||InPortal)rest=0;
 else if(rest<=0){if(AtDesk)rest=.0001;}
 else rest+=dt;
 }else{
 RestClock(dt,gap>20*zoom,acting);
 // It sits down where it stopped, and only turns to show its face.
 if(rest<=0&&!acting&&!makeRoom&&mode==0&&t-idle>.7&&t-stamp>1.2&&sit<.05f&&doze<.05f){
 side=Math.Abs(x-p.X)>12*zoom?x>p.X?1:-1:S(yaw)>0?-1:1;
 restYaw=(model>0?-.62:-1.1)*side;rest=.0001;}}
 bool low=sit>.14f||doze>.14f||typing>.1f;
 bool hold=balled||frozen||dragging||scripted||parked||low||Swatting;
 if(InTheWay&&gap>12*zoom&&!hold)mode=2;
 double step=Follow(dt,gap,hold);
 double aim=dist0(dx,dy)>5&&!frozen&&!dragging&&!scripted&&!parked&&!Rolled&&rest<=0?Ang((shy&&gap>7*zoom?Math.Atan2(dest.X-x,(dest.Y-y)/ca):Facing(p.X-x,(p.Y-y)/ca))-yaw):0,limit=mode==2?18:mode==1?10:6;
 if(step>0&&range>.01){
 // Turn first, then go: no sideways sliding.
 double facing=Math.Max(.12,Math.Cos(delta)),ratio=step*facing/range;
 x+=dx*ratio;y+=dy*ca*ratio;}
 else if(makeRoom&&!hold&&k==0){
 double d=Math.Max(0,margin-range);
 if(d<1.5||mode>0)makeRoom=false;
 else{
 double go=Math.Min(d,(model>0&&FxActive?300:150)*zoom*dt),ux=range>3?-dx/range:-S(yaw),uy=range>3?-dy*ca/range:-C(yaw)*ca;
 x+=ux*go;y+=uy*go;backStep=true;}}
 else if(makeRoom&&model>0&&FxActive&&range<margin&&range>1){
 double go=Math.Min(margin-range,300*zoom*dt);x-=dx/range*go;y-=dy*ca/range*go;backStep=true;}
 // A short step in, while the paw is already rising.
 if(Swatting&&!Dashing&&dashAt<stamp&&rest<=0&&!dragging){
 double u0=Ease((t-dt-stepFrom)/(contactAt-stepFrom)),u1=Ease((t-stepFrom)/(contactAt-stepFrom));
 if(u0<1&&u1>u0){double q=(u1-u0)/(1-u0);x+=(toX-x)*q;y+=(toY-y)*q;}
 if(t<contactAt+.02)yaw+=Ang(toYaw-yaw)*(1-Math.Exp(-dt*26));aim=0;}
 if(balled&&spin==0&&!parked){aim=Ang(.45*(S(yaw)<0?-1:1)-yaw);limit=5;}
 // Waiting, it turns to show its face.
 if(busyFor>.3){aim=Ang(.4*(S(yaw)<0?-1:1)-yaw);limit=6;}
 if(parked&&!InPortal){restYaw=.48;aim=Ang(.48-yaw);}
 else if(rest>0)aim=Ang(restYaw-yaw);
 if(dragging){
 double v=Math.Sqrt(dragVX*dragVX+dragVY*dragVY);
 aim=v>45?Ang(Math.Atan2(dragVX,dragVY)-yaw):0;limit=1.5+Math.Min(6,v/70);}
 if(Swatting)aim=0;
 if(!turning&&Math.Abs(aim)>(mode>0||dragging?.05:.42))turning=true;
 else if(turning&&Math.Abs(aim)<.035)turning=false;
 double rate=turnRate.To(turning?Math.Max(-limit,Math.Min(limit,aim*9)):0,24,dt)*(1-doze)*(spin==0&&!wary&&!scripted?1:0);
 yaw+=rate*dt;
 if(Math.Abs(rate)>.05)pivotSign=Math.Sign(rate);
 if(!parked&&mode==2&&pace.value>270*zoom)fastUntil=t+.18;
 Pace(dt,gap/zoom,hold||Rolled);
 Rectangle r=Screen.FromPoint(dest).Bounds;
 if(!parked&&!scripted&&!SystemInformation.VirtualScreen.Contains((int)x,(int)y)){x=p.X;y=p.Y;}
 if(Screen.AllScreens.Length==1&&!dragging&&!scripted){
 x=Math.Max(r.Left+24*zoom,Math.Min(r.Right-24*zoom,x));
 y=Math.Max(r.Top+(model>0?42:26)*zoom,Math.Min(r.Bottom-26*zoom,y));}
 double moved=Math.Sqrt((x-oldX)*(x-oldX)+(y-oldY)*(y-oldY)/(ca*ca))/zoom+rubStep+dashStep;
 // Led by the front paws the cat walks along on its hind legs, one step for the ground really covered; the others hang.
 bool led=dragging&&model==0;
 if(dragging)moved=led?Math.Sqrt(mx*mx+my*my/(ca*ca))/zoom:0;
 speed=moved/Math.Max(.001,dt);
 turn=steer.To(Math.Max(-1,Math.Min(1,aim)),13,dt);
 // Slow means small steps, not long ones in slow motion.
 double amount=speed<1.5?0:.24+.76*Math.Min(1,speed/110);
 if(led)amount=speed<1.5?0:.35+.65*Math.Min(1,speed/85);
 gait=stride.To(amount,17,dt);
 pivot=pivotC.To(dragging||mode==2?0:Math.Min(1,Math.Abs(rate)/2.4)*(1-Math.Min(1,amount*1.4)),16,dt);
 phase+=(backStep?-1:1)*Math.Min((model>6?46:33)*dt,moved*Math.PI/(model>6?10.4:15)/Math.Max(.3,amount))*(1-bound)+Math.Abs(rate)*dt*4.7*pivot;
 Choreography(dt);
 Swat(k,dt);
 // Mudkip and Litten follow the pointer with their head: up, down and to the sides.
 bool watch=model>0&&!parked&&!scripted&&!dragging&&!frozen&&!Rolled&&doze<.1f&&wash<.2f;
 double hx2=p.X-x,hy2=(y-13*zoom)-p.Y;
 lookUp=lookUpC.To(watch?Math.Max(-.38,Math.Min(.85,.8*Math.Atan2(hy2,Math.Abs(hx2)*.6+34*zoom))):model>0&&busyFor>0?.16+.05*S(t*3.1):0,9,dt);
 lookSide=lookSideC.To(watch&&range>12*zoom?Math.Max(-.75,Math.Min(.75,.85*Ang(Facing(p.X-x,(p.Y-y)/ca)-yaw))):model>0&&busyFor>0?.20*S(t*2.3):0,9,dt);
 Sway(mx,my,dt);Stance();
 if(dragging&&model<3){
 double follow=(1-Math.Exp(-dt*145))*stand;
 V hold2=World(0,21,33);
 x+=(p.X-x-zoom*hold2.x)*follow;y+=(p.Y-y-zoom*(hold2.y*ca-hold2.z*sa+19))*follow;}
 screenX=x;screenY=y;
 Render();
 if(dragging&&model>2){
 // Use the two animated toe joints, including pendulum and yaw, as the handle.
 int h1=family==4?15:17,h2=family==4?19:23;V l=ProjectMud(bones[h1].Apply(bones[h1].pivot)),r0=ProjectMud(bones[h2].Apply(bones[h2].pivot));
 double grabX=(l.x+r0.x)*.25-Mid,grabY=(l.y+r0.y)*.25-Mid;
 double strength=Ease(stand/.94);
 screenX=oldX=x=x+(p.X-grabX-x)*strength;
 screenY=oldY=y=y+(p.Y-grabY-y)*strength;
 }}
 // Standing still, Mudkip and Litten never turn their back: with the pointer above they stay in profile and look up.
 double lookSign=1;
 double Facing(double dx,double dy){
 double to=Math.Atan2(dx,dy);
 if(model==0||mode>0)return to;
 if(Math.Abs(dx)>22*zoom)lookSign=Math.Sign(dx);
 return Math.Abs(to)>1.45?1.45*(Math.Abs(to)>1.6?lookSign:Math.Sign(to)):to;}
 static double dist0(double a,double b){return Math.Sqrt(a*a+b*b);}
 // ---- Torn desktop.
 Bitmap stage=new Bitmap(N,N,PixelFormat.Format32bppPArgb);
 static readonly float[] Jag={0,.10f,-.16f,.13f,-.08f,.20f,-.13f,.11f,-.18f,.15f,-.10f,.07f,0};
 PointF[] Tear(float cx,float cy,float w,float h,float grow,bool edge){
 var pts=new PointF[26];
 for(int e=0;e<2;e++)for(int j=0;j<13;j++){
 float v=j/12f,s=(float)Math.Pow(Math.Max(0,S(v*Math.PI)),.62);
 float jag=Jag[e==0?j:(j*5)%13]*w*(s>0?1:0);
 float half=w*s+jag*Math.Min(1,s*2)+grow*Math.Min(1,s*2.5f);
 float slant=edge?0:(v-.5f)*-.42f*w*2;
 float xx=e==0?cx+slant-(edge?0:half):cx+slant+half;
 pts[e==0?j:25-j]=new PointF(xx,cy+(v-.5f)*(2*h+grow*2));}
 return pts;}
 void DrawTear(Graphics g,PointF[] outer,PointF[] inner,float cx,float cy,float w,float h){
 if(w<.6f)return;
 using(var b=new SolidBrush(Color.FromArgb(70,0,0,0))){g.TranslateTransform(2,3);g.FillPolygon(b,outer);g.TranslateTransform(-2,-3);}
 g.FillPolygon(Brushes.White,outer);
 using(var pen=new Pen(Color.FromArgb(150,120,125,140),1))g.DrawPolygon(pen,outer);
 using(var path=new GraphicsPath()){
 path.AddPolygon(inner);
 using(var b=Bands(new LinearGradientBrush(new RectangleF(cx-w*2-2,cy-h-2,w*4+4,2*h+4),Color.FromArgb(255,20,14,44),Color.FromArgb(255,86,40,128),70f)))g.FillPath(b,path);
 var old=g.Save();g.SetClip(path,CombineMode.Intersect);
 for(int j=0;j<16;j++){float q=.6f+.4f*S(t*9+j*2);Dot(g,Al(230*q,j%3==0?0xffd9f4:0xffffff),cx+(Rnd(j)*2-1)*w*1.1f,cy+(Rnd(j+.5)*2-1)*h*.86f,.7f+.7f*Rnd(j+.2),.7f+.7f*Rnd(j+.2));}
 using(var pen=new Pen(Color.FromArgb(120,0,0,0),4))g.DrawPath(pen,path);
 g.Restore(old);}}
 void Scraps(Graphics g,float cx,float cy,double a){
 if(a<0||a>.6)return;
 for(int j=0;j<9;j++){
 float vx=(Rnd(j+3)*2-1)*95*zoom,vy=-(30+70*Rnd(j+7))*zoom,f=(float)a;
 float X=cx+vx*f,Y=cy+(Rnd(j)-.5f)*40*zoom+vy*f+190*zoom*f*f,s=(1.6f+2*Rnd(j+1))*zoom,an=(float)a*(8+6*Rnd(j))+j;
 var tri=new[]{new PointF(X+s*C(an),Y+s*S(an)),new PointF(X+s*C(an+2.3),Y+s*S(an+2.3)),new PointF(X+s*.8f*C(an+4),Y+s*.8f*S(an+4))};
 int al=(int)(255*(1-Ease((a-.38)/.22)));
 using(var b=new SolidBrush(Color.FromArgb(al,255,255,255)))g.FillPolygon(b,tri);
 using(var pen=new Pen(Color.FromArgb(al/2,90,95,110),1))g.DrawPolygon(pen,tri);}}
 Bitmap Compose(){
 if(!InPortal)return frame;
 double a=PortalAge;
 using(var g=Graphics.FromImage(stage)){
 g.Clear(Color.Transparent);g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBilinear;
 if(a<RipIn){
 float cx=Mid+side*56*zoom,cy=Mid-2*zoom,h=43*zoom*Ease((a-.17)/.12);
 float open=Ease((a-.22)/.18)*(1-Ease((a-.80)/.15)),w=17*zoom*open;
 float u=(float)Math.Max(0,Math.Min(1,(a-.52)/.30));
 var inner=Tear(cx,cy,w,h,0,false);var outer=Tear(cx,cy,w,h,3.4f*zoom*Math.Min(1,open*3),false);
 DrawTear(g,outer,inner,cx,cy,w,h);
 // Claw marks open the way.
 if(a>.13&&a<.36){float f=Ease((a-.13)/.10),fade=1-Ease((a-.26)/.1);
 for(int j=-1;j<=1;j++){float X=cx+j*8*zoom;
 var p0=new PointF(X+9*zoom,cy-40*zoom);var p1=new PointF(X+9*zoom-18*zoom*f,cy-40*zoom+80*zoom*f);
 using(var pen=new Pen(Al(170*fade,0x1a1430),4.4f*zoom*.8f){StartCap=LineCap.Triangle,EndCap=LineCap.Triangle})g.DrawLine(pen,p0,p1);
 using(var pen=new Pen(Al(255*fade,0xffffff),1.9f*zoom){StartCap=LineCap.Triangle,EndCap=LineCap.Triangle})g.DrawLine(pen,p0,p1);}}
 if(u<1){
 float size=1-.42f*Ease((u-.25)/.75),X=Mid+side*56*zoom*Ease(u*.92+.04)*(u>0?1:0),Y=Mid-2*zoom*u;
 if(u>.42f){
 // Past the threshold only what is still on this side, or inside the hole, can be seen.
 using(var path=new GraphicsPath(FillMode.Winding)){
 path.AddPolygon(inner);
 using(var region=new Region(path)){
 region.Union(side>0?new RectangleF(0,0,cx-w*.55f,N):new RectangleF(cx+w*.55f,0,N,N));
 g.SetClip(region,CombineMode.Replace);}}}
 g.DrawImage(frame,new RectangleF(X-Mid*size,Y-Mid*size,N*size,N*size),new RectangleF(0,0,N,N),GraphicsUnit.Pixel);
 g.ResetClip();}
 Scraps(g,cx,cy,a-.2);
 }else{
 a-=RipIn;
 float border=Mid+desk.Left-corner.X,cy=Mid-9*zoom,h=39*zoom*Ease(a/.10);
 float open=Ease((a-.03)/.14)*(1-Ease((a-.66)/.2)),w=15*zoom*open;
 float u=(float)Math.Max(0,Math.Min(1,(a-.16)/.44));
 g.SetClip(new RectangleF(border,0,N,N));
 DrawTear(g,Tear(border,cy,w,h,3.6f*zoom*Math.Min(1,open*3),true),Tear(border,cy,w,h,0,true),border,cy,w,h);
 if(a>.1)g.DrawImage(frame,-(1-u)*(1-u*.15f)*104*zoom,0);
 Scraps(g,border+8*zoom,cy,a-.05);
 g.ResetClip();}}
 return stage;}
 // Windows' own volume, of the device the sound comes out of now. Only read, never changed.
 [ComImport,Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevices{
 [PreserveSig] int EnumAudioEndpoints(int flow,int state,out IntPtr all);
 [PreserveSig] int GetDefaultAudioEndpoint(int flow,int role,out IDevice device);}
 [ComImport,Guid("D666063F-1587-4E43-81F1-B948E807363F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IDevice{
 [PreserveSig] int Activate(ref Guid id,int context,IntPtr p,[MarshalAs(UnmanagedType.IUnknown)] out object made);
 [PreserveSig] int OpenPropertyStore(int access,out IntPtr store);
 [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);}
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)] interface IVolume{
 [PreserveSig] int A(IntPtr p);[PreserveSig] int B(IntPtr p);[PreserveSig] int C(out int n);
 [PreserveSig] int D(float v,IntPtr c);[PreserveSig] int E(float v,IntPtr c);[PreserveSig] int F(out float v);
 [PreserveSig] int GetMasterVolumeLevelScalar(out float v);
 [PreserveSig] int G(int ch,float v,IntPtr c);[PreserveSig] int H(int ch,float v,IntPtr c);[PreserveSig] int I(int ch,out float v);[PreserveSig] int J(int ch,out float v);
 [PreserveSig] int K(bool m,IntPtr c);[PreserveSig] int GetMute(out bool m);}
 IDevices devices;IVolume sound;string soundId;double soundAt=-10,askedAt=-10;
 static void Free(object o){if(o!=null)Marshal.ReleaseComObject(o);}
 void Listen(){
 if(t-askedAt<.045)return;askedAt=t;
 try{
 if(t-soundAt>2||t<soundAt){
 soundAt=t;
 if(devices==null)devices=(IDevices)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")));
 IDevice d;string id=null;
 if(devices.GetDefaultAudioEndpoint(0,1,out d)==0&&d!=null){d.GetId(out id);
 // Other loudspeakers or headphones: their volume is a new starting point, nobody changed it.
 if(id!=soundId||sound==null){Free(sound);sound=null;level=-1;object made;Guid g=typeof(IVolume).GUID;if(d.Activate(ref g,23,zero,out made)==0)sound=(IVolume)made;soundId=id;}
 Free(d);}
 else{Free(sound);sound=null;soundId=null;}}
 float v;bool m;
 if(sound!=null&&sound.GetMasterVolumeLevelScalar(out v)==0&&sound.GetMute(out m)==0)Loud(v,m);
 else{Loud(-1,false);sound=null;}
 }catch(Exception){sound=null;level=-1;soundAt=t+3;}}
 [DllImport(U)] static extern bool GetIconInfo(IntPtr h,out Info i);
 static readonly IntPtr bar=LoadCursor(zero,(IntPtr)32513);IntPtr barSeen;bool barWas;
 // The system text bar, or one drawn by the program itself (as Word does): narrow, tall, held by the middle, as wide at the very ends as anywhere.
 bool TextBar(IntPtr h){
 if(h==bar)return true;
 if(h==barSeen)return barWas;
 barSeen=h;barWas=false;if(h==zero)return false;
 foreach(int id in new[]{32512,32514,32515,32516,32640,32641,32642,32643,32644,32645,32646,32648,32649,32650,32651})if(h==LoadCursor(zero,(IntPtr)id))return false;
 Info i;if(!GetIconInfo(h,out i))return false;
 try{using(var b=Image.FromHbitmap(i.mask)){bool[,] on=i.color==zero?null:Solid(i.color);barWas=BarShape(on??Drawn(b,i.color==zero),i.x,i.y);}}
 catch(Exception){}
 finally{DeleteObject(i.mask);if(i.color!=zero)DeleteObject(i.color);}
 return barWas;}
 // The points a pointer covers. Old pointers say it with their mask; coloured ones, such as those of Illustrator and of web pages, with their own transparency, and their mask may be blank.
 static bool[,] Drawn(Bitmap b,bool twoPlanes){
 int w=b.Width,h=twoPlanes?b.Height/2:b.Height;var on=new bool[w,h];
 for(int y=0;y<h;y++)for(int x=0;x<w;x++)on[x,y]=(b.GetPixel(x,y).ToArgb()&0xffffff)==0||twoPlanes&&(b.GetPixel(x,y+h).ToArgb()&0xffffff)!=0;
 return on;}
 static bool[,] Solid(IntPtr color){
 using(var b=Image.FromHbitmap(color)){
 if(b.PixelFormat!=PixelFormat.Format32bppRgb)return null;
 int w=b.Width,h=b.Height;var on=new bool[w,h];var row=new int[w];bool any=false;
 var d=b.LockBits(new Rectangle(0,0,w,h),ImageLockMode.ReadOnly,PixelFormat.Format32bppRgb);
 try{for(int y=0;y<h;y++){Marshal.Copy(new IntPtr(d.Scan0.ToInt64()+(long)y*d.Stride),row,0,w);for(int x=0;x<w;x++){int alpha=row[x]>>24&255;any|=alpha!=0;on[x,y]=alpha>127;}}}
 finally{b.UnlockBits(d);}
 return any?on:null;}}
 static bool BarShape(bool[,] on,int hx,int hy){
 int w=on.GetLength(0),h=on.GetLength(1),l=w,r=-1,top=h,bottom=-1;var from=new int[h];var to=new int[h];
 for(int y=0;y<h;y++){from[y]=w;to[y]=-1;for(int x=0;x<w;x++)
 if(on[x,y]){from[y]=Math.Min(from[y],x);to[y]=x;l=Math.Min(l,x);r=Math.Max(r,x);top=Math.Min(top,y);bottom=y;}}
 int tall=bottom-top+1,wide=r-l+1;
 if(tall<9||wide*1.5>tall||hx<l-1||hx>r+1||hy<top+tall*.2||hy>bottom-tall*.15)return false;
 int ends=0,edge=Math.Max(2,tall/7);
 for(int j=0;j<edge;j++)ends=Math.Max(ends,Math.Min(to[top+j]-from[top+j],to[bottom-j]-from[bottom-j])+1);
 // As small as the one of VectorCraft, three points by eleven, it is a plain bar without a visible stem.
 if(wide*3<=tall)return true;
 // The stem runs thin down the middle, with at most a short stroke across it: bent arrows, crosses and hourglasses do not.
 foreach(int y in new[]{top+tall/4,top+tall/2,bottom-tall/4})if(to[y]<0||Math.Abs(from[y]+to[y]-l-r)>Math.Max(2,wide*.25)||to[y]-from[y]+1>wide*(y==top+tall/2?.8:.65))return false;
 return ends>=wide*.7;}
 void Tick(object sender,EventArgs e){
 t=watch.Elapsed.TotalSeconds;double dt=Math.Min(.08,t-last);last=t;
 Point p=Cursor.Position;
 if(!Visibility(p))return;
 int k=(GetAsyncKeyState(1)<0?1:0)|(GetAsyncKeyState(2)<0?2:0)|(GetAsyncKeyState(4)<0?4:0);
 if(keyActivity||parked)Parking(p,k,Screen.FromHandle(cached==zero?GetForegroundWindow():cached).WorkingArea);
 CI ci=new CI{size=Marshal.SizeOf(typeof(CI))};
 bool seen=GetCursorInfo(ref ci)&&ci.flags==1,loading=!parked&&seen&&(ci.cursor==wait||ci.cursor==working);overText=seen&&TextBar(ci.cursor);
 Listen();
 Step(p,k,dt,loading);
 timer.Interval=!Speaking&&doze>.998f&&rest>5.5?40:15;
 bool ok=Load(Compose());
 Point pos=new Point((int)Math.Round(screenX)-Mid,(int)Math.Round(screenY)-Mid),o=Point.Empty;
 Size size=new Size(N,N);int blend=0x1ff0000;
 if(!ok||!UpdateLayeredWindow(Handle,zero,ref pos,ref size,dc,ref o,0,ref blend,2))Close();
 }
 protected override void OnShown(EventArgs e){
 base.OnShown(e);prev=Cursor.Position;oldX=x=prev.X-48;oldY=y=prev.Y;
 motor=Purr();
 raw=RegisterRawInputDevices(new Device[]{new Device{page=1,usage=2,flags=256,target=Handle},new Device{page=1,usage=6,flags=256,target=Handle}},2,(uint)Marshal.SizeOf(typeof(Device)));
 menu=new ContextMenuStrip();Configure();AddStartOption();SkinMenu();CharacterMenu();
 SoundMenu();

 var dot=Say(menu.Items.Add(""),"Puntatore laser") as ToolStripMenuItem;
 if(!noLaser)laser=Laser();dot.Checked=wantLaser=laser;
 dot.Click+=delegate{wantLaser=!wantLaser;if(laser){Restore();laser=false;}else if(!hidden&&wantLaser)laser=Laser();dot.Checked=wantLaser;noLaser=!wantLaser;SaveChoices();};
 SizeMenu();LanguageMenu();
 Say(menu.Items.Add("",null,delegate{Close();}),"Esci");
 tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray.Text="PokeCursor";tray.ContextMenuStrip=menu;tray.Visible=true;
 timer.Tick+=Tick;timer.Start();
 }

 [STAThread] static void Main(string[] args){
 SetProcessDPIAware();
 if(args.Length>0 && args[0]=="guard"){
 try{Process.GetProcessById(int.Parse(args[1])).WaitForExit();}catch(ArgumentException){}
 Restore();return;}
 bool first;
 using(var mutex=new Mutex(true,"PokeCursorSingle",out first)){
 if(!first)return;
 Application.EnableVisualStyles();
 var m=new PokeCursor{FormBorderStyle=FormBorderStyle.None,ShowInTaskbar=false,TopMost=true,Size=new Size(N,N),StartPosition=FormStartPosition.Manual,Location=new Point(-10000,-10000)};
 Process.Start(Application.ExecutablePath,"guard "+Process.GetCurrentProcess().Id);
 if(args.Length>0 && args[0]=="test"){m.timer.Tick+=delegate{if(m.t>1){System.IO.File.WriteAllText("test.txt","Raw="+m.raw+" Laser="+m.laser+" X="+m.x+" Y="+m.y);m.Close();}};}try{Application.Run(m);}finally{m.timer.Stop();if(m.motor!=null){m.motor.Stop();m.motor.Dispose();}m.tray.Dispose();if(m.laser)Restore();DeleteDC(m.dc);m.frame.Dispose();m.stage.Dispose();}
 }}
}


