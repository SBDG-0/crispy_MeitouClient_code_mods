"""Export the user's saved arrangement; no source-model edits or old exports are used.
Run: blender -b --factory-startup --python-exit-code 1 --python export_edited_blend.py -- --blend FILE --output DIRECTORY --converter EXE
"""
from pathlib import Path
import argparse,sys,json,math,subprocess,xml.etree.ElementTree as ET,hashlib
import bpy
from mathutils import Vector
p=argparse.ArgumentParser();p.add_argument('--blend',required=True);p.add_argument('--output',required=True);p.add_argument('--converter',required=True);p.add_argument('--weapon-qualities',default=str(Path(__file__).with_name('weapon_qualities.json')))
a=p.parse_args(sys.argv[sys.argv.index('--')+1:]);source=Path(a.blend).resolve();out=Path(a.output).resolve();meshdir=out/'meshes';meshdir.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(source))
if bpy.context.object and bpy.context.object.mode!='OBJECT':bpy.ops.object.mode_set(mode='OBJECT')
collection=bpy.data.collections.get('LOST PROPERTY BARREL - export these meshes')
if collection is None:raise ValueError('Prop collection not found')
objects=sorted((o for o in collection.all_objects if o.type=='MESH'),key=lambda o:o.name)
if not objects:raise ValueError('No prop meshes')
quality_path=Path(a.weapon_qualities)
qualities=json.loads(quality_path.read_text()) if quality_path.is_file() else {}
deps=bpy.context.evaluated_depsgraph_get();groups={};summaries=[]
def xyz(v):return {'x':format(v.x,'.9g'),'y':format(v.z,'.9g'),'z':format(-v.y,'.9g')}
def image_paths(material):
 result={}
 for node in material.node_tree.nodes if material.node_tree else []:
  if node.type!='TEX_IMAGE' or not node.image:continue
  path=node.image.filepath.replace('\\','/')
  if '/data/' not in path:raise ValueError('Expected original Kenshi texture: '+path)
  path='data/'+path.split('/data/',1)[1]
  result['normal_map' if node.image.colorspace_settings.name=='Non-Color' else 'texture_map']=path
 if 'texture_map' not in result:raise ValueError('Missing diffuse texture: '+material.name)
 return result
for obj in objects:
 evaluated=obj.evaluated_get(deps);mesh=evaluated.to_mesh(preserve_all_data_layers=True,depsgraph=deps)
 try:
  mesh.calc_loop_triangles()
  uv=mesh.uv_layers.active
  if uv is None:raise ValueError('No UV map: '+obj.name)
  mesh.calc_tangents(uvmap=uv.name)
  world=obj.matrix_world.copy();normal_matrix=world.to_3x3().inverted().transposed();direction_matrix=world.to_3x3();count=0
  for tri in mesh.loop_triangles:
   mat=obj.material_slots[tri.material_index].material
   if mat is None:raise ValueError('Empty material: '+obj.name)
   quality=qualities.get(obj.name)
   group_name=quality['material'] if quality else mat.name
   textures={key:quality[key] for key in ('texture_map','normal_map')} if quality else image_paths(mat)
   group=groups.setdefault(group_name,{'material':group_name,'textures':textures,'quality':quality['quality'] if quality else None,'objects':set(),'vertices':[],'faces':[]})
   group['objects'].add(obj.name);face=[]
   for loop_index in tri.loops:
    loop=mesh.loops[loop_index];point=world@mesh.vertices[loop.vertex_index].co
    normal=(normal_matrix@mesh.corner_normals[loop_index].vector).normalized();tangent=(direction_matrix@loop.tangent).normalized();binormal=-(direction_matrix@loop.bitangent).normalized();tex=uv.data[loop_index].uv
    if not all(math.isfinite(x) for v in (point,normal,tangent,binormal) for x in v):raise ValueError('Invalid vertex')
    face.append(len(group['vertices']));group['vertices'].append((point,normal,tuple(tex),tangent,loop.bitangent_sign,binormal))
   group['faces'].append(face);count+=1
  summaries.append({'object':obj.name,'vertices_in_blend':len(mesh.vertices),'triangles':count,'matrix_world':[list(row) for row in world]})
 finally:evaluated.to_mesh_clear()

def add_submesh(parent,group):
 sub=ET.SubElement(parent,'submesh',material=group['material'],usesharedvertices='false',use32bitindexes=str(len(group['vertices'])>65535).lower(),operationtype='triangle_list')
 faces=ET.SubElement(sub,'faces',count=str(len(group['faces'])))
 for face in group['faces']:ET.SubElement(faces,'face',**{k:str(i) for k,i in zip(('v1','v2','v3'),face)})
 geometry=ET.SubElement(sub,'geometry',vertexcount=str(len(group['vertices'])))
 vb=ET.SubElement(geometry,'vertexbuffer',positions='true',normals='true',texture_coords='1',texture_coord_dimensions_0='2',tangents='true',tangent_dimensions='4',binormals='true')
 for point,normal,uv,tangent,sign,binormal in group['vertices']:
  vertex=ET.SubElement(vb,'vertex');ET.SubElement(vertex,'position',**xyz(point));ET.SubElement(vertex,'normal',**xyz(normal));ET.SubElement(vertex,'texcoord',u=format(uv[0],'.9g'),v=format(1-uv[1],'.9g'));ET.SubElement(vertex,'tangent',**xyz(tangent),w=str(sign));ET.SubElement(vertex,'binormal',**xyz(binormal))
 return sub
combined=ET.Element('mesh');combined_submeshes=ET.SubElement(combined,'submeshes');parts=[]
for name,group in sorted(groups.items()):
 root=ET.Element('mesh');add_submesh(ET.SubElement(root,'submeshes'),group);add_submesh(combined_submeshes,group)
 filename='lost_property_'+name.removeprefix('LPB_').lower()+'.mesh';path=meshdir/filename
 ET.indent(root);ET.ElementTree(root).write(str(path)+'.xml',encoding='utf-8',xml_declaration=True)
 result=subprocess.run([a.converter,str(path)+'.xml'],capture_output=True,text=True)
 if result.returncode or not path.exists():raise RuntimeError('Conversion failed for '+filename+'\n'+result.stdout+result.stderr)
 parts.append({'material':name,'file':'meshes/'+filename,**group['textures'],'quality':group['quality'],'objects':sorted(group['objects']),'triangles':len(group['faces']),'barrel_collision':name=='LPB_Barrel'})
path=out/'lost_property_barrel_combined.mesh';ET.indent(combined);ET.ElementTree(combined).write(str(path)+'.xml',encoding='utf-8',xml_declaration=True)
result=subprocess.run([a.converter,str(path)+'.xml'],capture_output=True,text=True)
if result.returncode or not path.exists():raise RuntimeError('Combined conversion failed: '+result.stdout+result.stderr)
manifest={'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'source_blend':source.name,'blender_version':bpy.app.version_string,'object_count':len(objects),'triangle_count':sum(s['triangles'] for s in summaries),'parts':parts,'objects':summaries}
(out/'model_manifest.json').write_text(json.dumps(manifest,indent=2))
print('EXPORTED',len(objects),'objects;',len(parts),'texture groups;',manifest['triangle_count'],'triangles')
