#!/usr/bin/env python3
"""Trasforma lo zip di un modello nel file .bin usato da PokeCursor (formato descritto in README.md).

Uso: python3 converti.py modello.zip litten modelli/litten.bin [--forza]
Lo zip viene letto in memoria, senza estrarre nulla. Serve Pillow.
"""
import argparse
import io
import math
import os
import struct
import sys
import zipfile

# Solo personaggi verificati. "pezzi": file SMD in ordine, con i materiali da saltare.
# "materiali": parte finale del nome della texture -> numero del materiale (0 corpo, 1 occhi, 2 bocca).
PERSONAGGI = {
    "litten": {
        "ossa": 52,
        "pezzi": [("Litten.SMD", ("Iris1.png",)), ("Litten_BackFur.SMD", ("Iris1.png",))],
        "materiali": {"Body1.png": 0, "Eye1.png": 1, "Mouth1.png": 2},
        "texture": [("Body1.png", 512), ("Eye1_Merged.png", 256), ("Mouth1.png", 256)],
        "cartelle": ["images", "images_shiny"],
    },
}
LIMITE = 32 * 1024 * 1024  # byte per file, dentro lo zip


class Errore(Exception):
    pass


def trova(archivio, fine):
    """Il solo file dello zip il cui percorso finisce con 'fine' (maiuscole ignorate)."""
    voci = [v for v in archivio.infolist() if ("/" + v.filename).lower().endswith(fine.lower())]
    if len(voci) != 1:
        raise Errore("nello zip %s %s" % ("manca" if not voci else "c'e' piu' di un", fine.lstrip("/_")))
    if voci[0].file_size > LIMITE:
        raise Errore("%s e' troppo grande" % voci[0].filename)
    return archivio.read(voci[0])


def texture_di(archivio, cartella, nome):
    """Il file della cartella il cui nome finisce con _nome, qualunque sia il prefisso."""
    voci = [v for v in archivio.namelist()
            if ("/" + v).lower().rsplit("/", 2)[-2] == cartella and v.lower().endswith("_" + nome.lower())]
    if len(voci) != 1:
        raise Errore("nello zip %s %s/..._%s" % ("manca" if not voci else "c'e' piu' di un", cartella, nome))
    return trova(archivio, "/" + voci[0])


def per(a, b):
    return [[sum(a[i][k] * b[k][j] for k in range(4)) for j in range(4)] for i in range(4)]


def matrice(x, y, z, a, b, c):
    sa, ca, sb, cb, sc, cc = math.sin(a), math.cos(a), math.sin(b), math.cos(b), math.sin(c), math.cos(c)
    return [[cc * cb, cc * sb * sa - sc * ca, cc * sb * ca + sc * sa, x],
            [sc * cb, sc * sb * sa + cc * ca, sc * sb * ca - cc * sa, y],
            [-sb, cb * sa, cb * ca, z], [0, 0, 0, 1]]


def leggi_smd(testo, nome):
    """Restituisce i genitori, i perni nel mondo e i triangoli (texture, tre righe di numeri)."""
    righe = [r.strip() for r in testo.decode("latin-1").splitlines()]
    try:
        n, s, t = (righe.index(k) for k in ("nodes", "skeleton", "triangles"))
        genitori = {}
        for r in righe[n + 1:righe.index("end", n)]:
            genitori[int(r.split()[0])] = int(r.split()[-1])
        mondo = {}
        for r in righe[s + 1:righe.index("end", s)]:
            campi = r.split()
            if campi[0] == "time":
                if mondo:
                    break  # serve solo la prima posa
                continue
            i, m = int(campi[0]), matrice(*map(float, campi[1:7]))
            mondo[i] = m if genitori[i] < 0 else per(mondo[genitori[i]], m)
        fine = righe.index("end", t)
        if (fine - t - 1) % 4:
            raise ValueError
        triangoli = [(righe[i], [[float(v) for v in righe[i + j].split()] for j in (1, 2, 3)])
                     for i in range(t + 1, fine, 4)]
    except (ValueError, KeyError, IndexError, TypeError):
        raise Errore("%s non e' un SMD valido" % nome) from None
    return genitori, {i: [m[k][3] for k in range(3)] for i, m in mondo.items()}, triangoli


