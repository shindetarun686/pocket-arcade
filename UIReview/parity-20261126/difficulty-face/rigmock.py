# PIL mock of the face rig parameters used by ReferenceDifficultyPortrait (C#).
import math
from PIL import Image
R='C:/Users/shind/Downloads/com.JindoBlu.OfflineGames/PocketArcadeOffline/Assets/Resources/ReferenceUI/'
SPR={n:Image.open(R+n+'.png').convert('RGBA') for n in ['DifficultyOutline','DifficultyFill','DifficultyEye','DifficultyHorn','DifficultyMouth','DifficultyEyebrow','BackgroundCrown','DifficultyQuad']}
COL=[(49,183,67),(255,169,7),(255,95,87),(84,93,188),(180,54,143)]
def herm(t,keys):
    if t<=keys[0][0]: return keys[0][1]
    for a,b in zip(keys,keys[1:]):
        if t<=b[0]:
            dt=b[0]-a[0];u=(t-a[0])/dt;u2=u*u;u3=u2*u
            return (2*u3-3*u2+1)*a[1]+(u3-2*u2+u)*dt*a[2]+(-2*u3+3*u2)*b[1]+(u3-u2)*dt*b[2]
    return keys[-1][1]
def table(t,vals,step=.125):
    x=t/step;i=int(math.floor(x))
    if i>=len(vals)-1: return vals[-1]
    if i<0: return vals[0]
    return vals[i]+(vals[i+1]-vals[i])*(x-i)
A=3;B=4;C=5
MASK_ANG={A:[3.11,1.82,-1.58,-6.38,-11.89,-17.39,-22.20,-25.59,-26.88],
 B:[3.11,2.25,-0.10,-3.62,-7.96,-12.79,-17.78,-22.59,-26.88,-31.77,-37.40,-42.06,-44.00]}
MOUTH_ANG={A:[0,1.64,5.69,10.86,15.86,21.52,28.12,33.60,35.90],B:[0,1.64,5.69,10.86,15.86,19.64,23.11,27.98,35.90,66.69,121.22,173.24,196.52]}
HORN_ANG={A:[0],B:[0,0,0,0,0,0,0,0,0,-4.70,-15.00,-25.30,-30.00],C:[0,0,0,0,0,0,0,0,0,-3.31,-11.31,-21.16,-30.00,-38.66,-48.20,-56.13,-59.94]}
def pose(d,tiers):
    t=d*.5 if d<=3 else 1.5+(d-3)*(2.0166667-1.5)
    late=tiers>3
    P={}
    P['maskX']=herm(t,[(0,9.8,0),(.5,12.1,0),(1,11.1,-1.6 if late else 0),(1.5,10.5,0),(2.0166667,10.5,0)])
    P['maskY']=herm(t,[(0,17.5,0),(.5,9.8,-8),(1,7.8,-4.3 if late else 0),(1.5,5.5,0),(2.0166667,5.5,0)])
    P['maskA']=table(t,MASK_ANG[A if tiers==3 else B])
    P['hornX']=herm(t,[(0,11.8,0),(.5,11.8,0),(1,35.2,0),(1.5,35.2,0),(2.0166667,31.9,0)])
    P['hornY']=herm(t,[(0,5.7,0),(.5,5.7,0),(1,19.2,0),(1.5,19.2,0),(2.0166667,1.9,0)])
    P['hornA']=table(t,HORN_ANG[tiers if tiers>3 else A])
    P['pupX']=herm(t,[(0,1.6,0),(.5,0,0)]);P['pupY']=herm(t,[(0,2.2,0),(.5,1.7,0)])
    P['mouthX']=herm(t,[(0,-6,0),(.5,0,12),(1,6,0),(1.5,.7,0),(2.0166667,.7,0)])
    P['mouthY']=herm(t,[(0,-21.3,0),(.5,-22.4,0),(1,-21.3,3.7 if late else 0),(1.5,-18.7,0),(2.0166667,-18.7,0)])
    P['mouthA']=table(t,MOUTH_ANG[A if tiers==3 else B])
    P['bottom']=herm(t,[(0,1.82,0),(.5,.722,0)])
    P['crownB']=herm(t,[(0,16.9,0),(1.5,16.9,0),(2.0166667,44.8,0)])
    P['crownW']=herm(t,[(0,24.4,0),(1.5,24.4,0),(2.0166667,52.3,0)])
    P['browX']=herm(t,[(0,17.8,0),(1.5,17.8,0),(2.0166667,0,0)]);P['browY']=herm(t,[(0,26.387,0),(1.5,26.387,0),(2.0166667,0,0)])
    P['browS']=herm(t,[(0,1,0),(1.5,1,0),(2.0166667,4.81,0)]);P['nose']=herm(t,[(0,0,0),(1.5,0,0),(2.0166667,14.6,0)])
    return P
