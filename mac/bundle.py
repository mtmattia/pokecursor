# Packs the two .app folders, signs them ad hoc (no Apple account) and zips them keeping the Unix permissions.
import struct,hashlib,plistlib,zipfile,sys,os,time
from PIL import Image
from macho import info
sha=lambda b:hashlib.sha256(b).digest();note='''Metti qui i tuoi file .bin: ognuno è un personaggio.
Poi chiudi PokeCursor (Esci, dall'icona nella barra dei menu) e riaprilo: li trovi nel menu.
Come creare un personaggio: https://github.com/mtmattia/pokecursor/blob/main/GUIDA-MODELLI.md

Put your .bin files here: each one is a character.
Then quit PokeCursor from its icon in the menu bar and open it again: they appear in the menu.
How to make a character (in Italian): https://github.com/mtmattia/pokecursor/blob/main/GUIDA-MODELLI.md
'''.encode('utf-8')
ID=b'io.github.mtmattia.pokecursor\0'
def codehashes(d,limit):return [sha(d[i:min(i+4096,limit)]) for i in range(0,limit,4096)]
def sign(d,plist,res):
    d=bytearray(d);n=struct.unpack('<I',d[16:20])[0];o=32;link=sig=None
    for _ in range(n):
        c,s=struct.unpack('<II',d[o:o+8])
        if c==0x19 and d[o+8:o+18]==b'__LINKEDIT':link=o
        if c==0x19 and d[o+8:o+14]==b'__TEXT':text=struct.unpack('<Q',d[o+48:o+56])[0]
        if c==0x1d:sig=o
        o+=s
    limit=struct.unpack('<I',d[sig+8:sig+12])[0];slots=(limit+4095)//4096
    req=struct.pack('>III',0xfade0c01,12,0);cms=struct.pack('>II',0xfade0b01,8)
    special=[sha(res),sha(req),sha(plist)];head=88;hoff=head+len(ID)+32*3;cdlen=hoff+32*slots
    total=12+8*3+cdlen+len(req)+len(cms);size=(total+15)&~15
    struct.pack_into('<I',d,sig+12,size)
    fo=struct.unpack('<Q',d[link+40:link+48])[0];fs=limit+size-fo
    struct.pack_into('<Q',d,link+48,fs);struct.pack_into('<Q',d,link+32,(fs+16383)&~16383)
    del d[limit:]
    cd=struct.pack('>9I4B3I',0xfade0c02,cdlen,0x20400,2,hoff,head,3,slots,limit,32,2,0,12,0,0,0)+struct.pack('>IQQQQ',0,0,0,text,1)
    assert len(cd)==head,len(cd)
    cd+=ID+b''.join(special)+b''.join(codehashes(d,limit));assert len(cd)==cdlen
    a=36;b=a+cdlen;c=b+len(req)
    blob=struct.pack('>III',0xfade0cc0,total,3)+struct.pack('>6I',0,a,2,b,0x10000,c)+cd+req+cms
    return bytes(d)+blob.ljust(size,b'\0')
def check(d,plist=None,res=None):
    o,s=info_b(d)['sig'];b=d[o:o+s];_,_,n=struct.unpack('>III',b[:12]);out=[]
    for i in range(n):
        t,p=struct.unpack('>II',b[12+8*i:20+8*i]);m,l=struct.unpack('>II',b[p:p+8]);out.append((hex(t),hex(m),l))
        if m==0xfade0c02:
            f=struct.unpack('>9I4B',b[p:p+40]);h=b[p:p+l];lim,hs,pg=f[8],f[9],1<<f[12]
            good=lim==o and all(h[f[4]+hs*k:f[4]+hs*k+hs]==sha(d[k*pg:min((k+1)*pg,lim)])[:hs] for k in range(f[7]))
            out.append('codice '+('ok' if good else 'ERRATO'))
            if plist:out.append('info '+str(h[f[4]-hs:f[4]]==sha(plist))+' risorse '+str(h[f[4]-3*hs:f[4]-2*hs]==sha(res)))
    return out