def vertice(v, materiale, ossa):
    """Dagli assi dell'SMD a quelli del programma: y si inverte, e la v della texture parte dall'alto."""
    if len(v) < 10 or not 1 <= int(v[9]) <= 4 or len(v) < 10 + 2 * int(v[9]):
        raise Errore("un vertice non ha da 1 a 4 pesi")
    coppie = [(int(v[10 + 2 * i]), v[11 + 2 * i]) for i in range(int(v[9]))]
    if any(not 0 <= o < ossa for o, _ in coppie) or abs(sum(p for _, p in coppie) - 1) > 0.01:
        raise Errore("un vertice ha pesi o ossa non validi")
    coppie += [(0, 0.0)] * (4 - len(coppie))
    return struct.pack("<5f4B4fB", v[1], -v[2], v[3], v[7] % 1, (1 - v[8]) % 1,
                       *(o for o, _ in coppie), *(p for _, p in coppie), materiale)


def converti(percorso, personaggio):
    from PIL import Image
    dati = PERSONAGGI[personaggio]
    ossa, vertici, indici, scheletro = dati["ossa"], {}, [], None
    with zipfile.ZipFile(percorso) as archivio:
        for nome, saltati in dati["pezzi"]:
            genitori, perni, triangoli = leggi_smd(trova(archivio, "/" + nome), nome)
            if any(i not in genitori or i not in perni for i in range(ossa)) or \
                    any(not -1 <= genitori[i] < i for i in range(ossa)):
                raise Errore("%s non ha lo scheletro di %d ossa richiesto" % (nome, ossa))
            questo = [(genitori[i], *perni[i]) for i in range(ossa)]
            if scheletro is None:
                scheletro = questo
            elif any(a[0] != b[0] or max(abs(p - q) for p, q in zip(a[1:], b[1:])) > 0.01
                     for a, b in zip(scheletro, questo)):
                raise Errore("%s ha uno scheletro diverso dagli altri" % nome)
            for texture, angoli in triangoli:
                if texture.endswith(saltati):
                    continue
                materiale = next((m for f, m in dati["materiali"].items() if texture.endswith(f)), None)
                if materiale is None:
                    raise Errore("texture sconosciuta: %s" % texture)
                for v in angoli:
                    indici.append(vertici.setdefault(vertice(v, materiale, ossa), len(vertici)))
        if not vertici or len(vertici) > 65535:
            raise Errore("%d vertici: devono essere da 1 a 65535" % len(vertici))
        pagine = []
        for cartella in dati["cartelle"]:
            for nome, largo in dati["texture"]:
                with Image.open(io.BytesIO(texture_di(archivio, cartella, nome))) as im:
                    if im.size != (largo, 256):
                        raise Errore("%s/%s e' %dx%d invece di %dx256" % (cartella, nome, *im.size, largo))
                    pagine.append(im.convert("RGBA").tobytes("raw", "BGRA"))
    return b"".join([*(struct.pack("<i3f", g, x, -y, z) for g, x, y, z in scheletro),
                     struct.pack("<2i", len(vertici), len(indici)), *vertici,
                     struct.pack("<%dH" % len(indici), *indici), *pagine]), len(vertici), len(indici)


def main():
    p = argparse.ArgumentParser(description="Trasforma lo zip di un modello nel .bin di PokeCursor.")
    p.add_argument("zip")
    p.add_argument("personaggio", choices=sorted(PERSONAGGI))
    p.add_argument("uscita")
    p.add_argument("--forza", action="store_true", help="sovrascrive il file di uscita se esiste gia'")
    a = p.parse_args()
    if os.path.exists(a.uscita) and not a.forza:
        raise Errore("%s esiste gia': usa --forza per sovrascriverlo" % a.uscita)
    contenuto, vertici, indici = converti(a.zip, a.personaggio)
    os.makedirs(os.path.dirname(os.path.abspath(a.uscita)), exist_ok=True)
    with open(a.uscita, "wb") as f:
        f.write(contenuto)
    print("Fatto: %s (%d vertici, %d triangoli)" % (a.uscita, vertici, indici // 3))


if __name__ == "__main__":
    try:
        main()
    except ImportError:
        sys.exit("Errore: serve Pillow (python3 -m pip install pillow, oppure il pacchetto python-pillow)")
    except zipfile.BadZipFile:
        sys.exit("Errore: il file indicato non e' uno zip valido")
    except (Errore, OSError) as errore:
        sys.exit("Errore: %s" % errore)
