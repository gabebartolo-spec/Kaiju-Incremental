extends SceneTree
## The first rampage's own screens to PNG, as the Unity flow stills take them (U5 stills): the HUD
## two seconds in, the pause menu, photo mode as it opens, and the report panel over the pause.
## The flow test's city, the young croc with no upgrades, no input.
##
##   godot --path . --resolution 1920x1080 --windowed \
##     --script tools/capture/capture_rampage_screens.gd -- --out=<dir>

const Kit := preload("res://tools/capture/capture_kit.gd")
## capture_screens.gd SETTLE: frames a screen is on show before its shot.
const SETTLE := 20
## Seconds after the rampage is built before the HUD still and the pause (GameFlow SMOKE_PAUSE_AT).
const PAUSE_AT := 2.0


func _initialize() -> void:
	if not NativeGuard.ok(self):
		return
	var a := Kit.args({"out": "user://rampage_screens"})
	DirAccess.make_dir_recursive_absolute(str(a["out"]))
	if not Kit.window_ok():
		quit(1)
		return
	_run.call_deferred(str(a["out"]))


func _run(out: String) -> void:
	var rampage := Kit.rampage("reptilian", Kit.stats("reptilian"), 1)
	root.add_child(rampage)
	await rampage.wait_loaded()
	var built := Time.get_ticks_msec()
	await create_timer(PAUSE_AT).timeout
	var hud: RampageHud = rampage._hud
	print("HUD shown at %.1f s: %s" % [PAUSE_AT, hud.visible])
	while not hud.visible:  # the rise still running: the HUD fades in as the kaiju emerges
		await process_frame
	await Kit.frames(self, SETTLE)
	print("HUD still at %.1f s after the build" % ((Time.get_ticks_msec() - built) / 1000.0))
	print("SCREEN %s" % Kit.still(self, out, "rampage"))
	hud.pause()
	var menu := _menu(hud)
	await Kit.frames(self, SETTLE)
	print("SCREEN %s" % Kit.still(self, out, "pause"))
	menu._open_photo()
	await Kit.frames(self, SETTLE)
	print("SCREEN %s" % Kit.still(self, out, "photo"))
	for child: Node in menu.get_children():
		if child is PhotoMode:
			child.set_process(false)  # this frame's _process would run after close() nulled its camera
			(child as PhotoMode).close()
	await Kit.frames(self, 2)
	menu._open_report()
	await Kit.frames(self, SETTLE)
	print("SCREEN %s" % Kit.still(self, out, "report"))
	quit()


func _menu(hud: RampageHud) -> PauseMenu:
	for child: Node in hud.get_children():
		if child is PauseMenu:
			return child
	return null
