extends SceneTree
## The mission's WIN / LOSE screen and, after WIN, its bonus pick to PNG, as the Unity flow stills
## take them (U5 stills): a continent's city just played, so "The rampage is over" under its name
## (globe_missions.gd _back_to_globe). No input; WIN is pressed by the script.
##
##   godot --path . --resolution 1920x1080 --windowed \
##     --script tools/capture/capture_mission.gd -- --out=<dir> --won=<id> --lost=<id>
## `lost`: the continent of the WIN / LOSE still; `won`: the one whose WIN opens the bonus pick.

const Kit := preload("res://tools/capture/capture_kit.gd")
## capture_screens.gd SETTLE: frames a screen is on show before its shot.
const SETTLE := 20


func _initialize() -> void:
	if not NativeGuard.ok(self):
		return
	var a := Kit.args({"out": "user://mission", "won": "", "lost": ""})
	DirAccess.make_dir_recursive_absolute(str(a["out"]))
	if not Kit.window_ok():
		quit(1)
		return
	_run.call_deferred(str(a["out"]), str(a["lost"]), str(a["won"]))


func _run(out: String, lost: String, won: String) -> void:
	var mission := StubMission.new()
	root.add_child(mission)
	mission.start(Content.continent(lost), mission.tr("The rampage is over"))
	await Kit.frames(self, SETTLE)
	print("SCREEN %s" % Kit.still(self, out, "mission"))
	mission.start(Content.continent(won), mission.tr("The rampage is over"))
	await Kit.frames(self, 2)
	mission.buttons()[0].pressed.emit()  # WIN
	await Kit.frames(self, SETTLE)
	print("bonus pick buttons: %d" % mission.buttons().size())
	print("SCREEN %s" % Kit.still(self, out, "mission_bonus"))
	quit()
