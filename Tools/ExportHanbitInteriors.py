import bpy,struct,pathlib,gzip,sys
D=pathlib.Path(sys.argv[-1] if '--' in sys.argv else 'repo/Assets/HanbitMuseum/Resources')
image=bpy.data.images[0]
image.filepath_raw=str(D.resolve()/'HanbitDepth.jpg')
image.file_format='JPEG'
bpy.context.scene.render.image_settings.file_format="JPEG"
bpy.context.scene.render.image_settings.quality=92
image.save_render(str(D.resolve()/"HanbitDepth.jpg"))
for zone in ['Atrium','Ocean']:
 with gzip.GzipFile(filename=str(D/('Hanbit'+zone+'.bytes')),mode='wb',mtime=0) as f:
  for o in bpy.context.scene.objects:
   island=zone=='Atrium' and o.name.startswith('Island_')
   if not island and not o.name.startswith(zone+'_'):continue
   mat=o.name.split('_')[1]
   if zone=='Ocean' and mat in ['oak','slat']:continue
   m=o.data; pts=[];indices=[]
   for p in m.polygons:
    x,y,z=p.center
    coords=[m.vertices[i].co for i in p.vertices]
    if island:
     vs=[(a,c,b) for a,b,c in coords]
    elif zone=='Atrium':
     if y < -11.3 and z<7.95 and abs(x)<13.3:continue
     if z<0 and p.normal.z<.9:continue
     rear=y>11.25 and z<8.01 and abs(x)<13.3 and min(v.y for v in coords)>11
     if abs(x)>13 and abs(y)<.6 and z<5 and mat in ('stone','lamp','steel','brass'):continue
     vs=[(a*(.63 if rear else 1),max(.012,c+.032) if z<0 else c, b*1.065) for a,b,c in coords]
    else:
     if y>22 and z<11.95:continue
     if mat=='navy' and y>19 and abs(x-35)<16:continue
     vs=[((a-35)*1.16,c*1.25,(16-b)*(4.8 if b<16 else 1)) for a,b,c in coords]
    start=len(pts);pts.extend(vs)
    for i in range(1,len(vs)-1):indices.extend([start,start+i+1,start+i] if zone=='Atrium' else [start,start+i,start+i+1])
   if pts:
    if island:mat='island_'+mat
    print(zone,mat,len(pts))
    f.write(bytes([len(mat)])+mat.encode()+struct.pack('<ii',len(pts),len(indices)))
    for v in pts:f.write(struct.pack('<fff',*v))
    f.write(struct.pack('<%dH'%len(indices),*indices))
