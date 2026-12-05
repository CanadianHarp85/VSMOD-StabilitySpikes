import json, math, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops
A=sys.argv[1]; out=sys.argv[2]
def avg(p): return Image.open(p).convert('RGB').resize((1,1),Image.BILINEAR).getpixel((0,0))
W,H=900,620; S=17
img=Image.new('RGB',(W,H),(14,12,24))
def render(shape, texmap, cx):
    global img
    dr=ImageDraw.Draw(img); els=json.load(open(shape))['elements']
    yaw=math.radians(35); pitch=math.radians(18)
    def proj(p):
        x,y,z=p[0]-8,p[1],p[2]-8
        x,z=x*math.cos(yaw)-z*math.sin(yaw), x*math.sin(yaw)+z*math.cos(yaw)
        return (cx+x*S, H-60-(y*math.cos(pitch)-z*math.sin(pitch))*S, y*math.sin(pitch)+z*math.cos(pitch))
    polys=[]; top=0
    for e in els:
        f,t=e['from'],e['to']; r=math.radians(e.get('rotationY',0)); top=max(top,t[1])
        def rot(p):
            x,z=p[0]-8,p[2]-8
            return (8+x*math.cos(r)-z*math.sin(r),p[1],8+x*math.sin(r)+z*math.cos(r))
        c=[(x,y,z) for x in (f[0],t[0]) for y in (f[1],t[1]) for z in (f[2],t[2])]
        fc=list(e['faces'].values())[0]; tex=fc['texture'][1:]; glow='glow' in fc
        sh={'u':1.25,'d':0.5,'n':0.8,'s':1.0,'e':0.9,'w':0.7}
        for k,q in {'w':[0,1,3,2],'e':[4,5,7,6],'d':[0,2,6,4],'u':[1,3,7,5],'n':[0,1,5,4],'s':[2,3,7,6]}.items():
            pts=[proj(rot(c[i])) for i in q]
            polys.append((sum(p[2] for p in pts)/4,[(p[0],p[1]) for p in pts],tuple(min(255,int(v*(1 if glow else sh[k]))) for v in texmap[tex])))
    for d,pts,col in sorted(polys,key=lambda a:-a[0]): dr.polygon(pts,fill=col)
    tip=proj((8,top-2,8)); g=Image.new('RGB',(W,H)); gd=ImageDraw.Draw(g)
    for rr,a in [(70,40),(40,80),(18,160)]: gd.ellipse([tip[0]-rr,tip[1]-rr,tip[0]+rr,tip[1]+rr],fill=(int(a*.1),int(a*.75),int(a*.5)))
    img=ImageChops.add(img,g.filter(ImageFilter.GaussianBlur(18)))
B=A+'/textures/block/'
base={'pole':avg(B+'pole.png'),'joint':avg(B+'joint.png'),'crystal':avg(B+'crystal.png')}
emp={'pole':avg(B+'pole.png'),'joint':avg(B+'joint-gold.png'),'crystal':avg(B+'crystal-quartz.png')}
render(A+'/shapes/block/stablebeacon.json',base,160)
render(A+'/shapes/block/stabilityspike.json',base,450)
render(A+'/shapes/block/stabilityspike.json',emp,740)
d=ImageDraw.Draw(img)
for x,t in ((160,'Stable Beacon'),(450,'Stability Spike'),(740,'Empowered Spike')): d.text((x-40,H-35),t,fill=(220,210,240))
img.save(out)
