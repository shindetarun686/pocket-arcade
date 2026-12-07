import cv2,sys,numpy as np
p,t0,t1=sys.argv[1],float(sys.argv[2]),float(sys.argv[3])
yc=float(sys.argv[4]) if len(sys.argv)>4 else 1009.5
c=cv2.VideoCapture(p);k=c.get(3)/720;c.set(cv2.CAP_PROP_POS_MSEC,t0*1000)
while True:
    ok,f=c.read()
    t=c.get(cv2.CAP_PROP_POS_MSEC)/1000
    if not ok or t>t1:break
    g=f.astype(int)[:,:,::-1]
    y=int(yc*k); row=g[y]
    white=row.min(1)>240
    # inner disc: longest non-white run bounded by white on both sides that has length 60-100 px(720)
    runs=[];s=None
    for x in range(len(row)):
        if not white[x] and s is None: s=x
        if white[x] and s is not None: runs.append((s,x-1)); s=None
    cand=[r for r in runs if 55*k<r[1]-r[0]<95*k and r[0]>0 and white[r[0]-1] and r[1]+1<len(row) and white[r[1]+1]]
    if not cand: print('%.3f no knob'%t); continue
    a,b=cand[0]; cx=(a+b)/2
    ctr=g[y-4:y+5,int(cx)-4:int(cx)+5].reshape(-1,3).mean(0)
    col=g[:,int(cx)]; wcol=col.min(1)>240
    # ring vertical extent: contiguous white from just above inner disc top going up
    ys=np.where(~wcol[int(940*k):int(1080*k)])[0]
    # walk up from y
    yy=y
    while yy>0 and not wcol[yy]: yy-=1
    top=yy
    while top>0 and wcol[top]: top-=1
    yy=y
    while yy<len(col)-1 and not wcol[yy]: yy+=1
    bot=yy
    while bot<len(col)-1 and wcol[bot]: bot+=1
    # left ring extent along row
    L=a-1
    while L>0 and white[L]: L-=1
    R=b+1
    while R<len(row)-1 and white[R]: R+=1
    print('%.3f cx=%.1f inner=%.1f ctr=%s ringV=%.1f..%.1f (%.1f) ringH=%.1f..%.1f'%(t,cx/k,(b-a+1)/k,ctr.round(0),top/k,bot/k,(bot-top)/k,L/k,R/k))
