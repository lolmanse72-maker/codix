extends SceneTree
func _initialize():
 if DisplayServer.get_name()=="headless":
  push_error("Geometry export needs a real renderer for MultiMesh transforms")
  quit(2)
  return
 run.call_deferred()
func run():
 var scene=load("res://main.tscn").instantiate()
 root.add_child(scene)
 current_scene=scene
 await process_frame
 scene.call("_new_run")
 await process_frame
 scene.call("_prologue_done")
 await process_frame
 for i in 3:
  if i:
   scene.campaign.story["stage"]=i
   scene.level_index=i
   scene.call("_enter_chapter")
   await process_frame
   await process_frame
  paused=true
  var data={"spawn":v(scene.player.global_position),"yaw":-rad_to_deg(scene.player.rotation.y),"goal":scene.call("_story_goal"),"targets":[v(scene.witness.global_position)],"boxes":[],"labels":[],"objects":[],"enemies":[],"notes":[]}
  data.crates=[]
  data.items=[]
  data.gates=[]
  data.ferry=[]
  for n in scene.crates: data.crates.append(v(n.global_position))
  for item in scene.items: data.items.append({"p":v(item.base),"kind":item.type})
  var cam=scene.player.find_children("*","Camera3D",true,false)[0]
  for m in scene.marks: data.targets.append(v(m.node.global_position))
  for e in scene.enemies: data.enemies.append(v(e.global_position))
  for p in scene.story_props: data.notes.append({"p":v(p.p),"title":p.title,"note":p.note})
  for n in scene.find_children("*","",true,false):
   if not n is Node3D or not n.is_visible_in_tree(): continue
   var t=n.global_transform
   var motion=0
   if scene.player.is_ancestor_of(n):
    if not cam.is_ancestor_of(n): continue
    motion=1
    t=cam.global_transform.affine_inverse()*t
   elif i==0 and n==scene.world._water: motion=2
   elif i>0 and n==scene.world._sluice: motion=2
   elif i==2 and n==scene.world._ferry_gate: motion=4
   elif n is MeshInstance3D and ((i==0 and n in scene.world._end_gate) or (i>0 and n==scene.world._gate)): motion=3
   if n is CollisionShape3D and n.shape is BoxShape3D and not n.disabled:
    if i==2 and n==scene.world._ferry_hit: data.ferry.append(data.boxes.size())
    if (i==0 and n in scene.world._barriers) or (i>0 and n==scene.world._gate_body): data.gates.append(data.boxes.size())
    data.boxes.append(pose(t.scaled_local(n.shape.size)))
   if n is Label3D: data.labels.append({"t":pose(t),"text":n.text,"size":n.pixel_size*n.font_size})
   var mesh=null
   var transforms=[]
   if n is MeshInstance3D and n.mesh:
    mesh=n.mesh
    transforms.append(pose(t))
   elif n is MultiMeshInstance3D and n.multimesh and n.multimesh.mesh:
    mesh=n.multimesh.mesh
    var mm=n.multimesh
    for j in (mm.instance_count if mm.visible_instance_count<0 else mm.visible_instance_count):
     transforms.append(pose(t*mm.get_instance_transform(j)))
   if mesh==null: continue
   var enemy=-1
   for j in scene.enemies.size():
    if scene.enemies[j].is_ancestor_of(n): enemy=j
   for j in mesh.get_surface_count():
    var mat=n.material_override
    if not mat: mat=n.get_active_material(j) if n is MeshInstance3D else mesh.surface_get_material(j)
    var key=str(mesh.get_instance_id(),"/",j)
    if not meshes.has(key):
     var a=mesh.surface_get_arrays(j)
     if not a or not a[0]: continue
     meshes[key]=meshes.size()
     var f=FileAccess.open(out+"m%d.bin"%meshes[key],FileAccess.WRITE)
     for k in [0,1,4,12]:
      var buf=a[k].to_byte_array() if a[k]!=null else PackedByteArray()
      f.store_32(buf.size())
      f.store_buffer(buf)
     f.close()
     if a[3]!=null and a[3].size()==a[0].size():
      var colors=PackedByteArray()
      for col in a[3]:
       colors.append_array(PackedByteArray([col.r8,col.g8,col.b8,col.a8]))
      FileAccess.open(out+"v%d.bin"%meshes[key],FileAccess.WRITE).store_buffer(colors)
    var color=Color.WHITE
    var tex=-1
    var uv=Vector3.ONE
    if mat is ShaderMaterial: color=Color("446475")
    if mat is BaseMaterial3D:
     color=mat.albedo_color
     uv=mat.uv1_scale
     var texture=mat.albedo_texture
     if texture:
      var id=texture.get_instance_id()
      if not textures.has(id):
       var img=texture.get_image()
       if img:
        if img.is_compressed(): img.decompress()
        img.convert(Image.FORMAT_RGBA8)
        if max(img.get_width(),img.get_height())>1024:
         var factor=1024.0/max(img.get_width(),img.get_height())
         img.resize(max(1,int(img.get_width()*factor)),max(1,int(img.get_height()*factor)))
        textures[id]=textures.size()
        img.save_png(out+"t%d.png"%textures[id])
      tex=textures.get(id,-1)
    var detail={"kind":mesh.get_class(),"path":"","normal":"","arm":"","rough":0.75,"metal":0.0,"world":false,"cutout":false,"water":false}
    if mat is BaseMaterial3D:
     detail.world=mat.uv1_world_triplanar
     detail.rough=mat.roughness
     detail.metal=mat.metallic
     detail.cutout=mat.transparency!=0
     if mat.albedo_texture: detail.path=mat.albedo_texture.resource_path
     if mat.normal_texture: detail.normal=mat.normal_texture.resource_path
     if mat.roughness_texture: detail.arm=mat.roughness_texture.resource_path
    if mat is ShaderMaterial:
     detail.water=motion==2 or "uniform bool canal" in mat.shader.code or "uniform float deepness" in mat.shader.code
     if "uniform float gust" in mat.shader.code: color=Color.WHITE
     detail.shader=mat.shader.code.left(160)
    data.objects.append({"detail":detail,"motion":motion,"mesh":meshes[key],"tex":tex,"uv":[uv.x,uv.y],"color":[color.r,color.g,color.b,color.a],"instances":transforms,"enemy":enemy})
  FileAccess.open(out+"level%d.json"%i,FileAccess.WRITE).store_string(JSON.stringify(data))
  print(i," ",data.objects.size()," ",meshes.size()," ",textures.size()," ",data.boxes.size())
  paused=false
 quit()
var meshes={}
var textures={}
var out=OS.get_environment("OTLIV_OUT")+"/"
func v(p): return {"x":p.x,"y":p.y,"z":-p.z}
func pose(t):
 return {"p":v(t.origin),"x":v(t.basis.x),"y":v(t.basis.y),"z":v(-t.basis.z)}
