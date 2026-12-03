extends RefCounted
## The sim suite's demo-end checks (D-145, D-152, D-156, D-487): the final upgrade ends the demo,
## the thanks screen's totals against the sim's counters at a pinned seed, and the demo save marker.
## Seeded by design: every run takes Seeds.make("army"/"city", 0).

var _check: Callable
var _make: Callable
var _autoplay: Callable


## check: the runner's check; make(species, levels, run_index, tuning) -> RampageSim;
## autoplay(sim) -> result (the sim suite's scripted player).
func _init(p_check: Callable, make: Callable, autoplay: Callable) -> void:
	_check = p_check
	_make = make
	_autoplay = autoplay


func run() -> void:
	_check_complete()
	_check_totals()
	_check_save()


## The demo ends on the final upgrade: every node of the tree owned, read from the data.
func _check_complete() -> void:
	var levels: Dictionary = {}
	var defs: Array = Content.upgrades()
	for def: Dictionary in defs:
		if not def.has("species") or def["species"] == "reptilian":
			levels[str(def["id"])] = Num.i(def["max_level"])
	var full := UpgradeTree.new(defs, levels, "reptilian")
	_check.call(Demo.complete(full), "a tree with every node owned completes the demo")
	var short := levels.duplicate()
	var last := str(defs[defs.size() - 1]["id"])
	for def: Dictionary in defs:
		if not (def.has("species") and def["species"] != "reptilian"):
			last = str(def["id"])
	short[last] = Num.i(short[last]) - 1
	_check.call(
		not Demo.complete(UpgradeTree.new(defs, short, "reptilian")),
		"one level short does not (%s)" % last
	)
	var demo := Content.section("demo")
	demo["enabled"] = false
	_check.call(not Demo.complete(full), "with the demo off nothing ends it")
	demo["enabled"] = true


## The totals are the sim's counters, summed (Demo.add), at a pinned seed.
func _check_totals() -> void:
	var sim: RampageSim = _make.call("reptilian", {"claws": 3, "hide": 2}, 0, {})
	var result: Dictionary = _autoplay.call(sim)
	result = result.merged({"civilians": 7, "fled": 3})
	var totals := Demo.add({}, result)
	# Recounted from the chunk mirror (the sim's ruin rule: a building is gone once each chunk is at
	# most half its cells), apart from the fine grids; the seed leaves stubs, so the two differ.
	var gone := 0
	var fine_empty := 0
	for i: int in sim.buildings.size():
		var b := sim.buildings[i]
		var f := sim.carving.frame(i)
		if b.in_arena and b.frame.alive_count == 0:
			gone += 1
			if f != null and f.alive_count == 0:
				fine_empty += 1
	var military := (
		sim.tanks_destroyed
		+ sim.air.destroyed
		+ sim.army_units.rooftops_destroyed
		+ sim.army_units.taskforce.kills
	)
	_check.call(
		Num.i(totals["biomass"]) == Num.i(floor(sim.rubble)) and Num.i(totals["biomass"]) > 0,
		"biomass earned is the sim's rubble: %s vs %d" % [totals["biomass"], floor(sim.rubble)]
	)
	_check.call(
		Num.i(totals["military"]) == military,
		(
			"military destroyed is tanks + helicopters + rooftop squads + Taskforce agents (%d)"
			% military
		)
	)
	(
		_check
		. call(
			Num.i(totals["buildings"]) == gone and gone > fine_empty and fine_empty > 0,
			(
				"buildings destroyed are the ruined ones by the sim's rule (%d), not the no-cell-left ones (%d)"
				% [gone, fine_empty]
			)
		)
	)
	_check.call(
		Num.i(totals["seconds"]) == floori(sim.elapsed) and sim.elapsed > 1.0,
		"time played is the sim's elapsed seconds (%.1f)" % sim.elapsed
	)
	_check.call(
		Num.i(totals["eaten"]) == 7 and Num.i(totals["fled"]) == 3,
		"people eaten and fled are the view's counts"
	)
	var fixed := Demo.add({}, {"tanks": 2, "helis": 3, "rooftops": 4, "agents": 5})
	_check.call(
		Num.i(fixed["military"]) == 14, "every unit type counts as military destroyed: %s" % [fixed]
	)
	var twice := Demo.add(totals, result)
	_check.call(
		Num.i(twice["military"]) == 2 * military and Demo.rows(twice).size() == 6,
		"a second rampage adds to the totals; the screen has six rows"
	)


## A save that began in the demo never continues in the full game; v2 saves migrate.
func _check_save() -> void:
	var demo := Content.section("demo")
	var save := SaveFile.new_save("reptilian")
	save["demo"] = true
	_check.call(Demo.continues(save), "a demo save continues in the demo")
	demo["enabled"] = false
	_check.call(not Demo.continues(save), "a demo save does not continue in the full game")
	save["demo"] = false
	_check.call(Demo.continues(save), "a full-game save continues in the full game")
	demo["enabled"] = true
	var old := SaveFile.migrate({"version": 2, "species": "reptilian"})
	_check.call(
		(
			old["demo"] == false
			and old["demo_done"] == false
			and old["totals"] == {}
			and old["version"] == SaveFile.VERSION
		),
		"a v2 save migrates with the demo keys defaulted: %s" % [old]
	)
