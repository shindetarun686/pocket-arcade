import sys,re
sys.stdout.reconfigure(encoding="utf-8")
import UnityPy
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
pat=re.compile(sys.argv[1],re.I)
for o in env.objects:
    if o.type.name=="ResourceManager":
        d=o.parse_as_dict()
        for k,v in d['m_Container']:
            if pat.search(k): print(k, v['m_PathID'])
