import json,sys
from PIL import Image,ImageDraw
L=json.load(open(sys.argv[1]))
idx=[int(x) for x in sys.argv[3].split(',')]
S=22; cols=8
W=10*S+10; H=int(12*S)+20
img=Image.new('RGB',(W*cols,H*((len(idx)+cols-1)//cols)),(110,45,66))
d=ImageDraw.Draw(img)
for k,i in enumerate(idx):
    l=L[i]; ox=(k%cols)*W+5; oy=(k//cols)*H+15
    ts=[(t>>10,((t>>6)&15)+(0.5 if (t>>10)%2 else 0),(t&63)/4.0) for t in l['tiles']]
    ts.sort(); d.text((ox,oy-13),str(i+1),fill=(255,255,255))
    for (ly,x,y) in ts:
        px=ox+x*S; py=oy+y*S   # Y DOWN
        v=min(255,120+ly*25)
        d.rectangle([px+1,py+1,px+S-1,py+S-1],fill=(v,v,v),outline=(40,40,40))
img.save(sys.argv[2])
