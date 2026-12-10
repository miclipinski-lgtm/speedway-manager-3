extends SceneTree

func _init() -> void:
	var args := OS.get_cmdline_user_args()
	var file := FileAccess.open(args[0], FileAccess.WRITE)
	if file == null:
		quit(1)
		return
	file.store_line(Engine.get_license_text())
	for item in Engine.get_copyright_info():
		file.store_line(item.name)
		for part in item.parts:
			file.store_line(", ".join(part.files))
			file.store_line("\n".join(part.copyright))
			file.store_line(part.license)
	var licenses := Engine.get_license_info()
	for id in licenses:
		file.store_line(id)
		file.store_line(licenses[id])
	file.close()
	quit()
