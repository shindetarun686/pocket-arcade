import sys,re
sys.stdout.reconfigure(encoding="utf-8")
import UnityPy
env = UnityPy.load(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input/reference/resources/data.unity3d")
pat=re.compile(sys.argv[1],re.I)
for path,ptr in env.container.items():
    if pat.search(path):
        try:
            o=ptr.deref() if hasattr(ptr,'deref') else ptr
            print(path, o.type.name, o.path_id)
        except Exception as e:
            print(path, 'err', e)
