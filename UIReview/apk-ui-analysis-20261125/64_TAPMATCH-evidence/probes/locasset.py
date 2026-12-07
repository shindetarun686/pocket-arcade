import sys, struct, json
sys.stdout.reconfigure(encoding="utf-8")
import UnityPy
ids=[int(x) for x in sys.argv[1].split(',')]
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
out={}
for o in env.objects:
    if o.assets_file.name == "resources.assets" and o.path_id in ids:
        raw=o.get_raw_data()
        name=o.parse_monobehaviour_head().m_Name
        pos=0; strs=[]
        while pos+4<=len(raw):
            n=struct.unpack_from("<i",raw,pos)[0]
            if 0<n<3000 and pos+4+n<=len(raw):
                try:
                    t=raw[pos+4:pos+4+n].decode('utf-8')
                    if all(c.isprintable() or c in "\n\r\t" for c in t):
                        strs.append(t); pos=(pos+4+n+3)&~3; continue
                except UnicodeDecodeError: pass
            pos+=4
        out[name]=strs
json.dump(out,open(sys.argv[2],'w',encoding='utf-8'),ensure_ascii=False,indent=1)
for k,v in out.items(): print(k, v[:4])
