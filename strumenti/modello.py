#!/usr/bin/env python3
"""Crea, converte e controlla i modelli di PokeCursor. La guida completa e' in GUIDA-MODELLI.md.

  python modello.py esempio CARTELLA                     un animale di esempio da modificare in Blender
  python modello.py converti mio.glb modelli/mio.bin     da Blender (glTF binario) al programma
  python modello.py controlla modelli/mio.bin            dice se un .bin e' valido

Serve Pillow (python -m pip install pillow).
"""
import argparse
import io
import json
import math
import os
import struct
import sys

# Lo scheletro: nome, genitore, perno (x verso la sinistra dell'animale, y in avanti, z in alto).
# L'ordine conta: il programma muove le ossa per numero. I perni sono quelli dell'esempio e si possono spostare.
OSSA = [
    ("origine", None, (0, 0, 0)), ("radice", "origine", (0, 0, 0)),
    ("bacino", "radice", (0, 0, 8.5)), ("schiena", "bacino", (0, 3, 10.5)), ("petto", "schiena", (0, 6, 12.5)),
    ("testa", "petto", (0, 10, 15.5)),
    ("orecchio_1.L", "testa", (4.6, 9.5, 27.5)), ("orecchio_2.L", "orecchio_1.L", (6, 9.2, 30.5)),
    ("orecchio_3.L", "orecchio_2.L", (7, 9, 33)),
    ("orecchio_1.R", "testa", (-4.6, 9.5, 27.5)), ("orecchio_2.R", "orecchio_1.R", (-6, 9.2, 30.5)),
    ("orecchio_3.R", "orecchio_2.R", (-7, 9, 33)),
    ("spalla.L", "petto", (2, 8, 10.8)), ("braccio.L", "spalla.L", (4.2, 8, 9.2)),
    ("avambraccio.L", "braccio.L", (4.4, 7.6, 5.4)), ("mano.L", "avambraccio.L", (4.4, 8, 2)),
    ("spalla.R", "petto", (-2, 8, 10.8)), ("braccio.R", "spalla.R", (-4.2, 8, 9.2)),
    ("avambraccio.R", "braccio.R", (-4.4, 7.6, 5.4)), ("mano.R", "avambraccio.R", (-4.4, 8, 2)),
    ("fianchi", "bacino", (0, 0, 8.5)),
    ("coscia.L", "fianchi", (4.4, -2.5, 8.2)), ("gamba.L", "coscia.L", (4.6, -2, 5)),
    ("piede.L", "gamba.L", (4.6, -2.5, 1.6)), ("dita.L", "piede.L", (4.6, -.5, .8)),
    ("coscia.R", "fianchi", (-4.4, -2.5, 8.2)), ("gamba.R", "coscia.R", (-4.6, -2, 5)),
    ("piede.R", "gamba.R", (-4.6, -2.5, 1.6)), ("dita.R", "piede.R", (-4.6, -.5, .8)),
    ("coda_1", "fianchi", (0, -7, 10)), ("coda_2", "coda_1", (0, -10, 12)), ("coda_3", "coda_2", (0, -12.5, 16)),
]
NOMI = [o[0] for o in OSSA]
MATERIALI = ["corpo", "occhi", "bocca", "guance"]
FAMIGLIE = [("quattro zampe 35", 35, 4), ("quattro zampe 52", 52, 8), ("quattro zampe 66", 66, 12), ("guida", 32, 8)]
PAGINA = 256 * 256 * 4
OMBRA = (204, 20)  # il punto di corpo.png con il colore delle zampe piu' lontane


class Errore(Exception):
    pass


# ---------------------------------------------------------------- glTF

def leggi_glb(percorso):
    with open(percorso, "rb") as f:
        dati = f.read()
    if dati[:4] != b"glTF" or len(dati) < 20:
        raise Errore("%s non e' un file .glb: in Blender scegli il formato glTF binario" % percorso)
    documento, binario, i = None, b"", 12
    while i + 8 <= len(dati):
        lungo, tipo = struct.unpack_from("<I4s", dati, i)
        pezzo = dati[i + 8:i + 8 + lungo]
        if tipo == b"JSON":
            documento = json.loads(pezzo.decode("utf-8"))
        elif tipo == b"BIN\0":
            binario = pezzo
        i += 8 + lungo
    if documento is None:
        raise Errore("%s e' rovinato" % percorso)
    if any("draco" in e.lower() or "meshopt" in e.lower() for e in documento.get("extensionsRequired", [])):
        raise Errore("il .glb e' compresso: in Blender spegni Compression quando esporti")
    return documento, binario


TIPI = {5120: ("b", 127), 5121: ("B", 255), 5122: ("h", 32767), 5123: ("H", 65535), 5125: ("I", 1), 5126: ("f", 1)}
NUMERI = {"SCALAR": 1, "VEC2": 2, "VEC3": 3, "VEC4": 4, "MAT4": 16}


