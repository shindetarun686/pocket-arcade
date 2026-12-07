import json,sys
from PIL import Image,ImageDraw
L=json.load(open(sys.argv[1]))
idx=[int(x) for x in sys.argv[3].split(',')]
S=60
cols=4
W=9*S+20; H=int(11.5*S)+40
img=Image.new('RGB',(W*cols,H*((len(idx)+cols-1)//cols)),(110,45,66))
d=ImageDraw.Draw(img)
for k,i in enumerate(idx):
    l=L[i]; ox=(k%cols)*W+10; oy=(k//cols)*H+30
    d.text((ox,oy-25),f"#{i+1} icons={l['h']>>3} lo={l['h']&7} n={l['cnt']+len(l['ftue'])}",fill=(255,255,255))
    ts=[(t>>10,(t>>6)&15,t&63) for t in l['tiles']+l['ftue']]
    ts.sort()
    maxl=max(t[0] for t in ts)
    for (ly,x,y) in ts:
        px=ox+x*S; py=oy+(42-y)*S/4
        sh=int(255*(0.55+0.45*ly/max(1,maxl)))
        d.rectangle([px+2,py+2,px+S-2,py+S*1.0-2],fill=(sh,sh,sh),outline=(60,60,60),width=2)
        d.text((px+S/2-4,py+S/2-6),str(ly),fill=(200,0,0))
img.save(sys.argv[2])
