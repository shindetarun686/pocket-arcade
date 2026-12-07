import sys
import UnityPy
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
want={1271:'config.bin',1772:'levels.bin'}
for o in env.objects:
    if o.assets_file.name=="resources.assets" and o.path_id in want and o.type.name=="TextAsset":
        d=o.read(); s=d.m_Script
        b=s.encode('utf-8','surrogateescape') if isinstance(s,str) else bytes(s)
        open(sys.argv[1]+'/'+want[o.path_id],'wb').write(b); print(want[o.path_id],len(b))