def valori(doc, binario, quale):
    a = doc["accessors"][quale]
    if "sparse" in a or "bufferView" not in a:
        raise Errore("il .glb usa dati che questo strumento non legge")
    vista, (lettera, massimo), n = doc["bufferViews"][a["bufferView"]], TIPI[a["componentType"]], NUMERI[a["type"]]
    passo = vista.get("byteStride") or struct.calcsize("<%d%s" % (n, lettera))
    inizio = vista.get("byteOffset", 0) + a.get("byteOffset", 0)
    riga = struct.Struct("<%d%s" % (n, lettera))
    uscita = [riga.unpack_from(binario, inizio + i * passo) for i in range(a["count"])]
    return [tuple(v / massimo for v in r) for r in uscita] if a.get("normalized") else uscita


def perno(m):
    """Dove sta l'osso: la matrice (per colonne) porta dal modello all'osso, qui serve il contrario."""
    r = [[m[c * 4 + k] for c in range(3)] for k in range(3)]
    t = [-m[12], -m[13], -m[14]]
    det = (r[0][0] * (r[1][1] * r[2][2] - r[1][2] * r[2][1]) - r[0][1] * (r[1][0] * r[2][2] - r[1][2] * r[2][0])
           + r[0][2] * (r[1][0] * r[2][1] - r[1][1] * r[2][0]))
    if abs(det) < 1e-12:
        raise Errore("un osso ha dimensione zero")
    uscita = []
    for c in range(3):
        q = [riga[:] for riga in r]
        for k in range(3):
            q[k][c] = t[k]
        uscita.append((q[0][0] * (q[1][1] * q[2][2] - q[1][2] * q[2][1])
                       - q[0][1] * (q[1][0] * q[2][2] - q[1][2] * q[2][0])
                       + q[0][2] * (q[1][0] * q[2][1] - q[1][1] * q[2][0])) / det)
    return uscita


def assi(p):
    """Dal glTF (y in alto, z in avanti) al programma (y in avanti, z in alto)."""
    return p[0], p[2], p[1]


def nome_materiale(testo):
    """'Occhi.001' vale come 'occhi': Blender aggiunge un numero alle copie. Gli altri nomi restano come sono."""
    base = testo.lower().split(".")[0].strip()
    return base if base in MATERIALI else testo


def quadro(immagine, nome, lato=256):
    from PIL import Image
    im = immagine.convert("RGBA")
    if im.size != (lato, lato):
        if lato == 256:
            print("Avviso: %s e' %dx%d, la porto a 256x256" % (nome, *im.size))
        im = im.resize((lato, lato), Image.LANCZOS)
    fondo = Image.new("RGBA", im.size, (255, 255, 255, 255))
    fondo.alpha_composite(im)
    return fondo


def figura(doc, binario, materiale):
    """L'immagine del colore di base, oppure la tinta unita se l'immagine non c'e'."""
    from PIL import Image
    pbr = materiale.get("pbrMetallicRoughness", {})
    if "baseColorTexture" not in pbr:
        c = pbr.get("baseColorFactor", [1, 1, 1, 1])[:3]  # e' lineare: qui serve sRGB
        c = [12.92 * v if v <= .0031308 else 1.055 * v ** (1 / 2.4) - .055 for v in c]
        return Image.new("RGBA", (256, 256), tuple(round(255 * min(1, max(0, v))) for v in c) + (255,))
    trama = doc["textures"][pbr["baseColorTexture"]["index"]]
    if "source" not in trama or "bufferView" not in doc["images"][trama["source"]]:
        raise Errore("le immagini devono stare dentro il .glb, in PNG o JPEG")
    if pbr["baseColorTexture"].get("texCoord", 0) or pbr["baseColorTexture"].get("extensions"):
        raise Errore("il materiale '%s' sposta la texture o usa una seconda mappa UV" % materiale.get("name", "?"))
    vista = doc["bufferViews"][doc["images"][trama["source"]]["bufferView"]]
    inizio = vista.get("byteOffset", 0)
    return Image.open(io.BytesIO(binario[inizio:inizio + vista["byteLength"]])).convert("RGBA")


