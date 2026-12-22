# blender -b -t 2 -P tools/bake-commuter.py -- ORIGINAL.glb src/commuter-data.js
import bpy,bmesh,sys,json,math
from collections import defaultdict
from mathutils import Vector
asset,out=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=asset)
groups=defaultdict(list)
budget={'head':980,'Portrait':750,'Strands':260,'head · WoolDye':390,'Robe':1220,'Gateway':140,'Tether':80,'Foot':300,'Hands':130,'Fingers':85}
# Art-directed matte pigments. Use the model's geometry and separate material
# islands; accessory patterns no longer depend on noisy atlas point samples.
palette={
'Portrait | Sunbaked blush':'b97960','Portrait | Silver floss':'dad1bf',
'Portrait | Fold':'9c6453','Portrait | Shade':'926051',
'Portrait | Bleary':'ebd6cd','Portrait | Kohl':'583a38',
'Portrait | Lip':'985e54','Portrait | Eye':'271a19','Portrait | Iris':'577364',
'Portrait | Glint':'f5e9d6','Portrait | Tortoiseshell':'54413b',
'Portrait | Monel':'ba9463','Portrait | Mouth':'4c3030',
'Barefoot · island patina':'b78161','Sunbaked skin':'b68162',
'Commuter | Flannel':'365956','Commuter | Golden embroidery':'b79a64',
'Commuter | Star velvet':'873745','Transit · sea glass':'2c7a79',
'Transit · gold edge':'ad995f','Transit · arc':'50aaa4',
'Transit · white fire':'acd7c5','Transit · solar flecks':'9fc6ab',
'Nail · horn':'ba917f','Nail · ridge':'b57d64','Nail · crescent':'c29d84',
'Nail · ivory edge':'d2b49b','Nail · cuticle':'a36c59','Nail · fold':'a7745c',
'Keratin':'bd997f'}
omit={'Portrait | Veins','Portrait | Sclera capillaries'}
key=Vector((.40,-.67,.75)).normalized()
bounce=Vector((-.65,.33,.55)).normalized()
depg=bpy.context.evaluated_depsgraph_get()
for o in bpy.context.scene.objects:
 if o.type!='MESH' or 'FX' in o.name or 'Tea' in o.name or 'Morning' in o.name: continue
 keys=[k for k in budget if k in o.name]
 if not keys: continue
 # These barefoot shells have open edge rings in the source. Create a closed
 # skin volume before decimation, leaving nail and luminous cuff meshes separate.
 if o.name.startswith('EW Foot.') and 'Color' in o.name:
  bm=bmesh.new();bm.from_mesh(o.data)
  bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.001)
  rings=[e for e in bm.edges if e.is_boundary]
  if rings:bmesh.ops.holes_fill(bm,edges=rings,sides=0)
  bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
  bm.to_mesh(o.data);bm.free();o.data.update()
 mod=o.modifiers.new('Browser decimation','DECIMATE')
 mod.ratio=min(1,(460 if o.name.startswith('EW Foot.') and 'Color' in o.name else budget[keys[-1]])/(sum(max(1,len(p.vertices)-2) for p in o.data.polygons) or 1))
 depg.update()
 ev=o.evaluated_get(depg); m=ev.to_mesh();m.calc_loop_triangles()
 base=list(o.data.materials)
 materials=[]
 for mat in base:
  label=mat.name if mat else ''
  c=palette.get(label,'958475')
  materials.append((label,[int(c[i:i+2],16) for i in (0,2,4)]))
 grp='left' if 'Foot.L' in o.name else 'right' if 'Foot.R' in o.name else 'body'
 if 'Tether' in o.name: continue
 points=[o.matrix_world@v.co for v in m.vertices]
 # Weld smoothed normals by position within each silhouette, but not between
 # materials: eyes, trim and nails keep their distinct shapes.
 acc=defaultdict(lambda:Vector((0,0,0)))
 def kk(i,mat):
  return (mat,*(round(f,4) for f in points[i]))
 for tri in m.loop_triangles:
  for i in tri.vertices:
   acc[kk(i,tri.material_index)]+=tri.normal*max(.00001,tri.area)**.52
 for tri in m.loop_triangles:
  label,col=materials[tri.material_index]
  if label in omit: continue
  rgb=[]
  for i in tri.vertices:
   n=acc[kk(i,tri.material_index)].normalized()
   light=.81+.20*max(0,n.dot(key))+.08*max(0,n.dot(bounce))
   if label=='Commuter | Flannel':
    x,back,z=points[i]
    # Smooth controlled warm fold on the central robe lapel.
    seam=max(0,1-abs(x-(.20*z-.21))/.049)*max(0,1-abs(z-.89)/.24)*max(0,min(1,(-back-.09)/.11))
    pigment=[k*(1-seam*.47)+v*seam*.47 for k,v in zip(col,(169,143,92))]
   else:pigment=col
   rgb.append(''.join(f'{max(0,min(255,round(k*light+6*max(0,n.z)))):02x}' for k in pigment))
  groups[grp].append([rgb,*[list(points[i]) for i in tri.vertices]])
 ev.to_mesh_clear()
for name,faces in groups.items():
 if name=='body': cx=cy=zz=0
 else:
  vp=[pt for face in faces for pt in face[1:]]
  cx=(min(p[0] for p in vp)+max(p[0] for p in vp))/2
  cy=(min(p[1] for p in vp)+max(p[1] for p in vp))/2
  zz=min(p[2] for p in vp)
 for face in faces:
  face[1:]=[[round(x-cx,3),round(z-zz,3),round(-y+cy,3)] for x,y,z in face[1:]]
indexed={}
for name,faces in groups.items():
 vertices=[]; used={}
 def index(p):
  key=tuple(p)
  if key not in used:
   used[key]=len(vertices);vertices.append(p)
  return used[key]
 indexed[name]={'vertices':vertices,'faces':[[color,index(a),index(b),index(c)] for color,a,b,c in faces]}
open(out,'w').write('const commuterMesh='+json.dumps(indexed,separators=(',',':'))+';\n')
print({k:len(v) for k,v in groups.items()})
