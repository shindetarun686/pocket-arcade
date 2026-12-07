import json,sys
from PIL import Image,ImageDraw
L=json.load(open(sys.argv[1]))
idx=[int(x) for x in sys.argv[3].split(',')]
S=56; cols=4
W=10*S+20; H=int(12*S)+40
img=Image.new('RGB',(W*cols,H*((len(idx)+cols-1)//cols)),(110,45,66))
d=ImageDraw.Draw(img)
for k,i in enumerate(idx):
    l=L[i]; ox=(k%cols)*W+10; oy=(k//cols)*H+30
    ts=[(t>>10,((t>>6)&15)+(0.5 if (t>>10)%2 else 0),(t&63)/4.0) for t in l['tiles']]
    ts.sort()
    maxl=max(t[0] for t in ts)
    d.text((ox,oy-25),f"#{i+1} icons={l['h']>>3} lo={l['h']&7} n={len(ts)} layers={maxl+1}",fill=(255,255,255))
    for (ly,x,y) in ts:
        # covered?
        cov=any(b[0]>ly and abs(b[1]-x)<1 and abs(b[2]-y)<1 for b in ts)
        px=ox+x*S; py=oy+(10.5-y)*S
        f=(150,120,130) if cov else (250,250,250)
        d.rectangle([px+2,py+2,px+S-2,py+S-2],fill=f,outline=(50,50,50),width=3)
        d.text((px+S/2-4,py+S/2-6),str(ly),fill=(200,0,0))
img.save(sys.argv[2])
