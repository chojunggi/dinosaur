"""Validate the actual compressed Unity asset without requiring Unity. Run from root."""
import gzip,io,math,struct
from pathlib import Path

raw=io.BytesIO(gzip.decompress(Path('Assets/HanbitCity/Hanbit.bytes').read_bytes()))
def get(fmt):
    return struct.unpack('<'+fmt,raw.read(struct.calcsize('<'+fmt)))
tag,n,count=get('4sHH')
assert tag==b'HBC2' and n==125 and count==55
bounds=[];meshes=[]
for t in range(count):
    bounds.append([get('4f') for _ in range(get('H')[0])])
    for a,b,c,d in bounds[-1]:
        assert -100<=a<c<=100 and -100<=b<d<=100
    lod=[]
    for _ in range(2):
        vertices,indices=get('HI')
        assert indices%3==0
        for v in range(vertices):
            x,y,z,nx,ny,nz,r,g,b,k,u,v=get('6f4B2H')
            assert abs(x)<250 and abs(z)<250 and -6<y<550
            assert abs(nx*nx+ny*ny+nz*nz-1)<1e-5 and k<=10
        assert all(i<vertices for i in get(str(indices)+'H'))
        lod.append(indices//3)
    assert bool(lod[0])==bool(lod[1])==(t!=26)
    meshes.append(lod)
grid=raw.read(n*n)
assert len(grid)==n*n and max(grid)<count
for j in range(-62,63):
    for i in range(-62,63):
        value=grid[(j+62)*n+i+62]
        if value>=37:assert -2<=i<=2 and -4<=j<=0
        if -2<=i<=2 and -4<=j<=0:assert value>=37 or value==26
def at(i,j):return grid[(j+62)*n+i+62]
def clear(x,z):
    if abs(x)>12499 or abs(z)>12499:return False
    i,j=math.floor((x+100)/200),math.floor((z+100)/200)
    u,v=x-i*200,z-j*200
    if abs(z)<301 and (not meshes[at(i,0)][0] or abs(u)>9.96):return False
    return not any(a-.34<u<c+.34 and b-.34<v<d+.34 for a,b,c,d in bounds[at(i,j)])
stops=get('B')[0]
for _ in range(stops):
    name=raw.read(get('B')[0]).decode('ascii')
    x,z,yaw,pitch=get('4f')
    assert clear(x,z),name
assert not raw.read(1)
assert stops==12
bridges=0
for i in range(-62,63):
    if at(i,0)!=26:
        bridges+=1
        for step in range(-1600,1601):
            assert clear(i*200,step*.25),(i,step)
        assert not clear(i*200+14,0)
    else:
        assert all(not clear(i*200,j) for j in range(-300,301,25))
assert bridges==13
assert all(clear(i,-314) for i in range(-12499,12500))
assert not clear(12500,0)
print(n*n,'blocks /',count,'templates /',bridges,'bridges pass at 25 cm intervals /',stops,'stops clear')
print('Max triangle count per near and far template:',*[max(m[i] for m in meshes) for i in range(2)])
