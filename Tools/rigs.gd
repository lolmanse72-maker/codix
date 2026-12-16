extends SceneTree
var out=OS.get_environment("OTLIV_OUT")+"/"
func _initialize(): run.call_deferred()
func run():
 var mid=505
 var ix=0
 for name in ["resident","stranded","dockhand"]:
  var model=load("res://assets/infected/"+name+".glb").instantiate()
  root.add_child(model)
  var skin=null
  for n in model.find_children("*","MeshInstance3D",true,false):
   var a=n.mesh.surface_get_arrays(0)
   var f=FileAccess.open(out+"weights%d.raw"%mid,FileAccess.WRITE)
   f.store_buffer(a[0].to_byte_array())
   f.store_buffer(a[10].to_byte_array())
   f.store_buffer(a[11].to_byte_array())
   f.close()
   if skin==null: skin=n.skin
   for j in skin.get_bind_count():
    assert(skin.get_bind_name(j)==n.skin.get_bind_name(j))
   mid+=1
  var enemy=load("res://assets/infected/infected_visual.gd").new()
  root.add_child(enemy)
  enemy.build([2,1,0][ix])
  var actor=load("res://story_survivor.gd").new()
  actor.configure(["mara","denis","ilya"][ix],name)
  root.add_child(actor)
  var file=FileAccess.open(out+"rig%d.bin"%ix,FileAccess.WRITE)
  for clip in 4:
   for frame in 32:
    var t=frame/32.0
    if clip==0:
     actor._phase=t*TAU
     actor._stance()
     record(file,actor._rig,skin)
    else:
     enemy._speed=1.0 if clip==2 else 0.0
     enemy._urge=1.0 if clip>1 else 0.0
     enemy._phase=t*TAU
     enemy._breath=t*TAU
     enemy.pose(enemy._speed,enemy._urge,t if clip==3 else 0,0,0,0)
     record(file,enemy.rig,skin)
  file.close()
  print("exported ",name)
  model.queue_free()
  actor.queue_free()
  enemy.queue_free()
  ix+=1
 quit()
func record(f,sk,skin):
 for j in skin.get_bind_count():
  var bone=sk.find_bone(skin.get_bind_name(j))
  var tr=sk.get_bone_global_pose(bone)*skin.get_bind_pose(j)
  var p=tr.origin
  var q=tr.basis.orthonormalized().get_rotation_quaternion()
  for x in [p.x,p.y,-p.z,-q.x,-q.y,q.z,q.w]: f.store_float(x)
