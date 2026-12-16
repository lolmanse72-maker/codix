extends SceneTree
const F=preload("res://family_story.gd")
const C=preload("res://campaign.gd")
const A=preload("res://arm_catalog.gd")
func _initialize():
 var d={"chapters":[],"endings":[],"gear":[],"shots":[]}
 for i in 3:
  var p=F.PEOPLE[i]
  var base=F.intro(p.id,{})
  var alt=F.intro(p.id,{"denis_safe":true,"mara_reply":"mara_press"})
  var c=C.CHAPTERS[i].duplicate(true)
  c.person=p.name
  c.role=p.role
  c.task=F.TASK_GOAL[i]
  c.lines=base.lines
  c.alternate=alt.lines
  c.options=base.choices
  for o in c.options: o.merge(F.answer(o.id))
  c.intro=radio(F.INTRO_RADIO[i])
  c.message=radio(c.found)
  c.erase("found")
  c.erase("pump")
  d.chapters.append(c)
 for id in ["gate","manifest"]:
  var e=C.ENDINGS[id].duplicate(true)
  e.normal=F.ending_note(id,{})
  e.safe=F.ending_note(id,{"denis_safe":true})
  e.special=F.ending_note(id,{"ilya_reply":"ilya_people" if id=="gate" else "ilya_witness"})
  e.message=radio(e.radio)
  e.erase("radio")
  d.endings.append(e)
 for id in A.RAW: d.gear.append(A.data(id))
 var source=FileAccess.get_file_as_string("res://story_prologue.gd")
 var expr=Expression.new()
 if expr.parse(source.split("const SHOTS := ")[1].split("\n]")[0]+"\n]")!=OK: quit(1);return
 for shot in expr.execute():
  for k in ["eye_a","eye_b","at_a","at_b"]:
   var a=shot[k]
   shot[k]={"x":a.x,"y":a.y,"z":-a.z}
  d.shots.append(shot)
 FileAccess.open(OS.get_environment("OTLIV_OUT")+"/story.json",FileAccess.WRITE).store_string(JSON.stringify(d,"  "))
 quit()
func radio(lines):
 var result=[]
 for l in lines: result.append({"who":l[0],"text":l[1],"clip":l[1].sha256_text().substr(0,16)})
 return result
