import json, sys, random
from PIL import Image
A=sys.argv[1]
def faces(tex, f, t, glow=0):
    sx, sy, sz = t[0]-f[0], t[1]-f[1], t[2]-f[2]
    d = {}
    for name,(w,h) in {"north":(sx,sy),"south":(sx,sy),"east":(sz,sy),"west":(sz,sy),"up":(sx,sz),"down":(sx,sz)}.items():
        w,h=min(w,16),min(h,16); u0=8-w/2; v0=0 if name not in("up","down") else 8-h/2
        face={"texture":"#"+tex,"uv":[round(u0,3),round(v0,3),round(u0+w,3),round(v0+h,3)]}
        if glow: face["glow"]=glow
        d[name]=face
    return d
def el(n,tex,f,t,glow=0,rotY=0):
    e={"name":n,"from":f,"to":t,"faces":faces(tex,f,t,glow)}
    if rotY: e["rotationOrigin"]=[8,f[1],8]; e["rotationY"]=rotY
    return e
tex={"pole":"stabilityspikes:block/pole","joint":"stabilityspikes:block/joint","crystal":"stabilityspikes:block/crystal"}
spike=[el("Spike","pole",[7.6,0,7.6],[8.4,2.5,8.4]),
 el("LowerShaft","pole",[7.3,2.5,7.3],[8.7,11,8.7]),
 el("LowerCollar","joint",[6.9,10,6.9],[9.1,12.5,9.1],rotY=45),
 el("RodA","pole",[7.05,12.5,7.6],[7.85,22,8.4]),
 el("RodB","pole",[8.15,12.5,7.6],[8.95,22,8.4]),
 el("MidBand","joint",[6.9,16.5,7.4],[9.1,17.3,8.6]),
 el("UpperCollar","joint",[7.0,22,7.0],[9.0,23.5,9.0],rotY=45),
 el("Neck","pole",[7.55,23.5,7.55],[8.45,24.5,8.45]),
 el("CrystalLower","crystal",[7.2,24.5,7.2],[8.8,26.5,8.8],glow=255,rotY=45),
 el("CrystalUpper","crystal",[7.5,26.5,7.5],[8.5,27.8,8.5],glow=255,rotY=45),
 el("CrystalTip","crystal",[7.8,27.8,7.8],[8.2,28.4,8.2],glow=255,rotY=45)]
lamp=[el("Base","joint",[6.5,0,6.5],[9.5,1.5,9.5],rotY=45),
 el("Neck","pole",[7.3,1.5,7.3],[8.7,3.5,8.7]),
 el("Collar","joint",[7.0,3.5,7.0],[9.0,5,9.0],rotY=45),
 el("CrystalLower","crystal",[7.2,5,7.2],[8.8,7,8.8],glow=255,rotY=45),
 el("CrystalUpper","crystal",[7.5,7,7.5],[8.5,8.3,8.5],glow=255,rotY=45),
 el("CrystalTip","crystal",[7.8,8.3,7.8],[8.2,8.9,8.2],glow=255,rotY=45)]
for n,els in (("stabilityspike",spike),("stablebeacon",lamp)):
    json.dump({"textureWidth":16,"textureHeight":16,"textures":tex,"elements":els},open(f"{A}/shapes/block/{n}.json","w"),indent=2)

random.seed(7)
def img(fn, f):
    im=Image.new('RGBA',(16,16))
    for x in range(16):
        for y in range(16):
            c=f(x,y); im.putpixel((x,y),tuple(max(0,min(255,int(v))) for v in c)+(255,))
    im.save(fn)
B=A+'/textures/block/'; I=A+'/textures/item/'
cols=[random.randint(-6,6) for _ in range(16)]
img(B+'pole.png', lambda x,y: [c+random.randint(-5,5)+cols[x] for c in ((56,66,64) if x in (6,7) else (34,38,40))])
def joint(base, inlay, edge):
    return lambda x,y: [c+random.randint(-6,6) for c in (inlay if y in (7,8) else edge if y in (0,15) else base)]
img(B+'joint.png', joint((64,72,72),(30,200,150),(42,46,48)))
img(B+'joint-gold.png', joint((196,158,62),(110,200,80),(140,108,36)))
def crystal(edge):
    def f(x,y):
        t=(max(abs(x-7.5),abs(y-7.5))/8)**1.5
        c=[230-(230-edge[0])*t, 255-(255-edge[1])*t, 238-(238-edge[2])*t]
        if (x+y)%7==0: c=[v+8 for v in c]
        return c
    return f
img(B+'crystal.png', crystal((30,200,150)))
img(B+'crystal-quartz.png', crystal((170,240,215)))
img(I+'temporaltallow.png', lambda x,y: [c+random.randint(-8,8) for c in ((40,190,140) if random.random()<0.15 else (225,210,185))])
img(I+'luminescentgrease.png', lambda x,y: [c+random.randint(-10,10) for c in ((210,255,235) if random.random()<0.2 else (60,205,155))])
img(I+'glowingbar.png', lambda x,y: [c+random.randint(-8,8) for c in ((150,250,210) if y in (3,4) else (30,170,125))])
img(I+'glowingbrick.png', lambda x,y: [c+random.randint(-8,8) for c in ((200,255,230) if (x+y)%5==0 else (70,215,165))])
