import json,sys
d=json.load(open(sys.argv[1],encoding='utf-8'))
maxdepth=int(sys.argv[2]) if len(sys.argv)>2 else 99
filt=sys.argv[3] if len(sys.argv)>3 else None
seen={}
for n in d['nodes']:
    p=n['path']; dep=p.count('/')
    if dep>maxdepth: continue
    if filt and filt not in p: continue
    cs=[]
    for c in n['c']:
        t=c['t'].split('.')[-1]
        s=t
        if 'sprite' in c or 'Sprite' in c: 
            sp=c.get('Sprite') or c.get('sprite')
            if isinstance(sp,dict): s+='['+str(sp.get('name'))+']'
        if 'Color' in c: s+=str(c['Color'])
        if 'text' in c: s+='"'+str(c['text'])[:60]+'"'
        if 'fontColor' in c: s+=str(c['fontColor'])
        if 'f' in c and t not in ('Image',): s+=' '+json.dumps(c['f'],ensure_ascii=False)[:600]
        cs.append(s)
    rt=n['rt']
    print(('  '*dep)+p.split('/')[-1], ('' if n['active'] else '(off)'), rt.get('pos'), rt.get('size'), rt.get('amin'),rt.get('amax'), ' | '.join(cs))
