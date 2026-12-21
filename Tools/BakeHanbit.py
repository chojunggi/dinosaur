"""Bake deterministic Hanbit city blocks. Python 3, standard library only. Run from project root."""
import gzip, io, math, random, struct, pathlib
from math import pi,sin,cos,sqrt
OUT=pathlib.Path('Assets/HanbitCity/Hanbit.bytes')
N=125
BRIDGES=(-58,-48,-35,-24,-16,-9,0,8,18,27,36,49,59)
blocks={}
def start(name):
    global near,far,hits,rng
    near=[]; far=[]; hits=[]
    blocks[name]=(near,far,hits)
    rng=random.Random(name)
def sub(a,b):return tuple(x-y for x,y in zip(a,b))
def cross(a,b):return (a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0])
def unit(a):
    d=sqrt(sum(x*x for x in a))
    return tuple(x/d for x in a)
def face(p,c,k=0,lod=1,uv=None):
    n=unit(cross(sub(p[1],p[0]),sub(p[2],p[0])))
    if uv is None:uv=[(0,0)]*len(p)
    v=[(*a,*n,*bytes.fromhex(c),k,round(u*65535),round(v*65535)) for a,(u,v) in zip(p,uv)]
    if lod>=0:near.append(v)
    if lod!=0:far.append(v)
def slab(x,z,w,d,y,c,k=0,lod=1):
    if not k:k={road:3,'c1c6bb':4,grass:5,'dfd6c3':4,sand:4,'b06855':9}.get(c,0)
    a,b=x-w/2,x+w/2; f,g=z-d/2,z+d/2
    face([(a,y,f),(a,y,g),(b,y,g),(b,y,f)],c,k,lod)
def hit(x,z,w,d):hits.append((x-w/2,z-d/2,x+w/2,z+d/2))
def box(x,z,w,d,y,h,c,k=0,lod=1,solid=False,roof=None):
    if solid:hit(x,z,w,d)
    a,b=x-w/2,x+w/2;f,g=z-d/2,z+d/2
    p=[(a,f),(a,g),(b,g),(b,f)]
    for (s,t),(u,v) in zip(p,p[1:]+p[:1]):
        face([(s,y,t),(u,y,v),(u,y+h,v),(s,y+h,t)],c,k,lod)
    slab(x,z,w,d,y+h,roof or c,0,lod)
    if y>0.1 and lod>=0:face([(a,y,f),(b,y,f),(b,y,g),(a,y,g)],c,0,0)
def cone(x,z,y,r,R,h,c,n=7,k=0,lod=1,depth=1):
    def ring(s,t):return [(x+s*sin(i*2*pi/n),t,z+s*depth*cos(i*2*pi/n)) for i in range(n)]
    a,b=ring(r,y),ring(R,y+h)
    for i in range(n):face([a[i-1],a[i],b[i]]+([b[i-1]] if R else []),c,k,lod)
    if R and lod>=0:
        for i in range(1,n-1):face([b[0],b[i],b[i+1]],c,0,0)
def beam(a,b,r,c,lod=1):
    f=unit(sub(b,a)); side=unit(cross(f,(1,0,0) if abs(f[0])<.9 else (0,0,1)))
    up=cross(f,side)
    def ring(p):return [tuple(i+r*(s*j+t*k) for i,j,k in zip(p,side,up)) for s,t in ((1,1),(-1,1),(-1,-1),(1,-1))]
    u,v=ring(a),ring(b)
    for i in range(4):face([u[i-1],u[i],v[i],v[i-1]],c,0,lod)
grass='87ac64';road='505961';sand='e4dbca';concrete='bec6ca';white='f4f3e7';teal='23677a'
def tree(x,z,h=7):
    c=rng.choice(['669443','427d4e','608b41','327354','508246','8ba440'])
    box(x,z,.32,.32,0,h*.5,'644b37',lod=0)
    cone(x,z,h*.23,.18,h*.34,h*.32,c,7,lod=0)
    cone(x,z,h*.55,h*.34,h*.19,h*.35,c,lod=0)
    cone(x,z,h*.9,h*.19,0,h*.14,c,lod=0)
    hit(x,z,.42,.42)
    # Low-poly tree for the distant skyline.
    cone(x,z,.12,h*.32,0,h*.94,c,5,lod=-1)
