#!/usr/bin/env python3
"""Ponte fra PokeCursor (C#) e Plasma: icona nel vassoio, menu, avvisi, volume e script KWin.

Lo avvia PokeCursor. Riceve comandi su stdin e manda eventi su stdout, una riga ciascuno:
testo in campi separati da tabulazioni. Quando stdin si chiude, esce e toglie lo script KWin.
"""
import os
import re
import signal
import sys

from PyQt6.QtCore import (QObject, QProcess, QProcessEnvironment, QSocketNotifier, QTimer, pyqtClassInfo,
                          pyqtSlot)
from PyQt6.QtDBus import QDBusConnection, QDBusInterface, QDBusServiceWatcher
from PyQt6.QtGui import QAction, QColor, QIcon
from PyQt6.QtWidgets import QApplication, QColorDialog, QMenu, QMessageBox, QSystemTrayIcon

QUI = os.path.dirname(os.path.abspath(__file__))
SCRIPT = "pokecursor-ponte"


def manda(riga):
    try:
        os.write(1, (riga.replace("\n", " ") + "\n").encode())
    except OSError:
        QApplication.quit()


@pyqtClassInfo("D-Bus Interface", "org.pokecursor.Ponte")
class Ponte(QObject):
    @pyqtSlot(str)
    def Riga(self, riga):
        manda(riga)


def scripting(metodo, *argomenti):
    return QDBusInterface("org.kde.KWin", "/Scripting", "org.kde.kwin.Scripting").call(metodo, *argomenti)


def carica_script():
    scripting("unloadScript", SCRIPT)
    scripting("loadScript", os.path.join(QUI, "ponte.js"), SCRIPT)
    scripting("start")


class Volume:
    """Volume generale, solo letto: pactl avvisa quando qualcosa cambia e allora lo si rilegge."""

    def __init__(self):
        self.uscita = None
        self.ambiente = QProcessEnvironment.systemEnvironment()
        self.ambiente.insert("LC_ALL", "C")
        self.attesa = QTimer(singleShot=True, interval=30)
        self.attesa.timeout.connect(self.chiedi)
        self.ascolto = self.processo(["subscribe"])
        self.ascolto.readyReadStandardOutput.connect(self.novita)
        self.domanda = None
        self.chiedi()

    def processo(self, argomenti):
        p = QProcess()
        p.setProcessEnvironment(self.ambiente)
        p.start("pactl", argomenti)
        return p

    def novita(self):
        righe = bytes(self.ascolto.readAllStandardOutput())
        if b"on sink #" in righe or b"on server" in righe:
            self.attesa.start()

    def chiedi(self):
        if self.domanda is not None:
            self.attesa.start()
            return
        self.domanda = QProcess()
        self.domanda.setProcessEnvironment(self.ambiente)
        self.domanda.finished.connect(self.risposta)
        self.domanda.errorOccurred.connect(lambda _: setattr(self, "domanda", None))
        self.domanda.start("sh", ["-c", "pactl get-default-sink; pactl get-sink-mute @DEFAULT_SINK@; pactl get-sink-volume @DEFAULT_SINK@"])

    def risposta(self):
        testo = bytes(self.domanda.readAllStandardOutput()).decode(errors="replace")
        self.domanda = None
        valori = [int(v) for v in re.findall(r"(\d+)%", testo)]
        if not valori:
            manda("v -100 0")
            return
        uscita = testo.split("\n", 1)[0]
        if uscita != self.uscita:  # altre casse o cuffie: si riparte da qui, nessuno ha cambiato il volume
            self.uscita = uscita
            manda("v -100 0")
            QTimer.singleShot(100, self.attesa.start)
            return
        manda("v %d %d" % (min(100, max(valori)), "Mute: yes" in testo))

    def ferma(self):
        self.ascolto.kill()
        self.ascolto.waitForFinished(500)


class Vassoio:
    def __init__(self):
        self.icona = QSystemTrayIcon(QIcon(os.path.join(QUI, "icona.png")))
        self.menu = QMenu()
        self.icona.setContextMenu(self.menu)
        self.menu.aboutToShow.connect(lambda: manda("a "))
        self.resto = b""

    def leggi(self):
        dati = os.read(0, 65536)
        if not dati:
            QApplication.quit()
            return
        *righe, self.resto = (self.resto + dati).split(b"\n")
        for riga in righe:
            comando, *campi = riga.decode().split("\t")
            getattr(self, "fai_" + comando)(*campi)

    def fai_menu(self, *voci):
        """Voci: profondita', id, stato (s=separatore, d=disabilitata, k=spuntabile, c=spuntata), testo."""
        self.menu.clear()
        pila = [self.menu]
        for i in range(0, len(voci), 4):
            livello, numero, stato, testo = int(voci[i]), voci[i + 1], voci[i + 2], voci[i + 3]
            del pila[livello + 1:]
            if "s" in stato:
                pila[-1].addSeparator()
                continue
            if i + 4 < len(voci) and int(voci[i + 4]) > livello:
                sotto = QMenu(testo, pila[-1])
                pila[-1].addMenu(sotto)
                sotto.setEnabled("d" not in stato)
                pila.append(sotto)
                continue
            azione = QAction(testo, pila[-1])
            azione.setEnabled("d" not in stato)
            if "k" in stato:
                azione.setCheckable(True)
                azione.setChecked("c" in stato)
            azione.triggered.connect(lambda _=False, n=numero: manda("m " + n))
            pila[-1].addAction(azione)

    def fai_vassoio(self, testo):
        self.icona.setToolTip(testo)
        self.icona.show()

    def fai_avviso(self, titolo, testo):
        self.icona.showMessage(titolo, testo, QSystemTrayIcon.MessageIcon.Warning)

    def fai_messaggio(self, titolo, testo):
        QMessageBox.warning(None, titolo, testo)
        manda("r ok")

    def fai_colore(self, esadecimale):
        """Risponde con il colore scelto, o niente se si annulla."""
        colore = QColorDialog.getColor(QColor("#" + esadecimale), None, "PokeCursor")
        manda("r " + (colore.name()[1:] if colore.isValid() else ""))


def main():
    # Si esce solo quando PokeCursor chiude stdin, cosi' lo script KWin viene sempre tolto.
    for segnale in (signal.SIGINT, signal.SIGTERM, signal.SIGHUP):
        signal.signal(segnale, signal.SIG_IGN)
    app = QApplication(sys.argv)
    app.setApplicationName("PokeCursor")
    app.setQuitOnLastWindowClosed(False)
    bus = QDBusConnection.sessionBus()
    ponte = Ponte()
    if not (bus.registerService("org.pokecursor.Ponte")
            and bus.registerObject("/Ponte", ponte, QDBusConnection.RegisterOption.ExportAllSlots)):
        manda("x ")  # un altro PokeCursor e' gia' aperto
        return
    vassoio = Vassoio()
    ingresso = QSocketNotifier(0, QSocketNotifier.Type.Read)
    ingresso.activated.connect(vassoio.leggi)
    # Se KWin riparte, lo script va ricaricato.
    guardia = QDBusServiceWatcher("org.kde.KWin", bus, QDBusServiceWatcher.WatchModeFlag.WatchForRegistration)
    guardia.serviceRegistered.connect(carica_script)
    carica_script()
    volume = Volume()
    app.exec()
    volume.ferma()
    scripting("unloadScript", SCRIPT)


main()
