import gzip,struct,math
f=gzip.open('Assets/HanbitPlans/StoneShell.bytes','rb')
walls=[]
while b:=f.read(2):
 if b[1]==2:f.read(12);continue
 v=struct.unpack('<12i',f.read(48))
 if b[1]==1 or b[0]==12:
  x,h,z=[i/1000 for i in v[:3]];w,d,l=[sum(v[j::3])/1000 for j in (3,4,5)]
  if b[0]==12:h-=.49;d=2.2
  walls.append((min(x,x+w),max(x,x+w),h,h+d,min(z,z+l),max(z,z+l)))
path=[(0,-21,0),(0,-7,0),(10,-7,0),(10,14,0),(16.85,14,0),(16.85,26.7,0),(18.75,26.7,0),(18.75,24.9,0),(18.75,15.3,5.42),(18.75,14,5.42),(22.2,14,5.42),(22.2,23.4,5.42),(12.65,23.4,5.42),(22.2,23.4,5.42),(22.2,25.25,5.42),(22.2,30.65,10.084),(22.2,40,10.084),(-22.2,40,10.084),(-22.2,31.6,10.084),(-17.54,31.6,10.084)]
for p,q in zip(path,path[1:]):
 for i in range(201):
  x,z,h=[a+(b-a)*i/200 for a,b in zip(p,q)]
  for a,b,c,d,e,g in walls:
   if c<h+1.45 and h<d and a-.24<x<b+.24 and e-.24<z<g+.24:raise ValueError((p,q,a,b,c,d,e,g))
  for Z,w,d in [(1,8.5,4.2),(20,16,4),(34,19.5,4)]:
   if h<1.68:assert (x/(w+.25))**2+((z-Z)/(d+.25))**2>1
print('Plan clearance passed', len(walls), 'walls', len(path), 'points', round(sum(map(math.dist,path,path[1:])),2), 'm')