def car(x,z,bus=False):
    c='217691' if bus else rng.choice(['d6d9d8','f5f3e9','2f3b54','bd6440','697e92'])
    w,d=(2.55,11) if bus else (1.86,4.6)
    box(x,z,w,d,.23,.78,c,lod=0,solid=True)
    box(x,z,w-.14,d-(.25 if bus else 1.8),1,1.66 if bus else .53,'223e51',lod=0)
    box(x,z,w-.12,d-(.14 if bus else 2.2),2.66 if bus else 1.53,.1,c,lod=0)
    for s in (-1,1):
        for t in (-1,1):
            box(x+s*w*.48,z+t*d*.32,.22,.68,0,.62,'233140',lod=0)
            box(x+s*w*.33,z+t*d*.5,w*.24,.05,.62,.18,white if t>0 else 'ee6345',lod=0)
def lane(z=0):
    slab(0,z,20,200,.012,road)
    for i in (-.21,.21,-8.8,8.8):slab(i,z,.13,200,.026,'ffbd4b' if abs(i)<1 else white,lod=0)
    for i in range(-96,100,12):
        for x in (-4.4,4.4):slab(x,i,.15,5,.025,white,lod=0)
def street():
    slab(0,0,200,200,0,'c1c6bb')
    lane()
    slab(0,0,200,20,.014,road)
    for i in (-1,1):
        for x in (-.21,.21,-8.8,8.8):slab(i*56,x,88,.13,.021,'ffc75a' if abs(x)<1 else white,lod=0)
        for j in range(-8,10,2):
            slab(j,14*i,1,5,.035,white,lod=0);slab(14*i,j,5,1,.035,white,lod=0)
        for j in range(-80,90,40):
            if abs(j)<18:continue
            tree(j,i*18,rng.uniform(5,9));tree(i*18,j,rng.uniform(5,9))
            box(11*i,j,.19,.19,0,7,'344c57',lod=0);box(10*i,j,2.25,.4,7,.22,'506271',lod=0)
        car(i*6.8,rng.choice([-67,-38,45,68]),i==1 and rng.random()<.52)