def info_b(d):
    open('tmp.bin','wb').write(d);return info('tmp.bin')
ico=Image.open('../icona.png').convert('RGBA');small=Image.open('../icona.png').convert('RGBA').resize((32,32),Image.LANCZOS);ico.save('PokeCursor.icns',append_images=[small]);icns=open('PokeCursor.icns','rb').read();print('icona',len(icns),icns[:4])
plist=plistlib.dumps({'CFBundleName':'PokeCursor','CFBundleDisplayName':'PokeCursor','CFBundleIdentifier':'io.github.mtmattia.pokecursor','CFBundleExecutable':'PokeCursor','CFBundleIconFile':'PokeCursor','CFBundlePackageType':'APPL','CFBundleShortVersionString':'1.2.1','CFBundleVersion':'1.2.1','CFBundleInfoDictionaryVersion':'6.0','LSMinimumSystemVersion':'12.0','LSUIElement':True,'NSHighResolutionCapable':True})
std={'^Resources/':True,'^version.plist$':True}
res=plistlib.dumps({'files':{'Resources/PokeCursor.icns':hashlib.sha1(icns).digest()},'files2':{'Resources/PokeCursor.icns':{'hash2':sha(icns)}},'rules':std,
 'rules2':{'^.*':True,'^[^/]+$':{'nested':True,'weight':10.0},'^(Frameworks|SharedFrameworks|PlugIns|Plug-ins|XPCServices|Helpers|MacOS|Library/(Automator|Spotlight|LoginItems))/':{'nested':True,'weight':10.0},'^Resources/':{'weight':20.0},'^Info\\.plist$':{'omit':True,'weight':20.0},'^PkgInfo$':{'omit':True,'weight':20.0},'.*\\.dSYM($|/)':{'weight':11.0},'^(.*/)?\\.DS_Store$':{'omit':True,'weight':2000.0}}})
os.makedirs('out',exist_ok=True);now=time.localtime()[:6]
for a,name in(('arm64','Apple'),('x64','Intel')):
    if not os.path.exists(f'pub/{a}/PokeCursor'):print(name,'non compilato, salto');continue
    raw=open(f'pub/{a}/PokeCursor','rb').read();print(name,'firma SDK:',check(raw))
    exe=sign(raw,plist,res);print(name,'firma nuova:',check(exe,plist,res),info_b(exe)['__LINKEDIT'],len(exe))
    z=f'out/PokeCursor-Mac-{name}.zip'
    with zipfile.ZipFile(z,'w',zipfile.ZIP_DEFLATED,compresslevel=6) as f:
        def put(p,data,mode):
            i=zipfile.ZipInfo('PokeCursor/PokeCursor.app/'+p,now);i.create_system=3;i.external_attr=(mode<<16)|(0x10 if p.endswith('/') or not p else 0);i.compress_type=zipfile.ZIP_DEFLATED;f.writestr(i,data)
        for q in('','Contents/','Contents/MacOS/','Contents/Resources/','Contents/_CodeSignature/'):put(q,b'',0o40755)
        put('Contents/Info.plist',plist,0o100644);put('Contents/Resources/PokeCursor.icns',icns,0o100644);put('Contents/_CodeSignature/CodeResources',res,0o100644);put('Contents/MacOS/PokeCursor',exe,0o100755)
        # An empty folder for the user's own characters, next to the app.
        for q,data,mode in(('PokeCursor/',b'',0o40755),('PokeCursor/modelli/',b'',0o40755),('PokeCursor/modelli/put your bin here.txt',note,0o100644)):
            i=zipfile.ZipInfo(q,now);i.create_system=3;i.external_attr=(mode<<16)|(0x10 if q.endswith('/') else 0);f.writestr(i,data)
    with zipfile.ZipFile(z) as f:
        assert f.testzip() is None;print(name,os.path.getsize(z)//1048576,'MB',[(i.filename,oct(i.external_attr>>16)) for i in f.infolist()][-1])
os.remove('tmp.bin')
