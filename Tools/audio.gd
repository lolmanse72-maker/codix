extends SceneTree
func _initialize():
 var out=OS.get_environment("OTLIV_OUT")+"/"
 for file in DirAccess.get_files_at("res://assets/audio"):
  if not file.ends_with(".wav.import"): continue
  var name=file.trim_suffix(".import")
  var sound=load("res://assets/audio/"+name)
  print(name," ",sound.save_to_wav(out+name))
 quit()
