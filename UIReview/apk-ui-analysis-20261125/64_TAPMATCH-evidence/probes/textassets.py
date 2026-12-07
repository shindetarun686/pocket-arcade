import sys
sys.stdout.reconfigure(encoding="utf-8")
import UnityPy
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
for o in env.objects:
    if o.type.name=="TextAsset":
        d=o.read()
        s=d.m_Script
        if isinstance(s,bytes): s=s.decode('utf-8','replace')
        print(o.assets_file.name,o.path_id,d.m_Name,len(s),repr(s[:120]))
