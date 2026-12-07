import json, sys, hashlib
from pathlib import Path
import UnityPy
OUT=Path(sys.argv[2]); OUT.mkdir(parents=True,exist_ok=True)
refs={}
def walk(v):
    if isinstance(v,dict):
        if v.get('type')=='Sprite' and 'path_id' in v: refs[(v['file'],v['path_id'])]=v.get('name')
        for x in v.values(): walk(x)
    elif isinstance(v,list):
        for x in v: walk(x)
for f in sys.argv[1].split(','):
    walk(json.load(open(f,encoding='utf-8')))
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
objs = {(o.assets_file.name, o.path_id): o for o in env.objects}
man=[]
for k,nm in sorted(refs.items(), key=lambda x:str(x[1])):
    o=objs.get(k)
    if not o: continue
    try:
        sp=o.parse_as_object(); img=sp.image
        fn=OUT/f"{nm}__{k[1]}.png"; img.save(fn)
        man.append({"sprite":nm,"file":k[0],"path_id":k[1],"size":list(img.size),"sha256":hashlib.sha256(fn.read_bytes()).hexdigest()})
    except Exception as e:
        man.append({"sprite":nm,"path_id":k[1],"error":repr(e)[:100]})
json.dump(man,open(OUT/'manifest.json','w'),indent=1)
print(len(man)); print(' '.join(m['sprite']+':'+str(m.get('size')) for m in man))
