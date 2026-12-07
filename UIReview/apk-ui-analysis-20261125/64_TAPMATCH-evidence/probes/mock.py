import json,sys,random
from PIL import Image,ImageDraw
L=json.load(open(sys.argv[1])); R=sys.argv[2]; lv=int(sys.argv[4])
l=L[lv-1]; H=1600
img=Image.new('RGBA',(720,H),(111,45,66,255)); d=ImageDraw.Draw(img)
ts=[(t>>10,((t>>6)&15)*2+((t>>10)%2),(t&63)) for t in l['tiles']]
trayCy=H-290; bt=236; bb=trayCy-57.5-22; unit=min(690/9.2,(bb-bt)/11.4)
minX=min(t[1] for t in ts); maxX=max(t[1] for t in ts); minY=min(t[2] for t in ts); maxY=max(t[2] for t in ts)
bw=(maxX-minX)/2+1; bh=(maxY-minY)/4+1; ox=360-bw*unit/2; oy=(bt+bb)/2-bh*unit/2
cw=unit*.985; ch=cw*175/160*.95
icons=[2,4,34,3,13,25,26,10,22,24]
sh=Image.open(R+'/B2_TapTileShadow.png').convert('RGBA')
order=sorted(range(len(ts)),key=lambda i:(ts[i][0],-ts[i][2],ts[i][1]))
def cov(i):
    a=ts[i]; return any(b[0]>a[0] and abs(b[1]-a[1])<2 and abs(b[2]-a[2])<4 for b in ts)
random.seed(1)
for i in order:
    t=ts[i]; cx=ox+((t[1]-minX)/2+.5)*unit; cy=oy+((maxY-t[2])/4+.5)*unit
    card=Image.open(R+'/B2_TapTile%02d.png'%icons[i%len(icons)]).convert('RGBA').resize((int(cw),int(ch)))
    if cov(i):
        px=card.load()
        for y in range(card.size[1]):
            for x in range(card.size[0]):
                r,g,b,a=px[x,y]; px[x,y]=(r*171//255,g*171//255,b*171//255,a)
    s=sh.resize((int(cw),int(ch)))
    img.alpha_composite(s,(int(cx-cw/2+.1*cw),int(cy-ch/2+.09*ch)))
    img.alpha_composite(card,(int(cx-cw/2),int(cy-ch/2)))
d.rounded_rectangle([360-286,trayCy-57,360+286,trayCy+57],radius=46,fill=(0,0,0,58))
img2=Image.new('RGBA',img.size,(0,0,0,0)); d2=ImageDraw.Draw(img2)
for s in range(7):
    x=360-78*3+s*78; d2.rounded_rectangle([x-35,trayCy-37,x+35,trayCy+37],radius=16,fill=(250,255,215,40))
img.alpha_composite(img2)
for k,x in enumerate([199,360,521]):
    d.ellipse([x-53,H-132-53,x+53,H-132+53],fill=(254,187,39,255))
d.text((330,160),"Level %d"%lv,fill=(255,255,255))
img.save(sys.argv[3])
