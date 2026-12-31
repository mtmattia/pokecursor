// Script KWin: comunica a PokeCursor puntatore, schermi, app attiva e app aperte. Caricato e tolto da ponte.py.
var mandato = "", elenco = null, moto = false;
function invia(riga) { callDBus("org.pokecursor.Ponte", "/Ponte", "org.pokecursor.Ponte", "Riga", riga); }
function num() { return Array.prototype.map.call(arguments, function (v) { return Math.round(v); }).join(" "); }

var timer = new QTimer();
timer.singleShot = true;
timer.interval = 8;
function posizione() { moto = false; invia("c " + num(workspace.cursorPos.x, workspace.cursorPos.y)); }
timer.timeout.connect(posizione);
workspace.cursorPosChanged.connect(function () { if (!moto) { moto = true; timer.start(); } });

function schermi() {
    var v = workspace.virtualScreenSize, r = "s " + num(v.width, v.height), attivo = workspace.activeWindow ? workspace.activeWindow.output : null;
    workspace.screens.forEach(function (s) {
        var g = s.geometry, a = workspace.clientArea(KWin.MaximizeArea, s, workspace.currentDesktop);
        r += "|" + num(g.x, g.y, g.width, g.height, a.x, a.y, a.width, a.height) + (s === attivo ? " 1" : " 0");
    });
    if (r !== mandato) { mandato = r; invia(r); }
}
function attiva() {
    var w = workspace.activeWindow;
    schermi();
    if (!w || w.desktopWindow) invia("w 0 ");
    else if (w.normalWindow || w.dialog || w.fullScreen) invia("w " + w.pid + " " + w.resourceClass);
}
function aperte() {
    var nomi = {};
    workspace.windowList().forEach(function (w) { if (w.normalWindow && w.resourceClass) nomi[w.pid + " " + w.resourceClass] = 1; });
    // Anche il menu dell'icona e' una finestra: si avvisa solo se le app sono davvero cambiate.
    var r = "o " + Object.keys(nomi).join("|");
    if (r !== elenco) { elenco = r; invia(r); }
}
// Finestra spostata o ridimensionata col mouse.
var trascinata = null;
function segui(w) {
    w.interactiveMoveResizeStarted.connect(function () { trascinata = w; invia("t 1"); });
    w.interactiveMoveResizeFinished.connect(function () { trascinata = null; invia("t 0"); });
}
workspace.windowActivated.connect(attiva);
workspace.windowAdded.connect(function (w) { segui(w); aperte(); });
workspace.windowRemoved.connect(function (w) { if (w === trascinata) { trascinata = null; invia("t 0"); } aperte(); });
workspace.screensChanged.connect(schermi);
workspace.virtualScreenGeometryChanged.connect(schermi);
workspace.windowList().forEach(segui);
invia("t 0"); schermi(); attiva(); aperte(); posizione();