def rot(x,y,a):
    r=math.radians(a);return x*math.cos(r)-y*math.sin(r),x*math.sin(r)+y*math.cos(r)
def layers(d,tiers,tint):
    P=pose(d,tiers);L=[];W=(255,255,255);K=(0,0,0)
    def add(s,col,x,y,w,h,a=0,flip=False,ox=0,oy=0):
        dx,dy=rot(ox,oy,a);L.append((s,col,x+dx,y+dy,w,h,a,flip))
    U=107.52
    add('DifficultyOutline',W,0,0,10.24*10.5,10.24*10.5)
    if tiers>=5: add('BackgroundCrown',W,0,P['crownW'],1.12*41.4,.74*37.8)
    hw,hh=240.92*.3,251.85*.3
    add('DifficultyHorn',W,-P['hornX'],P['hornY'],hw,hh,P['hornA'],False,2.262,-.30)
    add('DifficultyHorn',W,P['hornX'],P['hornY'],hw,hh,-P['hornA'],True,-2.262,-.30)
    if tiers>=5: add('BackgroundCrown',K,0,P['crownB'],1.12*29.4,.74*29.4)
    add('DifficultyOutline',K,0,0,10.24*8.38,10.24*8.38)
    add('DifficultyFill',tint,0,0,10.24*6.284841,10.24*6.284841)
    e=10.322581*2.3
    add('DifficultyEye',K,-15.6,0,e,e);add('DifficultyEye',K,15.6,0,e,e)
    p=10.322581*.2768*2.3
    add('DifficultyEye',W,-15.6+P['pupX']*2.3,P['pupY']*2.3,p,p);add('DifficultyEye',W,15.6+P['pupX']*2.3,P['pupY']*2.3,p,p)
    add('DifficultyQuad',tint,-P['maskX'],P['maskY'],.16*150.797,.16*61.61,P['maskA'])
    add('DifficultyQuad',tint,P['maskX'],P['maskY'],.16*150.797,.16*61.61,-P['maskA'])
    b=10.322581*P['bottom']
    add('DifficultyEye',tint,-15.9,-15.6,b,b);add('DifficultyEye',tint,15.9,-15.6,b,b)
    add('DifficultyMouth',K,P['mouthX'],P['mouthY'],.87*27.496,.48*27.496,P['mouthA'])
    if tiers>=5:
        if P['nose']>.01: add('DifficultyMouth',K,-.27,-9.01,.87*P['nose'],.48*P['nose'],14.61)
        s=P['browS']
        add('DifficultyEyebrow',K,-P['browX'],P['browY'],2.56*s,5.12*s,30,False,0,5.12*s)
        add('DifficultyEyebrow',K,P['browX'],P['browY'],2.56*s,5.12*s,-30,False,0,5.12*s)
    return L
def render(d,tiers,tint,px_per_unit=2.15*2,size=560,bg=(254,242,225,255)):
    ss=3;S=size*ss;img=Image.new('RGBA',(S,S),bg);cx=cy=S/2;k=px_per_unit*ss
    for s,col,x,y,w,h,a,flip in layers(d,tiers,tint):
        sp=SPR[s]
        if flip: sp=sp.transpose(Image.FLIP_LEFT_RIGHT)
        W_,H_=max(1,int(round(w*k))),max(1,int(round(h*k)))
        im=sp.resize((W_,H_),Image.LANCZOS)
        r,g,b_,al=im.split()
        im=Image.merge('RGBA',(r.point(lambda v,c=col[0]:v*c//255),g.point(lambda v,c=col[1]:v*c//255),b_.point(lambda v,c=col[2]:v*c//255),al))
        im=im.rotate(a,resample=Image.BICUBIC,expand=True)
        img.alpha_composite(im,(int(round(cx+x*k-im.width/2)),int(round(cy-y*k-im.height/2))))
    return img.resize((size,size),Image.LANCZOS)
if __name__=='__main__':
    import sys
    out=Image.new('RGB',(560*5,560),'white')
    for i,(d,t) in enumerate([(0,4),(1,4),(2,5),(3,4),(4,5)]):
        out.paste(render(d,t,COL[i]).convert('RGB'),(i*560,0))
    out.save('mock_new.png')
