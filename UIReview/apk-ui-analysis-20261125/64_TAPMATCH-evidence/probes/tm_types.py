import sys
sys.stdout.reconfigure(encoding="utf-8")
from pathlib import Path
import UnityPy
from UnityPy.helpers.TypeTreeGenerator import TypeTreeGenerator
WS = Path(r"c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/analysis-input")
gen = TypeTreeGenerator("2022.3.62f3")
gen.load_il2cpp((WS / "arm64-v8a/libil2cpp.so").read_bytes(),
                (WS / "base/assets/bin/Data/Managed/Metadata/global-metadata.dat").read_bytes())
env = UnityPy.load(str(WS / "reference/resources/data.unity3d"))
asms=set()
for o in env.objects:
    if o.type.name=="MonoScript":
        d=o.read()
        if 'TapMatch' in d.m_Namespace or 'TapMatch' in d.m_ClassName:
            asms.add(d.m_AssemblyName)
            print("script",o.assets_file.name,o.path_id,d.m_AssemblyName,d.m_Namespace,d.m_ClassName)
base="JungleFrog.TwoPlayers.TapMatch."
for cls in sys.argv[1].split(','):
    for a in asms:
        try:
            nodes=gen.get_nodes(a.replace('.dll',''), base+cls)
            print("==",cls)
            for n in nodes: print("  "*n.m_Level, n.m_Type, n.m_Name)
        except Exception as e:
            print("ERR",cls,a,e)
