import struct,sys
def info(p):
    d=open(p,'rb').read();h=struct.unpack('<8I',d[:32]);o=32;r={'size':len(d),'cpu':hex(h[1]),'type':h[3]}
    for _ in range(h[4]):
        c,s=struct.unpack('<II',d[o:o+8])
        if c==0x19:
            n=d[o+8:o+24].rstrip(b'\0').decode();va,vs,fo,fs=struct.unpack('<4Q',d[o+24:o+56])
            if n in('__TEXT','__LINKEDIT'):r[n]=(fo,fs,vs)
        if c==0x1d:r['sig']=struct.unpack('<II',d[o+8:o+16])
        if c==0x32:v=struct.unpack('<I',d[o+12:o+16])[0];r['min']=(v>>16,v>>8&255)
        if c==0x24:v=struct.unpack('<I',d[o+8:o+12])[0];r['min']=(v>>16,v>>8&255)
        if c==2:r['symtab']=struct.unpack('<4I',d[o+8:o+24])
        if c in(0xc,0x80000018):
            q=struct.unpack('<I',d[o+8:o+12])[0];r.setdefault('libs',[]).append(d[o+q:o+s].rstrip(b'\0').decode())
        o+=s
    r['cmds_end']=o;return r
if __name__=='__main__':
    for p in sys.argv[1:]:print(p,info(p))
