import json,re,sys,os
# Pfade relativ zum Skript: tools/eugen.py, tools/eu/*.txt, tools/eu_keys.json -> ../lang/
HERE=os.path.dirname(os.path.abspath(__file__))
keys=json.load(open(os.path.join(HERE,'eu_keys.json'),encoding='utf-8'))
N=len(keys)
OUT=os.path.join(HERE,'..','lang'); os.makedirs(OUT,exist_ok=True)
WS=re.compile(r'^((?:\s|\\n)*)(.*?)((?:\s|\\n)*)$',re.S)
PH=re.compile(r'\{\d[^}]*\}')
def build(code):
    rows={}; bad=[]
    for ln in open(os.path.join(HERE,'eu','%s.txt'%code),encoding='utf-8').read().split('\n'):
        if not ln.strip(): continue
        n,_,t=ln.partition('|')
        if not n.isdigit(): bad.append('Zeile ohne Nummer: '+ln[:40]); continue
        rows[int(n)]=t
    miss=[i for i in range(N) if i not in rows]
    if miss: bad.append('fehlend: %s'%miss[:20])
    out=[]
    for i,k in enumerate(keys):
        if i not in rows: continue
        t=rows[i].strip()
        # Anführungszeichen in der Übersetzung wie im Quelltext maskieren
        pre,core,suf=WS.match(k).groups()
        val='' if t=='' else pre+t+suf
        if sorted(PH.findall(k))!=sorted(PH.findall(val)): bad.append('%d Platzhalter: %s'%(i,val[:50]))
        if '\t' in val: bad.append('%d TAB'%i)
        out.append(k+'\t'+val)
    open(os.path.join(OUT,'lang.%s.txt'%code),'w',encoding='utf-8').write('\n'.join(out)+'\n')
    return bad
codes=sys.argv[1:] or sorted(f[:-4] for f in os.listdir(os.path.join(HERE,'eu')))
for c in codes:
    b=build(c); print(c, 'OK' if not b else b)
