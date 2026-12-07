import cv2,math
from PIL import Image,ImageDraw,ImageFont
from rigmock import render,COL
OUT='c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/PocketArcadeOffline/UIReview/parity-20261126/difficulty-face/'
D='C:/Users/shind/Downloads/'
LOG='c:/Users/shind/Downloads/com.JindoBlu.OfflineGames/PocketArcadeOffline/Logs/setup-web-playtest/'
def frame(v,t):
    c=cv2.VideoCapture(D+v);c.set(cv2.CAP_PROP_POS_MSEC,t*1000);ok,f=c.read();return Image.fromarray(f[:,:,::-1])
def crop_orig(v,t,cx=360,cy=660,half=140,size=280):
    return frame(v,t).crop((cx-half,cy-half,cx+half,cy+half)).resize((size,size),Image.LANCZOS)
def crop_ours(game,tier,size=280):
    im=Image.open(LOG+'%s-setup-tier-%d.png'%(game,tier)).convert('RGB');k=im.width/720;H=im.height/k;f=H/1612
    cy=658.5*f*k;return im.crop((int(220*k),int(cy-140*k),int(500*k),int(cy+140*k))).resize((size,size),Image.LANCZOS)
def label(im,text):
    d=ImageDraw.Draw(im);d.rectangle([0,0,im.width,16],fill=(0,0,0));d.text((3,2),text,fill=(255,255,0));return im
def lerpc(a,b,u):return tuple(int(round(a[i]+(b[i]-a[i])*u)) for i in range(3))
def tint(v):
    lo=int(math.floor(v));hi=min(4,int(math.ceil(v)));b=v-lo;b=b*b;return lerpc(COL[lo],COL[hi],b)
# Sheet 1: tiers
cols=[('Easy','Screen_Recording_20261122_123528.mp4',9.14,0,4),('Medium','Screen_Recording_20261122_123528.mp4',7.54,1,4),('Hard','Screen_Recording_20261122_124345.mp4',2.68,2,5),('Extra Hard','Screen_Recording_20261122_123528.mp4',13.14,3,4),('Ultra Hard',None,None,4,5)]
S=Image.new('RGB',(280*5,280*3+30),'white');d=ImageDraw.Draw(S)
d.text((4,4),'Row 1: ORIGINAL recording frames [O]   Row 2: OUR web build BEFORE (Logs/setup-web-playtest, 118_RINGSORT)   Row 3: PIL mock of NEW rig parameters',fill='black')
for i,(n,v,t,tier,tiers) in enumerate(cols):
    if v: S.paste(label(crop_orig(v,t),'ORIG %s %s %.2fs'%(n,v[-10:-4],t)),(i*280,30))
    else:
        im=Image.new('RGB',(280,280),(235,235,235));ImageDraw.Draw(im).text((20,130),'Ultra Hard never recorded\n(APK data only)',fill='black');S.paste(label(im,'ORIG Ultra Hard: none'),(i*280,30))
    S.paste(label(crop_ours('118_RINGSORT',tier),'OURS before tier %d'%tier),(i*280,310))
    S.paste(label(render(tier,tiers,COL[tier],2.15,280).convert('RGB'),'MOCK new %s (%d-stop rig)'%(n,tiers)),(i*280,590))
S.save(OUT+'face-tiers-original-before-new.png')
# Sheet 2: mid-drag
mids=[(11.14,386.0),(11.54,451.5),(12.34,565.5),(12.74,597.0),(8.34,None)]
S=Image.new('RGB',(280*4,280*2+30),'white');d=ImageDraw.Draw(S)
d.text((4,4),'Mid-drag (4-stop slider, 123528). Top: ORIGINAL [O]. Bottom: PIL mock at the slider value implied by the knob x (stop = (x-118.8)/160.8)',fill='black')
for i,(t,cx) in enumerate(mids[:4]):
    v=(cx-118.8)/160.8
    S.paste(label(crop_orig('Screen_Recording_20261122_123528.mp4',t),'ORIG %.2fs knob x=%.0f'%(t,cx)),(i*280,30))
    S.paste(label(render(v,4,tint(v),2.15,280).convert('RGB'),'MOCK value %.2f'%v),(i*280,310))
S.save(OUT+'face-middrag-original-vs-new.png')
# Sheet 3: knob pulse, original vs mock
from PIL import Image as I
def knob_mock(scale,colour,size=200,px=2.0):
    ss=4;S=size*ss;im=I.new('RGBA',(S,S),(254,242,225,255));d=ImageDraw.Draw(im)
    c=S/2
    # white rail behind (104 px tall) and coloured fill left / grey right, as on the original frame
    d.rectangle([0,c-52*px*ss,S,c+52*px*ss],fill=(255,255,255))
    d.rectangle([0,c-36*px*ss,c,c+36*px*ss],fill=colour)
    d.rectangle([c,c-36*px*ss,S,c+36*px*ss],fill=(106,106,106))
    r=123/2*scale*px*ss;d.ellipse([c-r,c-r,c+r,c+r],fill=(255,255,255))
    r2=66/2*scale*px*ss;cc=tuple(int(v*.8) for v in colour);d.ellipse([c-r2,c-r2,c+r2,c+r2],fill=cc)
    return im.resize((size,size),I.LANCZOS).convert('RGB')
def smooth(p):
    u=p*2 if p<.5 else (1-p)*2;u=max(0,min(1,u));return u*u*(3-2*u)
ts=[6.30+i*0.0833 for i in range(13)]
S=I.new('RGB',(200*13,200*2+30),'white');d=ImageDraw.Draw(S)
d.text((4,4),'Knob blink over one second. Top: ORIGINAL 123528 (Medium, idle) [O], crop 200x200 px around the knob, 1:1. Bottom: mock of ReferenceKnobPulse (scale 1 -> 1.1 -> 1, period 1 s, phase 0 at screen open 5.82 s)',fill='black')
for i,t in enumerate(ts):
    f=frame('Screen_Recording_20261122_123528.mp4',t).crop((180,910,380,1110))
    S.paste(label(f,'ORIG %.2fs'%t),(i*200,30))
    ph=(t-5.82)%1.0;sc=1+0.1*smooth(ph)
    S.paste(label(knob_mock(sc,(255,169,7),200,1.0),'MOCK ph %.2f x%.3f'%(ph,sc)),(i*200,230))
S.save(OUT+'knob-blink-original-vs-new.png')