def componi(corpi, punti, shiny):
    """Mette i materiali del corpo in una pagina sola, a caselle, e riserva quella del colore d'ombra."""
    from PIL import Image
    nomi = list(corpi)
    k = 2
    while k * k - 1 < len(nomi):
        k += 1
    if k > 8:
        raise Errore("%d materiali: al massimo 63" % len(nomi))
    lato = 256 // k
    ombra = (min(k - 1, OMBRA[0] // lato), OMBRA[1] // lato)
    caselle = [(x, y) for y in range(k) for x in range(k) if (x, y) != ombra]
    zone = {}
    for nome, casella in zip(nomi, caselle):
        uv = [c for n, c, _ in punti if n == nome]
        base = [math.floor(min(c[i] for c in uv) + .002) for i in (0, 1)]
        if any(max(c[i] for c in uv) - base[i] > 1.002 for i in (0, 1)):
            raise Errore("materiale '%s': la texture si ripete, la mappa UV deve stare dentro l'immagine" % nome)
        zone[nome] = (casella, base)

    def pagina(figure):
        foglio, somma, quanti = Image.new("RGBA", (256, 256), (255, 255, 255, 255)), [0, 0, 0], 0
        for nome in nomi:
            foglio.paste(quadro(figure[nome], nome, lato), [lato * c for c in zone[nome][0]])
        zampe = [q for q in punti if q[2]] or punti
        for nome, c, _ in zampe:
            colore = foglio.getpixel(tuple(int(256 * v) for v in dove(nome, c)))
            somma, quanti = [a + b for a, b in zip(somma, colore)], quanti + 1
        foglio.paste(tuple(int(v / quanti * .74) for v in somma) + (255,),
                     (ombra[0] * lato, ombra[1] * lato, (ombra[0] + 1) * lato, (ombra[1] + 1) * lato))
        return foglio

    def dove(nome, c):
        casella, base = zone[nome]
        return [(lato * casella[i] + .5 + min(1, max(0, c[i] - base[i])) * (lato - 1)) / 256 for i in (0, 1)]

    altre = dict(corpi)
    for nome in nomi:
        file = os.path.join(shiny or "", nome + ".png")
        if shiny and os.path.exists(file):
            with Image.open(file) as im:
                altre[nome] = im.convert("RGBA")
    return pagina(corpi), pagina(altre), dove


def converti(percorso, shiny=None):
    from PIL import Image
    doc, binario = leggi_glb(percorso)
    vertici, triangoli, perni, immagini, parti = {}, [], {}, {}, []
    sopra = {f: i for i, n in enumerate(doc.get("nodes", [])) for f in n.get("children", [])}

    def osso(j):
        """Un osso in piu' (dita, ciuffi) si muove con il primo dello scheletro che ha sopra."""
        while j is not None and doc["nodes"][j].get("name") not in NOMI:
            j = sopra.get(j)
        return None if j is None else doc["nodes"][j]["name"]

    pezzi = [n for n in doc.get("nodes", []) if "mesh" in n and "skin" in n]
    if not pezzi:
        raise Errore("nel .glb non c'e' una mesh collegata allo scheletro (modificatore Armature)")
    for nodo in doc.get("nodes", []):
        if "mesh" in nodo and "skin" not in nodo:
            raise Errore("l'oggetto '%s' non e' collegato allo scheletro" % nodo.get("name", "?"))
    for nodo in pezzi:
        pelle = doc["skins"][nodo["skin"]]
        nomi = [doc["nodes"][j].get("name", "") for j in pelle["joints"]]
        guide = [osso(j) for j in pelle["joints"]]
        mancano = [n for n in NOMI if n not in nomi]
        if mancano:
            raise Errore("mancano queste ossa: %s" % ", ".join(mancano))
        for nome, m in zip(nomi, valori(doc, binario, pelle["inverseBindMatrices"])):
            if nome in NOMI:
                p = assi(perno(m))
                if nome in perni and max(abs(a - b) for a, b in zip(perni[nome], p)) > .05:
                    raise Errore("gli oggetti hanno posizioni diverse: in Blender applica le trasformazioni (Ctrl+A) o uniscili")
                perni.setdefault(nome, p)
        for parte in doc["meshes"][nodo["mesh"]]["primitives"]:
            if parte.get("mode", 4) != 4:
                raise Errore("la mesh deve essere fatta di facce")
            if "material" not in parte:
                raise Errore("ci sono facce senza materiale")
            materiale = doc["materials"][parte["material"]]
            nome = nome_materiale(materiale.get("name", ""))
            dati = parte["attributes"]
            if "JOINTS_0" not in dati or "WEIGHTS_0" not in dati:
                raise Errore("le facce del materiale '%s' non hanno i pesi delle ossa" % nome)
            if nome not in immagini:
                immagini[nome] = figura(doc, binario, materiale)
            punti = valori(doc, binario, dati["POSITION"])
            if "TEXCOORD_0" in dati:
                uv = valori(doc, binario, dati["TEXCOORD_0"])
            elif "baseColorTexture" in materiale.get("pbrMetallicRoughness", {}):
                raise Errore("le facce del materiale '%s' non hanno la mappa UV" % nome)
            else:
                uv = [(.5, .125)] * len(punti)
            pesi = []
            for o, w in zip(valori(doc, binario, dati["JOINTS_0"]), valori(doc, binario, dati["WEIGHTS_0"])):
                somma = {}
                for j, q in zip(o, w):
                    if q > 0:
                        somma[guide[j]] = somma.get(guide[j], 0) + q
                if not somma or None in somma:
                    raise Errore("materiale '%s': ci sono vertici che non seguono nessun osso dello scheletro" % nome)
                tutto = sum(somma.values())
                pesi.append(sorted(((q / tutto, NOMI.index(n)) for n, q in somma.items()), reverse=True))
            ordine = [i[0] for i in valori(doc, binario, parte["indices"])] if "indices" in parte else range(len(punti))
            parti.append((nome, punti, uv, pesi, ordine))
    corpi = {n: im for n, im in immagini.items() if n not in MATERIALI[1:]}
    if not corpi:
        raise Errore("manca il corpo: ci sono solo i materiali del viso")
    dove = None
    if list(corpi) != ["corpo"]:
        zampe = set(range(12, 20)) | set(range(21, 29))
        colori = [(n, c, w[0][1] in zampe) for n, _, uv, pesi, _ in parti if n in corpi for c, w in zip(uv, pesi)]
        corpo, corpo_shiny, dove = componi(corpi, colori, shiny)
        print("Materiali del corpo riuniti in una pagina: " + ", ".join(corpi))
    for nome, punti, uv, pesi, ordine in parti:
        altezza = 1 if nome in corpi else .25
        numeri = []
        for p, c, w in zip(punti, uv, pesi):
            if dove and nome in corpi:
                c = dove(nome, c)
            elif not (-.002 <= c[0] <= 1.002 and -.002 <= c[1] <= altezza + .002):
                raise Errore("materiale '%s': la mappa UV esce %s" % (
                    nome, "dall'immagine" if altezza == 1 else "dalla prima riga (il quarto in alto dell'immagine)"))
            w = w + [(0.0, 0)] * 4
            riga = struct.pack("<5f4B4fB", *assi(p), min(.9999, max(0, c[0])), min(altezza - .001, max(0, c[1])),
                               *(j for _, j in w[:4]), *(q for q, _ in w[:4]), 0 if nome in corpi else MATERIALI.index(nome))
            numeri.append(vertici.setdefault(riga, len(vertici)))
        triangoli += [numeri[i] for i in ordine]
    if len(vertici) > 65535:
        raise Errore("%d vertici: al massimo 65535" % len(vertici))
    normali = [corpo if dove else quadro(corpi["corpo"], "corpo")]
    normali += [quadro(immagini[m], m) if m in immagini else Image.new("RGBA", (256, 256)) for m in MATERIALI[1:]]
    altri = [corpo_shiny if dove else normali[0]] + normali[1:]
    if shiny:
        for i, m in enumerate(MATERIALI):
            file = os.path.join(shiny, m + ".png")
            if os.path.exists(file) and not (dove and i == 0):
                with Image.open(file) as im:
                    altri[i] = quadro(im, file)
    normali, altri = ([im.tobytes("raw", "BGRA") for im in gruppo] for gruppo in (normali, altri))
    if shiny and altri == normali:
        raise Errore("in %s non ci sono immagini diverse, con il nome dei materiali (per esempio corpo.png)" % shiny)
    genitori = [NOMI.index(g) if g else -1 for _, g, _ in OSSA]
    return b"".join([*(struct.pack("<i3f", g, *perni[n]) for n, g in zip(NOMI, genitori)),
                     struct.pack("<2i", len(vertici), len(triangoli)), *vertici,
                     struct.pack("<%dH" % len(triangoli), *triangoli), *normali, *altri])


# ---------------------------------------------------------------- controllo

def controlla(dati):
    """Le stesse regole del programma, piu' qualche consiglio. Restituisce le righe da mostrare."""
    for nome, ossa, pagine in FAMIGLIE:
        if len(dati) < ossa * 16 + 8:
            continue
        n, m = struct.unpack_from("<2i", dati, ossa * 16)
        if 0 < n < 65536 and 0 < m < 3000000 and m % 3 == 0 and len(dati) == ossa * 16 + 8 + 41 * n + 2 * m + pagine * PAGINA:
            break
    else:
        raise Errore("la lunghezza del file non corrisponde a nessuno scheletro")
    perni = []
    for i in range(ossa):
        g, *p = struct.unpack_from("<i3f", dati, i * 16)
        if i and not 0 <= g < i or not all(abs(v) <= 500 for v in p):
            raise Errore("osso %d non valido" % i)
        perni.append(p)
    inizio, minimi, massimi = ossa * 16 + 8, [1e9] * 3, [-1e9] * 3
    for i in range(n):
        v = struct.unpack_from("<5f4B4fB", dati, inizio + 41 * i)
        if not all(abs(c) <= 500 for c in v[:3]) or not all(0 <= c <= 1 for c in v[3:5]) or max(v[5:9]) >= ossa \
                or not all(0 <= c <= 1.01 for c in v[9:13]):
            raise Errore("vertice %d non valido" % i)
        if v[13] > (1 if ossa == 35 else 3 if ossa == 32 else 2) or v[13] and ossa != 66 and v[4] * 256 > 66:
            raise Errore("vertice %d: materiale o texture non validi" % i)
        if abs(sum(v[9:13]) - 1) > .02:
            raise Errore("vertice %d: i pesi non fanno 1" % i)
        minimi, massimi = [min(a, b) for a, b in zip(minimi, v)], [max(a, b) for a, b in zip(massimi, v)]
    if max(struct.unpack_from("<%dH" % m, dati, inizio + 41 * n)) >= n:
        raise Errore("un triangolo usa un vertice che non c'e'")
    righe = ["Valido: %d ossa, %d vertici, %d triangoli" % (ossa, n, m // 3),
             "Misure: largo %.1f, lungo %.1f, alto %.1f" % tuple(b - a for a, b in zip(minimi, massimi))]
    if massimi[2] - minimi[2] > 45 or massimi[0] - minimi[0] > 40 or massimi[1] - minimi[1] > 55:
        righe.append("Avviso: e' piu' grande dell'esempio e potrebbe uscire dalla finestra")
    if massimi[2] - minimi[2] < 20:
        righe.append("Avviso: e' molto piccolo (l'esempio e' alto circa 36)")
    if abs(minimi[2]) > 1.5:
        righe.append("Avviso: le zampe dovrebbero toccare terra ad altezza 0, qui il punto piu' basso e' %.1f" % minimi[2])
    if m // 3 > 15000:
        righe.append("Avviso: molti triangoli, il programma usera' piu' processore (consigliati meno di 10000)")
    if ossa == 32:
        o = inizio + 41 * n + 2 * m
        righe.append("Colori shiny: " + ("si'" if dati[o:o + 4 * PAGINA] != dati[o + 4 * PAGINA:] else "no"))
    return righe


# ---------------------------------------------------------------- esempio

PELO, PANCIA, SCURO, ORECCHIO = (112, 190, 176), (236, 246, 226), (62, 128, 122), (244, 170, 160)


def immagini_esempio(pelo, pancia, scuro, orecchio, luce):
    """Le quattro texture: corpo a tinte unite, e un'espressione per riga (64 punti) nelle altre."""
    from PIL import Image, ImageDraw
    corpo = Image.new("RGB", (256, 256), pelo)
    d = ImageDraw.Draw(corpo)
    d.rectangle((0, 128, 127, 255), fill=pancia)
    d.rectangle((128, 128, 255, 255), fill=scuro)
    d.rectangle((0, 96, 63, 127), fill=orecchio)
    d.rectangle((OMBRA[0] - 12, OMBRA[1] - 12, OMBRA[0] + 12, OMBRA[1] + 12), fill=tuple(int(c * .74) for c in pelo))
    nero, quante = (32, 30, 40), 4  # si disegna piu' grande e poi si riduce

    def righe(fai):
        im = Image.new("RGB", (256 * quante, 256 * quante), pelo)
        g = ImageDraw.Draw(im)
        for riga in range(4):
            fai(lambda *p, riga=riga: [(x * quante, (y + 64 * riga) * quante) for x, y in p], g, riga)
        return im.resize((256, 256), Image.LANCZOS)

    def occhi(q, g, riga):
        for x in (64, 192):
            if riga == 0:
                g.ellipse(q((x - 36, 6), (x + 36, 58)), fill=nero)
                g.ellipse(q((x - 20, 11), (x + 4, 28)), fill=(255, 255, 255))
            elif riga == 1:
                g.chord(q((x - 36, 6), (x + 36, 58)), 0, 180, fill=nero)
            else:
                g.arc(q((x - 34, 16), (x + 34, 70)), 190, 350, fill=nero, width=7 * quante)

    def bocca(q, g, riga):
        if riga in (0, 3):
            for x in (108, 148):
                g.arc(q((x - 20, 6), (x + 20, 40)), 10, 170, fill=nero, width=5 * quante)
        else:
            alto = 34 if riga == 1 else 54
            g.ellipse(q((128 - 14 * riga - 10, 6), (128 + 14 * riga + 10, 6 + alto)), fill=(120, 40, 52))
            g.ellipse(q((128 - 8 * riga - 6, 6 + alto * .55), (128 + 8 * riga + 6, 4 + alto)), fill=(236, 120, 128))

    def guance(q, g, riga):
        for x in (64, 192):
            g.ellipse(q((x - 48, 6), (x + 48, 58)), fill=orecchio if riga in (0, 3) else luce)
            if riga == 2:
                g.ellipse(q((x - 26, 18), (x + 26, 46)), fill=(255, 255, 255))

    return {"corpo": corpo, "occhi": righe(occhi), "bocca": righe(bocca), "guance": righe(guance)}


def forma_esempio():
    """Un animaletto inventato, tutto di ellissoidi. Restituisce punti e facce per materiale."""
    parti = {m: ([], []) for m in MATERIALI}
    perni = {n: p for n, _, p in OSSA}
    colori = {"pelo": (.25, .2), "pancia": (.25, .75), "scuro": (.75, .75), "orecchio": (.12, .44)}

    def aggiungi(materiale, punti, facce, centro):
        lista, tutte = parti[materiale]
        base = len(lista)
        lista += punti
        for a, b, c in facce:  # le facce guardano in fuori
            p, q, r = (punti[i][0] for i in (a, b, c))
            u, v = [q[i] - p[i] for i in range(3)], [r[i] - p[i] for i in range(3)]
            n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
            verso = sum(n[i] * (p[i] + q[i] + r[i] - 3 * centro[i]) for i in range(3))
            if abs(verso) > 1e-9:
                tutte.append((base + a, base + b, base + c) if verso < 0 else (base + a, base + c, base + b))

    def palla(centro, raggi, pesi, colore, inclina=0, giri=16, fasce=10):
        """'inclina' gira la palla attorno all'asse x; 'pesi' e 'colore' possono dipendere dal punto."""
        punti, facce, ci, si = [], [], math.cos(inclina), math.sin(inclina)
        for j in range(fasce + 1):
            for i in range(giri):
                a, b = 2 * math.pi * i / giri, math.pi * j / fasce
                x, y, z = raggi[0] * math.sin(b) * math.cos(a), raggi[1] * math.sin(b) * math.sin(a), raggi[2] * math.cos(b)
                p = (centro[0] + x, centro[1] + y * ci - z * si, centro[2] + y * si + z * ci)
                c = colore(p) if callable(colore) else colore
                punti.append((p, colori[c], pesi(p) if callable(pesi) else {pesi: 1}))
        for j in range(fasce):
            for i in range(giri):
                a, b = j * giri + i, j * giri + (i + 1) % giri
                facce += [(a, b, a + giri), (b, b + giri, a + giri)]
        aggiungi("corpo", punti, facce, centro)

    def toppa(materiale, centro, raggi, dove, mezza, u0, u1, osso="testa", n=8):
        """Un pezzo di superficie della palla, visto di fronte, con la prima riga della sua texture."""
        punti, facce = [], []
        for j in range(n + 1):
            for i in range(n + 1):
                x, z = dove[0] + mezza[0] * (2 * i / n - 1), dove[1] + mezza[1] * (1 - 2 * j / n)
                f = 1 - ((x - centro[0]) / raggi[0]) ** 2 - ((z - centro[2]) / raggi[2]) ** 2
                y = centro[1] + raggi[1] * math.sqrt(max(.02, f)) + .12
                punti.append(((x, y, z), (u0 + (u1 - u0) * i / n, .25 * j / n), {osso: 1}))
        for j in range(n):
            for i in range(n):
                a = j * (n + 1) + i
                facce += [(a, a + 1, a + n + 1), (a + 1, a + n + 2, a + n + 1)]
        aggiungi(materiale, punti, facce, centro)

    def dorso(p):  # bacino, schiena e petto si dividono il corpo secondo la lunghezza
        s = min(1, max(0, (p[1] + 2) / 9)) * 2
        return {"bacino": 1 - s, "schiena": s} if s < 1 else {"schiena": 2 - s, "petto": s - 1}

    palla((0, 1.5, 10), (6.4, 9.2, 5.8), dorso, lambda p: "pancia" if p[2] < 7.4 else "pelo", .16, 20, 14)
    palla((0, 8.6, 14.6), (4.8, 4.2, 5), lambda p: {"petto": .6, "testa": .4}, "pelo", .3)
    testa, raggi = (0, 10.5, 22), (9.4, 5.6, 8.4)
    palla(testa, raggi, "testa", lambda p: "pancia" if p[2] < 17 and p[1] > 9 else "pelo", 0, 24, 16)
    for lato, x in ((".L", 1), (".R", -1)):
        toppa("occhi", testa, raggi, (3.7 * x, 23), (2.2, 2.7), 0 if x > 0 else .5, .5 if x > 0 else 1)
        toppa("guance", testa, raggi, (6.3 * x, 18.9), (1.5, 1.3), 0 if x > 0 else .5, .5 if x > 0 else 1)
        o1, o2, o3 = (perni["orecchio_%d%s" % (i, lato)] for i in (1, 2, 3))
        palla(o1, (2.9, 1.7, 3.4), "orecchio_1" + lato, "pelo")
        palla(o2, (2.4, 1.4, 3), "orecchio_2" + lato, "pelo")
        palla(o3, (1.6, 1.1, 2.6), "orecchio_3" + lato, "scuro")
        palla((o2[0] - .1 * x, o2[1] + .95, o2[2] - .4), (1.3, .7, 2.6), "orecchio_2" + lato, "orecchio", 0, 12, 8)
        b, a, m = (perni[n + lato] for n in ("braccio", "avambraccio", "mano"))
        palla((b[0], b[1], (b[2] + a[2]) / 2), (2.3, 2.5, 3.2), "braccio" + lato, "pelo")
        palla((a[0], a[1] + .2, (a[2] + m[2]) / 2), (1.9, 2, 2.7), "avambraccio" + lato, "pelo")
        palla((m[0], m[1] + .6, 1.35), (2.1, 2.7, 1.35), "mano" + lato, "scuro")
        c, g, p = (perni[n + lato] for n in ("coscia", "gamba", "piede"))
        palla((c[0], c[1] + .3, (c[2] + g[2]) / 2 + .3), (2.7, 3.7, 3.5), "coscia" + lato, "pelo")
        palla((g[0], g[1], (g[2] + p[2]) / 2), (1.9, 2.1, 2.6), "gamba" + lato, "pelo")
        palla((p[0], p[1] + .9, 1.3), (2.1, 3, 1.3), lambda q, l=lato: {"piede" + l: 1} if q[1] < -.6 else {"dita" + l: 1}, "scuro")
    muso, mr = (0, 15.4, 18.6), (3.1, 2.9, 2.3)
    palla(muso, mr, "testa", "pancia")
    palla((0, 18, 20), (1, .7, .7), "testa", "scuro", 0, 12, 8)
    toppa("bocca", muso, mr, (0, 17.7), (1.9, 1), 0, 1)
    c1, c2, c3 = (perni["coda_%d" % i] for i in (1, 2, 3))
    palla(c1, (1.9, 3, 1.9), "coda_1", "pelo", -.5)
    palla(c2, (2.2, 2.4, 3), "coda_2", "pelo", .5)
    palla((c3[0], c3[1], c3[2] + 1), (3, 2.8, 4), "coda_3", lambda p: "scuro" if p[2] > c3[2] + 1.5 else "pelo", .25)
    return parti


def scrivi_glb(percorso, parti, immagini):
    binario, viste, accessi = bytearray(), [], []

    def vista(dati, bersaglio=None):
        while len(binario) % 4:
            binario.append(0)
        viste.append(dict({"buffer": 0, "byteOffset": len(binario), "byteLength": len(dati)},
                          **({"target": bersaglio} if bersaglio else {})))
        binario.extend(dati)
        return len(viste) - 1

    def accesso(righe, tipo, lettera, componente, bersaglio=None, estremi=False):
        formato = struct.Struct("<%d%s" % (NUMERI[tipo], lettera))
        a = {"bufferView": vista(b"".join(formato.pack(*r) for r in righe), bersaglio), "componentType": componente,
             "count": len(righe), "type": tipo}
        if estremi:
            a["min"], a["max"] = [min(c) for c in zip(*righe)], [max(c) for c in zip(*righe)]
        accessi.append(a)
        return len(accessi) - 1

    pezzi = []
    for i, m in enumerate(MATERIALI):
        punti, facce = parti[m]
        pesi = []
        for _, _, w in punti:
            coppie = [(NOMI.index(n), q) for n, q in w.items() if q > 0]
            pesi.append((coppie + [(0, 0)] * 4)[:4])
        pezzi.append({"material": i, "attributes": {
            "POSITION": accesso([(float(p[0]), float(p[2]), float(p[1])) for p, _, _ in punti], "VEC3", "f", 5126, 34962, True),
            "TEXCOORD_0": accesso([uv for _, uv, _ in punti], "VEC2", "f", 5126, 34962),
            "JOINTS_0": accesso([tuple(j for j, _ in c) for c in pesi], "VEC4", "B", 5121, 34962),
            "WEIGHTS_0": accesso([tuple(float(q) for _, q in c) for c in pesi], "VEC4", "f", 5126, 34962)},
            "indices": accesso([(i,) for f in facce for i in f], "SCALAR", "H", 5123, 34963)})
    perni = {n: p for n, _, p in OSSA}
    nodi = []
    for n, g, p in OSSA:
        q = perni[g] if g else (0, 0, 0)
        nodo = {"name": n, "translation": [p[0] - q[0], p[2] - q[2], p[1] - q[1]]}
        figli = [NOMI.index(f) for f, genitore, _ in OSSA if genitore == n]
        if figli:
            nodo["children"] = figli
        nodi.append(nodo)
    matrici = accesso([(1., 0., 0., 0., 0., 1., 0., 0., 0., 0., 1., 0., -float(p[0]), -float(p[2]), -float(p[1]), 1.)
                       for _, _, p in OSSA], "MAT4", "f", 5126)
    nodi += [{"name": "animale", "mesh": 0, "skin": 0}, {"name": "scheletro", "children": [0, len(OSSA)]}]
    figure = []
    for m in MATERIALI:
        b = io.BytesIO()
        immagini[m].save(b, "PNG")
        figure.append({"name": m, "mimeType": "image/png", "bufferView": vista(b.getvalue())})
    while len(binario) % 4:
        binario.append(0)
    doc = {"asset": {"version": "2.0", "generator": "PokeCursor modello.py"}, "scene": 0,
           "scenes": [{"nodes": [len(nodi) - 1]}], "nodes": nodi, "meshes": [{"name": "animale", "primitives": pezzi}],
           "skins": [{"joints": list(range(len(OSSA))), "inverseBindMatrices": matrici, "skeleton": 0}],
           "materials": [{"name": m, "pbrMetallicRoughness": {"baseColorTexture": {"index": i}, "metallicFactor": 0,
                                                              "roughnessFactor": 1}} for i, m in enumerate(MATERIALI)],
           "textures": [{"source": i, "sampler": 0} for i in range(4)], "images": figure,
           "samplers": [{"magFilter": 9728, "minFilter": 9728}],
           "accessors": accessi, "bufferViews": viste, "buffers": [{"byteLength": len(binario)}]}
    testo = json.dumps(doc, separators=(",", ":")).encode("utf-8")
    testo += b" " * (-len(testo) % 4)
    with open(percorso, "wb") as f:
        f.write(struct.pack("<4s2I", b"glTF", 2, 28 + len(testo) + len(binario)))
        f.write(struct.pack("<I4s", len(testo), b"JSON") + testo + struct.pack("<I4s", len(binario), b"BIN\0") + binario)


# ---------------------------------------------------------------- comandi

def salva(percorso, dati, forza):
    if os.path.exists(percorso) and not forza:
        raise Errore("%s esiste gia': aggiungi --forza per sostituirlo" % percorso)
    os.makedirs(os.path.dirname(os.path.abspath(percorso)), exist_ok=True)
    with open(percorso, "wb") as f:
        f.write(dati)


def main():
    p = argparse.ArgumentParser(description="Crea, converte e controlla i modelli di PokeCursor.")
    s = p.add_subparsers(dest="comando", required=True)
    e = s.add_parser("esempio", help="crea un animale di esempio, con le texture")
    e.add_argument("cartella")
    c = s.add_parser("converti", help="da .glb a .bin")
    c.add_argument("glb")
    c.add_argument("bin")
    c.add_argument("--shiny", metavar="CARTELLA", help="cartella con le texture della seconda colorazione")
    c.add_argument("--forza", action="store_true", help="sostituisce il .bin se c'e' gia'")
    k = s.add_parser("controlla", help="controlla un .bin")
    k.add_argument("bin")
    a = p.parse_args()
    if a.comando == "controlla":
        with open(a.bin, "rb") as f:
            print("\n".join(controlla(f.read())))
    elif a.comando == "converti":
        dati = converti(a.glb, a.shiny)
        righe = controlla(dati)
        salva(a.bin, dati, a.forza)
        print("\n".join(righe + ["Fatto: " + a.bin]))
    else:
        if os.path.exists(a.cartella) and os.listdir(a.cartella):
            raise Errore("%s non e' vuota: scegli una cartella nuova" % a.cartella)
        os.makedirs(os.path.join(a.cartella, "shiny"), exist_ok=True)
        normali = immagini_esempio(PELO, PANCIA, SCURO, ORECCHIO, (255, 214, 92))
        altre = immagini_esempio((238, 176, 104), (255, 244, 222), (176, 96, 60), (232, 128, 132), (150, 226, 255))
        for m in MATERIALI:
            normali[m].save(os.path.join(a.cartella, m + ".png"))
            altre[m].save(os.path.join(a.cartella, "shiny", m + ".png"))
        scrivi_glb(os.path.join(a.cartella, "esempio.glb"), forma_esempio(), normali)
        print("Fatto: %s. Apri esempio.glb con Blender (File > Import > glTF 2.0)." % a.cartella)


if __name__ == "__main__":
    try:
        main()
    except ImportError:
        sys.exit("Errore: serve Pillow (python -m pip install pillow, oppure il pacchetto python-pillow)")
    except (Errore, OSError) as errore:
        sys.exit("Errore: %s" % errore)
    except (KeyError, IndexError, ValueError, struct.error) as errore:
        sys.exit("Errore: il file e' rovinato o usa qualcosa che questo strumento non legge (%s)" % errore)