def building(x,z,w,d,h,kind):
    c=rng.choice(['e1e2d9','e4ddd0','f2f1e5','eae6de','d3d9d7']) if kind==1 else rng.choice(['4385a5','699cb6','80adbd','42718c','558595','6c97ab'])
    slab(x+2.6,z+1.6,w+6.5,d+4,.031,'829391')
    box(x,z,w,d,0,h,c,kind,solid=True,roof='acb8b9')
    box(x,z,w+.35,d+.35,h,.69,'dae0e0',lod=0)
    box(x,z,w*.36,d*.43,h+.69,3,'a0b1b5',lod=0)
    if kind==1:
        for s in (-1,1):
            box(x+s*w*.32,z,w*.12,d+.85,0,h+1.7,rng.choice(['9eafa9','c4ab91','b9bfbd']),lod=0)
            box(x+s*w*.32,z,w*.1,d+.9,h*.7,2.4,teal,lod=0)
    else:
        for s in (-1,1):
            box(x+s*w*.48,z,1,d+.5,0,h+1,'ced5d2',lod=0)
        for i in range(1,int(h//32)+1):box(x,z,w+.25,d+.25,i*32-1,1,'3b5c73',lod=0)
        box(x,z,w+3,d+3,4.2,.7,'d7dbd7',lod=0)
def garden(x,z):
    slab(x,z,76,76,.018,grass)
    slab(x,z,76,4,.025,sand,lod=0);slab(x,z,4,76,.026,sand,lod=0)
    for i in range(14):
        a=rng.random()*2*pi;r=rng.uniform(10,32)
        tree(x+sin(a)*r,z+cos(a)*r,rng.uniform(6,12))
    cone(x,z,.04,6,6,.4,'cee0d4',12,lod=0);cone(x,z,.45,5,5,.12,'4ca5b4',12,lod=0)
    hit(x,z,10,10)
for kind,count in [('apt',6),('office',6),('local',5),('park',2),('forest',3)]:
    for i in range(count):
        start(kind+str(i));street()
        for x in (-59,59):
            for z in (-59,59):
                if kind=='forest':
                    slab(x,z,82,82,.02,'54875a')
                    r=rng.uniform(25,39);h=rng.uniform(30,95)+65*i
                    cone(x,z,0,r,r*.55,h*.60,'497856',9);cone(x,z,h*.60,r*.55,0,h*.4,'698960',9)
                    hit(x,z,r*1.76,r*1.76)
                    for a in range(9):tree(x+36*sin(a*2),z+36*cos(a*2),10)
                elif kind=='park' or rng.random()<.12:garden(x,z)
                elif kind=='office':
                    w,d=rng.randint(28,49),rng.randint(29,52)
                    building(x+rng.randint(-8,8),z+rng.randint(-9,9),w,d,rng.randint(56,202),2)
                elif kind=='apt':
                    slab(x,z,79,79,.01,'8da77b')
                    for j in (-18,18):building(x,z+j,rng.randint(41,59),17,rng.randint(15,32)*3.1,1)
                else:
                    for j in (-17,17):
                        for l in (-17,17):building(x+j,z+l,rng.randint(19,29),rng.randint(20,29),rng.randint(2,7)*3.3,1)

# The bank is continuous. At bridge mouths the towpath crosses the road.
for s in (-1,1):
    for gate in (0,1):
        start('bank%d%d'%(s,gate))
        slab(0,0,200,200,0,grass)
        box(0,-98*s,200,4,-5,5,'acb5ac')
        slab(0,-86*s,200,20,.013,'dfd6c3')
        slab(0,-69*s,200,5,.014,'b06855')
        slab(0,0,200,22,.015,road)
        slab(0,0,200,.3,.019,'edbb6a',lod=0)
        slab(0,62*s,200,9,.018,sand)
        if gate:lane()
        else:slab(0,0,8,200,.019,sand)
        for t in (-1,1):
            for j in (20,40,60,80):
                tree(t*j,-52*s,rng.uniform(6,11));tree(t*j,21*s,8)
                tree(t*j+4,82*s,10)
                if j%40==0:
                    box(t*j,-78*s,3,.68,0,.48,'81593a',lod=0,solid=True)
                    box(t*j,-77.7*s,3,.13,.48,.46,'965f3a',lod=0)
                    box(t*j+6,-75*s,.18,.18,0,5,'334c59',lod=0)
                    box(t*j+6,-75*s,.46,.46,5,.72,white,lod=0)
        for lo,hi in ([(-100,-14),(14,100)] if gate else [(-100,100)]):
            for h in (.41,.75,1.06):box((lo+hi)*.5,-99*s,hi-lo,.065,h,.06,'465e66',lod=0)
            for j in range(lo,hi,4):box(j,-99*s,.105,.105,0,1.1,'36525a',lod=0)
start('water')
for style in ('coral','blue'):
  for part in (-1,0,1):
    start(style+str(part))
    hue='e45732' if style=='coral' else '207697'
    box(0,0,28,200,-2.8,2.8,'788e99',roof=road);lane()
    box(0,0,28.5,200,-1.5,1.2,hue)
    for sign in (-1,1):
        x=sign*12
        box(sign*13.85,0,.27,200,0,1.05,'91a6ac')
        box(sign*10.5,0,.28,200,0,.46,'c3d3cd')
        for j in range(-95,100,32):
            box(sign*10.65,j,.18,.19,0,8,'445463',lod=0)
            box(sign*9.6,j,2.36,.42,8,.25,'879ba1',lod=0)
        # Cable stays and twin pylons.
        if not part:continue
        if sign==1:box(0,-part*50,27,11,-5,2.2,'859da5')
        for t in (-part,):
            z=t*50
            beam((x,-2,z),(x*.35,91,z),1.52,hue)
            beam((x*.35,91,z),(0,102,z),1.52,hue)
            for j in range(10):
                for l in (-1,1):
                    beam((x*(.37+j*.043),90-j*5.8,z+l),(x,.3,z+l*(144-j*13)),.28,'f8e6c9')
    car(-6.5,-19);car(6.6,31,True)
# Signature towers, museum, and a low civic dome.
start('needle');street()
cone(0,0,0,54,41,176,'5095b3',16,2)
cone(0,0,176,41,18,252,'6ea7c0',16,2)
cone(0,0,428,18,5,78,'acd0d9',16,2)
for i in range(8):
    a=i*pi/4
    for (r,h),(R,H) in zip([(54,0),(41,176),(18,428)],[(41,176),(18,428),(5,506)]):
        beam((r*sin(a),h,r*cos(a)),(R*sin(a),H,R*cos(a)),.84,'daeced')
cone(0,0,506,3,0,22,'ecf3ef');hit(0,0,104,104)
start('lookout');street()
cone(0,0,0,76,29,110,'548157',14);hit(0,0,130,130)
cone(0,0,110,11,5,136,white,12);cone(0,0,246,12,20,9,'f4efdd',12)
cone(0,0,255,20,20,16,teal,16,2);cone(0,0,271,21,10,8,white,16)
for i in range(6):cone(0,0,279+i*11,3-i*.4,3-i*.4,11,'e04e2c' if i%2 else white)
start('dome');street()
box(0,0,103,62,0,28,white,solid=True)
for i in range(-48,49,6):
    for s in (-1,1):box(i,32*s,2,4,0,30,'e8e3d9')
box(0,0,110,72,28,4,'e5ddcf')
for i in range(5):cone(0,0,32+i*5,32*cos(i*pi/10),32*cos((i+1)*pi/10) if i<4 else 0,5,'53a89c',20)
start('museum');street()
box(0,35,132,66,0,29,'decfba',solid=True)
box(0,4,86,12,0,21,'416677',2,solid=True)
box(0,1,116,26,20,3,'e3d6bd',solid=False)
for i in range(-50,51,10):
    box(i,-9,1.3,1.3,0,20,'d4c7ab',solid=True)
for j in range(3):box(0,35,86-j*6,42-j*8,29+j*2,2,'91b5c5',2)
slab(0,-52,108,78,.045,sand)
for i in (-1,1):
    for j in range(4):tree(i*43,-26-j*16,9)
# World addressing: +Z north. All locations and bridge decks use absolute metres.
points=[('Riverside',-278,-332,23,6),('Skyline',-348,-665,32,27),
        ('Bridge',0,-283,0,-6),('Museum',0,-1465,0,-3),
        ('Spire',600,492,0,-36),('Observatory',-800,1228,0,-28),
        ('Dome',-1800,-895,0,-10),('East',7200,-352,0,-3),('West',-7000,348,180,-3),
        ('Market',-238,-413,150,-3),('Promenade',-347,-315,79,0),('Marina',-226,-306,46,1)]
special={(3,3):'needle',(-4,7):'lookout',(-9,-4):'dome',(0,-7):'museum'}
def tile(x,z):
    if (x,z) in waterfront:return waterfront[x,z]
    if abs(z)<2:return ('coral' if BRIDGES.index(x)%2==0 else 'blue')+str(z) if x in BRIDGES else 'water'
    if abs(z)==2:return 'bank%d%d'%(1 if z>0 else -1,x in BRIDGES)
    if (x,z) in special:return special[x,z]
    rnd=random.Random((z+62)*125+x+62)
    if any((x-i)**2+(z-j)**2 < r*r for i,j,r in [(-4,8,3),(25,25,12),(-30,40,13),(10,-42,9),(-42,-18,8),(48,9,5)]) or abs(z)>52+sin(x*.2)*6:
        return 'forest'+str(rnd.randrange(3))
    if rnd.random()<.09 or (abs(x)==1 and z==-7):return 'park'+str(rnd.randrange(2))
    if any((x-i)**2+(z-j)**2 < r*r for i,j,r in [(2,6,4),(-11,-5,3),(20,-21,6),(41,10,5),(-25,25,6),(-39,-27,4),(1,-17,6)]):
        return 'office'+str(rnd.randrange(6))
    return ('apt'+str(rnd.randrange(6))) if abs(z)<5 or sin(x*.45)+cos(z*.4)+rnd.random()>.6 else 'local'+str(rnd.randrange(5))
# Twenty-five map cells including ten river tiles and the bridge.
waterfront={}
from HanbitBank import build
build(globals())
def bake():
    data=io.BytesIO()
    def put(fmt,*values):data.write(struct.pack('<'+fmt,*values))
    put('4sHH',b'HBC2',N,len(blocks))
    for near,far,hits in blocks.values():
        put('H',len(hits))
        for rect in hits:put('4f',*rect)
        for faces in (near,far):
            verts=[];idx=[]
            for f in faces:
                n=len(verts);verts.extend(f);idx.extend([n,n+1,n+2])
                if len(f)==4:idx.extend([n,n+2,n+3])
            put('HI',len(verts),len(idx))
            for v in verts:put('6f4B2H',*v)
            put(str(len(idx))+'H',*idx)
    names=list(blocks)
    for z in range(-62,63):
        for x in range(-62,63):put('B',names.index(tile(x,z)))
    put('B',len(points))
    for name,*coords in points:
        put('B',len(name));data.write(name.encode());put('4f',*coords)
    OUT.write_bytes(gzip.compress(data.getvalue(),compresslevel=6,mtime=0))
    print(len(blocks),'templates,',len(data.getvalue()),'raw bytes,',OUT.stat().st_size,'packed')
if __name__=='__main__':bake()
