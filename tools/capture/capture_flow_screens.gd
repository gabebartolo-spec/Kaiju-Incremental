extends SceneTree
## Captures the settings screen and the globe through the real main scene and real input, the
## two flow screens no other script shoots (Unity's FlowStills takes them as `settings` and
## `globe`): the title's gear -> the settings over the title, a shot; Back; Continue -> slot 1 ->
## the globe, a shot. Each is taken SETTLE frames after it shows, as FlowStills does. Local GPU,
## off-screen no_focus override.cfg, 1080p (D-339):
##   godot --path . --resolution 1920x1080 --windowed \
##     --script tools/capture/capture_flow_screens.gd -- --out=<dir>

const GuiInput := preload("res://tests/lib/gui_input.gd")
const Kit := preload("res://tools/capture/capture_kit.gd")
const MAIN_SCENE := "res://scenes/main.tscn"
## Frames a screen is on show before its shot (FlowStills.SETTLE, capture_screens.gd).
const SETTLE := 20

var _out := "user://flow_screens"
var _main: Node


func _initialize() -> void:
	if not NativeGuard.ok(self):
		return
	_out = str(Kit.args({"out": _out})["out"])
	DirAccess.make_dir_recursive_absolute(_out)
	_run.call_deferred()


func _run() -> void:
	await process_frame
	if not Kit.window_ok():
		quit(1)
		return
	SaveFile.wipe()
	SaveFile.save_game(SaveFile.new_save("reptilian"), 1)
	_main = (load(MAIN_SCENE) as PackedScene).instantiate()
	root.add_child(_main)
	await Kit.frames(self, SETTLE)
	await GuiInput.click(self, _screen().find_child("Gear", true, false) as Control)
	await Kit.frames(self, SETTLE)
	var settings := GuiInput.find_script(_screen(), SettingsMenu) as SettingsMenu
	if settings == null:
		_fail("the gear did not open the settings")
		return
	print("still %s" % Kit.still(self, _out, "settings"))
	settings.close()
	await Kit.frames(self, 2)
	await GuiInput.click(self, GuiInput.button(_screen(), "CONTINUE"))
	await Kit.frames(self, 2)
	await GuiInput.click(self, GuiInput.button(_screen(), "SLOT 1"))
	await Kit.frames(self, SETTLE)
	if not _screen() is GlobeView:
		_fail("Continue did not open the globe")
		return
	print("still %s" % Kit.still(self, _out, "globe"))
	SaveFile.wipe()
	quit(0)


func _screen() -> Node:
	return _main.call("screen")


func _fail(why: String) -> void:
	printerr("capture_flow_screens: " + why)
	SaveFile.wipe()
	quit(1)
