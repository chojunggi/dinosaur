"""Hand-authored 1 km square at the south landing. Coordinates local to 200 m blocks."""
from math import cos,sin,pi
import random

def build(g):
    face,box,slab,hit,cone,beam,car,building=[g[f] for f in ('face','box','slab','hit','cone','beam','car','building')]
    road,grass=g['road'],g['grass']
    metal='37424a'
    r=random.Random(782)
    def panel(x,z,y,w,h,kind,uv=(.002,.002,.998,.998),angle=0,tint='ffffff',lod=0,back=False):
        dx=w*.5*cos(angle);dz=w*.5*sin(angle)
        pts=[(x-dx,y,z-dz),(x-dx,y+h,z-dz),(x+dx,y+h,z+dz),(x+dx,y,z+dz)]
        u,v,a,b=uv
        tex=[(u,v),(u,b),(a,b),(a,v)]
        face(pts,tint,kind,lod,tex)
        if back:face(pts[::-1],tint,kind,lod,tex[::-1])
    def tree(x,z,h,shrub=False):
        # Crossed cutout crowns plus a physical trunk. Keep trunk collision off hedges.
        angle=r.random()*pi*.5
        tint=r.choice(['e0ecce','cfdfb8','fff8e4','cee2b6','fcf4bf','d3e6d8'])
        floor=-.3*h if shrub else -.04
        for i in range(2):
            panel(x,z,floor,h*r.uniform(.86,1.15),h,7,angle=angle+i*pi*.5,tint=tint,lod=1,back=True)
        if not shrub:
            cone(x,z,0,.19,.112,h*.388,'695143',7,lod=0)
            hit(x,z,.36,.36)
    def sign(x,z,h,w,idx,ang=0):
        for s in (-1,1):
            px=x+s*w*.35*cos(ang);pz=z+s*w*.35*sin(ang)
            box(px,pz,.085,.085,0,h+.5,'596061',lod=0)
            box(px,pz,.24,.24,0,.22,'656967',lod=0)
        box(x,z,w+.08 if ang==0 else .09,.09 if ang==0 else w+.08,h-.04,w/4+.08,metal,lod=0)
        for t in (-1,1):
            panel(x+t*.06*sin(ang),z-t*.06*cos(ang),h,w,w/4,10,(.004,.754-idx*.25,.996,.996-idx*.25),ang+(pi if t<0 else 0))
    def lamp(x,z,side=1):
        box(x,z,.34,.34,0,.18,'6b6f6a',lod=0)
        cone(x,z,.18,.103,.066,5.65,metal,8,lod=0)
        beam((x,5.5,z),(x+side*1.04,5.93,z),.055,metal,0)
        box(x+side*1.02,z,.88,.34,5.88,.13,metal,lod=0)
        box(x+side*1.02,z,.76,.29,5.845,.05,'fff6d8',lod=0)
    def bench(x,z):
        hit(x,z,2.4,.72)
        for a in [-.91,.91]:
            box(x+a,z,.095,.64,0,.46,metal,lod=0)
            beam((x+a,.35,z-.25),(x+a,.95,z-.39),.043,metal,0)
        for j in range(5):
            box(x,z-.26+j*.126,2.4,.107,.45,.054,'a5744e',6,0)
        for j in range(3):
            box(x,z-.29-j*.027,2.4,.064,.61+j*.12,.092,'a37250',6,0)
    def store(x,z,which):
        # Real offsets for the sign, air conditioner, sunshade, parapet and drains.
        i=which
        u=[0,480,899,1325,1750,2172]
        crop=((u[i]+1)/2172,.001,(u[i+1]-1)/2172,.999)
        tint=['563d35','16467f','9c4037','bf6439','21735b'][i]
        box(x,z-6,5.98,12,0,8.03,'c3b7a2',solid=True)
        panel(x,z+.013,0,6,8,8,crop,pi,lod=1)
        box(x,z+.115,5.94,.22,3.78,1.19,tint,lod=0)
        panel(x,z+.237,3.78,5.94,1.19,8,(crop[0],.528,crop[2],.625),pi)
        box(x,z+.53,5.85,1.11,3.43,.19,tint,lod=0)
        box(x,z+1.05,5.86,.14,3.27,.21,tint,lod=0)
        box(x,z-6,6,12.37,8,.24,'746d65')
        box(x,z-6,3,3,8.24,1.42,'a19683')
        box(x+2.91,z+.1,.1,.12,0,8,'777369',lod=0)
        box(x-1.78,z+.18,1.28,.37,5.55,.85,'d6cfc1',lod=0)
        panel(x-1.78,z+.378,5.55,1.28,.85,8,(.161,.695,.205,.779),pi)
        box(x,z+.21,5.92,.39,0,.08,'877e72',lod=0)
    def fence(x,z,n):
        for h in (.29,.54,.8,1.04):
            box(x,z,n,.05 if h<1 else .105,h,.05 if h<1 else .09,metal,lod=0)
        for j in range(0,n,3):
            a=x-n/2+j
            box(a,z,.091,.095,0,1.1,metal,lod=0)
            box(a,z,.24,.21,.02,.11,'59646a',lod=0)
    def boulevard():
        slab(0,0,200,23,.047,road,3)
        for s in (-1,1):
            slab(0,s*.155,200,.115,.062,'f1ac34',9,0)
            slab(0,s*10.6,200,.12,.062,'eee6d5',9,0)
            for x in range(-97,100,9):
                for j in (3.55,7.08):slab(x,s*j,3.55,.12,.062,'ece9e3',9,0)
    def planter(x,z,w=2.4):
        hit(x,z,w,.78)
        box(x,z,w,.78,0,.54,'777675',4,0)
        box(x,z,w-.09,.71,.54,.05,'49352a',lod=0)
        for j in range(5):tree(x+w*(j-2)/5,z,.94+.24*r.random(),True)
    def bike(x,z):
        # White cycleway stencil. The rings lie flat in the pavement plane.
        for cx in (x-.54,x+.54):
            for k in range(18):
                a=k*pi/9;b=a+pi/9
                face([(cx+d*sin(q),.044,z+d*cos(q)) for q,d in ((a,.32),(b,.32),(b,.253),(a,.253))],'f6ece0',9,0)
        for ax,az,bx,bz in ((-.54,0,-.29,.37),(-.29,.37,.02,0),(.02,0,-.54,0),(.02,0,.39,.4),(.54,0,.34,.54),(.34,.54,.22,.54),(-.17,.46,-.41,.46),(-.29,.37,.37,.37)):
            beam((x+ax,.044,z+az),(x+bx,.044,z+bz),.027,'f2eee4',0)
        slab(x+1.74,z,.99,.09,.048,'f8f2ea',9,0)
        for sign in (-1,1):beam((x+2.25,.052,z),(x+1.91,.052,z+sign*.27),.041,'ecebe0',0)
    def rescue(x,z):
        # Rails carry an orange life ring with white reflective bands.
        box(x,z,.082,.115,0,1.65,metal,lod=0)
        box(x,z,.89,.12,1.34,.3,'d94720',lod=0)
        for k in range(24):
            a=k*pi/12;b=a+pi/12
            beam((x+.36*sin(a),.87+.36*cos(a),z-.14),(x+.36*sin(b),.87+.36*cos(b),z-.14),.071,
                 'f5eee0' if k%6<2 else 'f45016',0)
    def terrace():
        planter(-25,-19)
        planter(-54,-19)
        planter(-44.5,-18,1.5)
        for x in (-28,-31):
            # Sidewalk coffee tables, parasols and stools.
            z=-18.5
            hit(x,z,2.24,1.3)
            cone(x,z,0,.074,.074,2.38,metal,7,lod=0)
            cone(x,z,.78,.57,.57,.085,'956340',12,lod=0)
            cone(x,z,2.37,1.29,.12,.47,'d8ba89',12,lod=0)
            cone(x,z,2.23,1.29,1.29,.14,'81654c',12,lod=0)
            for d in (-.89,.89):
                cone(x+d,z,0,.2,.13,.43,metal,lod=0)
                cone(x+d,z,.43,.24,.24,.05,'b17445',10,lod=0)
        for x in (-66,-18,24,72):
            cone(x,-14,0,.186,.134,10.5,'8b8883',9,lod=0)
            for j in range(3):
                box(x,-14,.4,.43,1+j*.26,.15,'db9c24' if j!=1 else metal,lod=0)
            box(x,-14,.24,2.44,9,.165,metal,lod=0)
        for a,b in ((-66,-18),(-18,24),(24,72)):
            for j in (-1,0,1):
                for k in range(8):
                    def cable(t):return (a+(b-a)*t,9.24-1.3*sin(pi*t),-14+j)
                    beam(cable(k/8),cable((k+1)/8),.022,'302e2b',0)
        # Pipes and side-mounted units on the end wall.
        for x in (-55.05,-24.95):
            for j in range(3):
                z=-24-j*4
                box(x,z,.15,.155,0,7.95,'807e72',lod=0)
                box(x,z-1.2,.54,1.32,3.2,.95,'b9b6aa',lod=0)
                for k in range(7):box(x,z-1.2,.56,1.23,3.29+.11*k,.043,'464e53',lod=0)
    def signal(x,z):
        box(x,z,.23,.23,.02,6.6,'4c5455',lod=0)
        box(x,z/2,.22,abs(z),6.35,.21,metal,lod=0)
        for j in (-1,1):
            box(x,j*5, .39,2,5.65,.64,metal,lod=0)
            for side in (-1,1):
                for k in (-1,0,1):
                    box(x+.2*side,j*5+.56*k,.06,.35,5.78,.36,'38bd8c' if k==1 else '20272c',lod=0)
                    box(x+.28*side,j*5+.56*k,.28,.44,6.17,.058,'30373b',lod=0)

    def bank(i):
        gate=i==0
        slab(0,0,200,200,0,grass,5)
        slab(0,86,200,16,.019,'ddcdb7',4)
        slab(0,96,200,8,.02,'ad8461',6)
        slab(0,71,200,5.4,.025,'a14a3c',9)
        slab(0,71,200,.078,.037,'f0b940',9,0)
        for j in (-1,1):slab(0,71+2.51*j,200,.105,.034,'f4edd5',9,0)
        box(0,99,200,2,-5,5,'9d9a91',4)
        slab(0,32,200,6,.018,'cbb9a5',4)
        slab(0,-21,200,19,.023,'c6baaa',4)
        boulevard()
        for mark in (-86,-36,29,77):bike(mark,69.45)
        for x in (-72,58):rescue(x,98.5)
        if gate:
            signal(-22,13);signal(22,-13)
            for s in [-1,1]:fence(s*57,99,86)
            slab(0,0,24,200,.072,road,3)
            for s in [-1,1]:
                slab(s*.21,0,.12,200,.079,'ffb734',9,0)
                for j in range(-9,11,2):
                    slab(j,15*s,1,5,.081,'f5f5e7',9,0)
                    slab(15*s,j,5,1,.081,'f5f5e7',9,0)
                sign(s*16,56,2.75,5,1)
        else:fence(0,99,200)
        for x in (-88,-52,-16,16,52,88):
            slab(x,45,4,64,.03,'d2c8b8',4)
            lamp(x,76)
            bench(x+4,78)
            lamp(x,-13.8,-1)
            for z in [20,39,58]:
                tree(x+r.uniform(-9,-4),z+r.uniform(-2,2),r.uniform(8,14))
            tree(x+6,-15.4,r.uniform(6,9))
            if gate and abs(x)<24:continue
            # Planting beds separate the cycle lane from the steps to the river.
            for j in range(7):
                tree(x+4+j*1.82,65+r.random()*1.32,r.uniform(1.3,2.45),True)
            tree(x+5,75,r.uniform(8.1,11))
            tree(x-7,75,r.uniform(7.4,10))
            box(x-6,77,8,.41,.025,.26,'958c81',4,0)
        for x in range(-94,95,8):
            if abs(x)<21:continue
            tree(x,15+r.uniform(-1,1),r.uniform(5,11))
            if i!=-1 or not -85<x<-7:tree(x,-26,r.uniform(6,11))
        for x in (-81,-45,32,66):
            if i==-1 and x<0:continue
            ht=23+abs(x)%19
            box(x,-57,27,33,0,ht,'c9c6bc',1,solid=True)
            box(x,-57,27.8,33.7,ht,.9,'8a9190')
            box(x,-57,7,8,ht+1,3.2,'818782')
            for off in (-10,10):box(x+off,-40.36,1.65,1.12,5,ht-3,'9f9383',lod=0)
            for level in range(7,ht,4):box(x,-40.38,27.65,.62,level,.18,'888e89',lod=0)
            box(x,-43,28,7,0,5,'4a5963',2)
            box(x,-43,29,9,5,.48,'d9cebc',lod=0)
        if i==-1:
            terrace()
            for j in range(5):store(-28-j*6,-21.5,j)
            box(-42,-59,45,29,0,39,'d7cfbe',1,solid=True)
            sign(-56,-15.1,2.45,4.2,3)
            sign(-29,77,2.25,4,2,pi/2)
            sign(-91,77,2.27,4,0,pi/2)
        if i==0:sign(-23,83,2.65,5,0,pi/2)
        if i==-2:sign(71,77,2.24,4.8,0,pi/2)
    def uptown(i,j):
        slab(0,0,200,200,0,'c6bab1',4)
        g['lane']();boulevard()
        for a in (-1,1):
            for b in (-1,1):
                x=a*57;z=b*57
                if (i+j+a+b)%5==0:
                    slab(x,z,77,77,.017,grass,5)
                    for k in range(12):tree(x+r.uniform(-29,29),z+r.uniform(-29,29),r.uniform(7,13))
                else:
                    h=r.randrange(38,105);kind=r.choice([1,1,2])
                    building(x,z,46,33,h,kind)
                    box(x,z-b*17,47,18,0,6,'33475a',2,solid=True)
                    box(x,z-b*17,49,20,6,.54,'938c82')
                    for s in [-1,1]:
                        box(x+s*17,z-b*17.5,1,2,7,h-8,'aaa59c',lod=0)
                    for k in range(3):box(x+7*k-7,z+b*7,5,4,h+1,3.2,'788080',lod=0)
                for m in range(4):
                    tree(a*(27+m*18),b*19,r.uniform(7,11))
                lamp(x,b*13)
                for m in range(-9,11,2):slab(a*15,m,5,1,.074,'eeeee8',9,0)
            car(a*7.2,r.choice([-63,42,73]),i%2==0)
        sign(15,28,3.4,6.8,3)
    def ferry():
        # The boat lives in a water cell which is never a walkable bridge.
        box(0,0,37,9,-4.95,1.7,'173648')
        box(0,0,37.5,9.4,-3.32,.32,'e8edea')
        box(-2,0,28,7.2,-3,2.7,'e9e8df')
        box(-2,0,28.25,7.5,-2.33,1.54,'1c394a')
        for j in range(-15,13,2):box(j,0,.16,7.58,-2.33,1.65,'e8efee')
        box(-2,0,30,8.2,-.35,.48,'fcf6e9')
        box(-5,0,13,6,.1,2.1,'29455a')
        box(-5,0,14,6.5,2.2,.35,'dce4e5')
        box(-8,0,.15,.15,2.55,3.4,'ecdfd3')
        for s in (-1,1):
            box(1,s*4.53,33,.07,-4.1,.35,'e78235')
            box(-1,s*4.13,.14,.11,-.07,1,'afafab')
            box(-1,s*4.13,27,.11,.89,.056,'afafab')
            for x in range(-14,12,2):box(x,s*4.13,.087,.095,-.12,1.05,'d3d7d5')
            for x in (-13,-6,2,9):box(x,s*4.56,.78,.15,-3.8,.58,'f96720')
        box(3,0,2.1,2.1,.07,2.1,'d24e28')
        box(3,0,2.35,2.35,2.17,.58,'192f39')
    for i in range(-2,3):
        for j in range(-4,1):
            if j in (-1,0):
                if i==0:
                    name='coral'+str(j)
                    # Retain deck clearances and existing traffic.
                    source=g['blocks'][name]
                    name='landing'+str(j)
                    g['start'](name)
                    for layer,base in zip(g['blocks'][name],source):layer.extend(base)
                    for side in (-1,1):
                        for k in range(-98,99,6):
                            box(13.87*side,k,.36,.14,1.05,.44,metal,lod=0)
                        box(side*13.87,0,.16,200,1.46,.075,metal,lod=0)
                elif (i,j)==(-1,-1):
                    name='cruise';g['start'](name);ferry()
                else:name='water'
            else:
                name='waterfront_%s_%s'%(i,j);g['start'](name)
                if j==-2:bank(i)
                else:uptown(i,j)
            g['waterfront'][i,j]=name
