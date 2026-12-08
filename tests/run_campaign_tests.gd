extends "res://tests/lib/runner.gd"
## Campaign suite (Overworld plan row F3, D-418..D-422): the seven continents load through Content
## in the globe's sequence with the ruled names and stages; each conquest offers three bonuses and
## the capital, last, none; the six conquests' Threat shares leave room for mission noise; every
## id is a key the save's campaign can hold. Plan row F4: a picked bonus reaches combat through
## the upgrade path (UpgradeTree), on vs off, with no combat code of its own. Plan row G3: which
## continents are locked, available and conquered follows D-420 and D-422 (Campaign). D-454 / D-435:
## exactly Ostia Minor, Carthago and Thule are real cities, with the ruled layouts and four
## landmark spots. The hologram globe's checks (rows G1..G4) live in run_globe_tests.gd. Seeded,
## no clock.
##   godot --headless --path . --script tests/run_campaign_tests.gd

const ORDER := [
	"ostia_minor", "carthago", "thule", "silvania", "mons_ferrata", "neptunia", "aurelia"
]
const NAMES := [
	"Ostia Minor", "Carthago", "Thule", "Silvania", "Mons Ferrata", "Neptunia", "Aurelia"
]
const STAGES := [0, 1, 1, 2, 2, 2, 2]  # D-419: young, Behemoth x2, Colossus x3 and the capital
## D-422: conquests and noise cap below 100; only the sixth conquest opens Aurelia.
const THREAT_CAP := 99.0
## D-435's words: a circular harbour (kind cothon), one canal south, 14 m wide, to the map's edge;
## Thule a fjord through ice. The test pins what the decision text says, not a second guess.
const D435_HARBOUR := "cothon"
const D435_CANALS := ["s"]
const D435_CANAL_WIDTH := 14
const D435_FJORD := "fjord"
const SPECIES := "reptilian"
const ATTACK := "bonus_ostia_minor_1"  # the test bonus: stomp_damage +15%


func suite_name() -> String:
	return "Campaign"


func run_checks() -> void:
	await _t("_check_seven_in_order")
	await _t("_check_stages")
	await _t("_check_bonuses_and_capital")
	await _t("_check_threat_shares")
	await _t("_check_real_cities")
	await _t("_check_layouts")
	await _t("_check_save_keys")
	await _t("_check_bonus_scales_stats")
	await _t("_check_bonus_in_combat")
	await _t("_check_states")
	await _t("_check_conquer")
	await _t("_check_titan_unlocks")
	await _t("_check_unlocks_survive_new_kaiju")
	await _t("_check_stage_words")
	await _t("_check_capital_win")


func _check_seven_in_order() -> void:
	var rows := Content.continents()
	var ids: Array = rows.map(func(c: Dictionary) -> String: return str(c["id"]))
	var names: Array = rows.map(func(c: Dictionary) -> String: return str(c["name"]))
	check(rows.size() == 7, "Content loads all 7 continents (got %d)" % rows.size())
	check(ids == ORDER, "they come in the globe's sequence, Ostia Minor first (D-420): %s" % [ids])
	check(names == NAMES, "with the ruled names (D-418): %s" % [names])
	check(
		str(Content.continent("thule").get("name", "")) == "Thule", "continent(id) finds one by id"
	)
	check(Content.continent("atlantis").is_empty(), "an unknown id gives {}")


func _check_real_cities() -> void:
	var real: Array = []
	for c: Dictionary in Content.continents():
		if Campaign.real_city(c):
			real.append(str(c["id"]))
	check(
		real == ["ostia_minor", "carthago", "thule"],
		"exactly Ostia Minor, Carthago and Thule are real cities (D-454): %s" % [real]
	)


## D-435 rules Carthago's harbour (one canal, south, 14 m wide, to the map's edge) and Thule's
## fjord; D-436 keeps every landmark spot standing, the same four as the default plan's.
func _check_layouts() -> void:
	var carthago: Dictionary = Content.continent("carthago")["tuning"]["city"]
	var layout: Dictionary = carthago["layout"]
	var kind: String = layout["kind"]
	var canals: Array = layout["canals"]
	var width: int = layout["canal_width"]
	check(kind == D435_HARBOUR, "Carthago's harbour is a cothon (D-435)")
	check(canals == D435_CANALS, "with one canal, south (D-435): %s" % [canals])
	check(width == D435_CANAL_WIDTH, "%d m wide (D-435): %d" % [D435_CANAL_WIDTH, width])
	var thule: Dictionary = Content.continent("thule")["tuning"]["city"]
	var thule_kind: String = thule["layout"]["kind"]
	check(thule_kind == D435_FJORD, "Thule's water is a fjord (D-435)")
	check(
		not Content.continent("ostia_minor").has("tuning"),
		"Ostia Minor keeps today's beach, bay and river"
	)
	var default_spots: Dictionary = Content.tuning()["city"]["landmark_spots"]
	var want := _spot_keys(default_spots)
	for cid: String in ["carthago", "thule"]:
		var spots: Dictionary = Content.continent(cid)["tuning"]["city"]["landmark_spots"]
		var keys := _spot_keys(spots)
		check(
			keys == want,
			"%s has the default plan's landmark spots %s (D-436): %s" % [cid, want, keys]
		)


## The spot names of a landmark_spots table, sorted (notes skipped).
func _spot_keys(spots: Dictionary) -> Array:
	var keys: Array = []
	for k: String in spots:
		if not k.begins_with("_"):
			keys.append(k)
	keys.sort()
	return keys


func _check_stages() -> void:
	var stages: Array[int] = []
	for c: Dictionary in Content.continents():
		var stage: int = c["stage"]
		stages.append(stage)
	var growth: Dictionary = Content.tuning()["growth"]
	var ruled: Array = growth["stages"]
	check(stages == STAGES, "each city plays at its ruled growth stage (D-419): %s" % [stages])
	check(
		stages.all(func(s: int) -> bool: return s >= 0 and s < ruled.size()), "every stage exists"
	)


func _check_bonuses_and_capital() -> void:
	var seen := {}
	var capitals: Array[String] = []
	for c: Dictionary in Content.continents():
		var capital: bool = c["capital"]
		var picks: Array = c["bonuses"]
		check(
			picks.size() == (0 if capital else 3),
			"%s offers %d bonuses (D-421)" % [c["id"], picks.size()]
		)
		for pick: Dictionary in picks:
			var b := str(pick["id"])
			check(not seen.has(b), "bonus id %s is offered once" % b)
			check(Content.bonus(b) == pick, "Content.bonus finds %s" % b)
			seen[b] = true
		if capital:
			capitals.append(str(c["id"]))
	check(capitals == ["aurelia"], "Aurelia is the one capital (D-422): %s" % [capitals])
	var last: Dictionary = Content.continents().back()
	var last_capital: bool = last["capital"]
	check(last_capital, "the capital is last")


func _check_threat_shares() -> void:
	var total := 0.0
	for c: Dictionary in Content.continents():
		var capital: bool = c["capital"]
		var share: float = c["threat"]
		if not capital:
			total += share
	check(
		is_equal_approx(total, 80.0),
		"the six conquests add 80 Threat, noise the rest (got %s)" % total
	)
	check(total < THREAT_CAP, "conquests alone stay under the %s cap (D-422)" % THREAT_CAP)


func _check_save_keys() -> void:
	var conquered: Array = []
	var bonuses := {}
	for c: Dictionary in Content.continents():
		var capital: bool = c["capital"]
		var picks: Array = c["bonuses"]
		conquered.append(c["id"])
		if not capital:
			var first: Dictionary = picks[0]
			bonuses[c["id"]] = first["id"]
	var save := SaveFile.campaign()
	save["conquered"] = conquered
	save["bonuses"] = bonuses
	var back: Variant = JSON.parse_string(JSON.stringify(save))
	check(back is Dictionary, "a campaign holding every continent writes as JSON")
	var read: Dictionary = back
	var read_bonuses: Dictionary = read["bonuses"]
	var read_conquered: Array = read["conquered"]
	check(read_conquered == ORDER, "every id round-trips as a save's conquered key")
	check(read_bonuses == bonuses, "each conquest's pick round-trips by its id")


## The stats a run starts with, for a tree with these levels and these picks (continent -> bonus).
func _stats(levels: Dictionary, picked: Dictionary) -> Dictionary:
	var tree := UpgradeTree.new(Content.upgrades(), levels, SPECIES, picked)
	return UpgradeTree.run_stats(Content.section("kaiju"), Content.species_def(SPECIES), tree)


func _check_bonus_scales_stats() -> void:
	var off := _stats({}, {})
	var on := _stats({}, {"ostia_minor": ATTACK})
	var off_hit: float = off["stomp_damage"]
	var on_hit: float = on["stomp_damage"]
	check(
		is_equal_approx(on_hit, off_hit * 1.15),
		"the attack bonus makes the stomp 15%% stronger (%.3f -> %.3f)" % [off_hit, on_hit]
	)
	var off_hp: float = off["hp"]
	var on_hp: float = on["hp"]
	check(is_equal_approx(on_hp, off_hp), "it leaves every other stat alone")
	var bought := {"evolve1": 1}  # +4 stomp_damage for every species
	var up_off := _stats(bought, {})
	var up_on := _stats(bought, {"ostia_minor": ATTACK})
	var up_off_hit: float = up_off["stomp_damage"]
	var up_on_hit: float = up_on["stomp_damage"]
	check(
		up_off_hit != off_hit and is_equal_approx(up_on_hit, up_off_hit * 1.15),
		"it scales the stat after the upgrades bought (%.3f -> %.3f)" % [up_off_hit, up_on_hit]
	)
	var unknown := _stats({}, {"ostia_minor": "no_such_bonus"})
	var unknown_hit: float = unknown["stomp_damage"]
	check(is_equal_approx(unknown_hit, off_hit), "a pick no continent offers changes nothing")


## One stomp through the sim's own strike path (Strikes.stomp, as RampageStomp lands it) on a
## tank under the foot, the save's bonus picked and not: the bonus stomp takes 15% more hp off it.
## A tank is thrown by exactly the blow (buildings carve against material thresholds, so their
## loss is not proportional to it). No combat code changed.
func _check_bonus_in_combat() -> void:
	var off := _stomp_once({})
	var on := _stomp_once({"ostia_minor": ATTACK})
	check(
		off > 0.0 and is_equal_approx(on, off * 1.15),
		"a stomp in the sim does 15%% more with the attack bonus (%.2f -> %.2f blow)" % [off, on]
	)


func _stomp_once(picked: Dictionary) -> float:
	var empty: Array[Dictionary] = []
	var sim := RampageSim.new(_stats({}, picked), Content.tuning(), empty, Seeds.make("army", 0))
	var tank := RampageSim.Tank.new()
	tank.cooldown = 1000.0
	sim.tanks.append(tank)
	sim.strikes.stomp(tank.pos, 0.0)
	var lost := tank.last_blow
	sim.dispose()
	return lost


## D-420: Ostia Minor alone, then the two lowest unconquered in sequence; D-422: the capital once
## the other six have fallen. Each case: the conquered ids, then the ids that must be available.
func _check_states() -> void:
	var cases := [
		[[], ["ostia_minor"]],
		[["ostia_minor"], ["carthago", "thule"]],
		[["ostia_minor", "carthago"], ["thule", "silvania"]],
		[["ostia_minor", "thule"], ["carthago", "silvania"]],
		[["ostia_minor", "thule", "silvania", "neptunia"], ["carthago", "mons_ferrata"]],
		[ORDER.slice(0, 5), ["neptunia"]],
		[ORDER.slice(0, 6), ["aurelia"]],
		[ORDER, []],
	]
	for c: Array in cases:
		var conquered: Array = c[0]
		var open: Array = c[1]
		var states := Campaign.states(Content.continents(), conquered)
		var wrong: Array[String] = []
		for id: String in ORDER:
			var want := Campaign.State.LOCKED
			if conquered.has(id):
				want = Campaign.State.CONQUERED
			elif open.has(id):
				want = Campaign.State.AVAILABLE
			if states.get(id, -1) != want:
				wrong.append(id)
		check(
			wrong.is_empty(), "after %s the globe offers %s (wrong: %s)" % [conquered, open, wrong]
		)


## Plan row G5: a won mission adds the continent to conquered, keeps the one bonus picked (D-421)
## and raises Threat by its share; the save passed in is untouched and a second win of the same
## continent changes nothing. The last conquest before the capital sets Threat to 100 (D-422).
func _check_conquer() -> void:
	var fresh := SaveFile.campaign()
	var ostia := Content.continent("ostia_minor")
	var won := Campaign.conquer(fresh, ostia, "bonus_ostia_minor_2")
	var threat: float = won["threat"]
	var ids: Array = won["conquered"]
	var kept: Dictionary = won["bonuses"]
	check(ids == ["ostia_minor"], "Ostia Minor joins conquered: %s" % [ids])
	check(
		kept == {"ostia_minor": "bonus_ostia_minor_2"},
		"the one bonus kept is stored by continent (D-421): %s" % [kept]
	)
	check(is_equal_approx(threat, 10.0), "Threat rises by its share: %s" % threat)
	check(fresh == SaveFile.campaign(), "the save passed in is left as it was")
	check(
		Campaign.conquer(won, ostia, "bonus_ostia_minor_3") == won, "a second win changes nothing"
	)
	var save := fresh
	var threats: Array[float] = []
	for id: String in ORDER.slice(0, 6):
		save = Campaign.conquer(save, Content.continent(id), "")
		var t: float = save["threat"]
		threats.append(t)
	check(
		threats.slice(0, 5).all(func(t: float) -> bool: return t <= THREAT_CAP),
		"the first five conquests stay at or under the cap: %s" % [threats]
	)
	check(
		is_equal_approx(threats[5], 100.0), "the sixth sets Threat to 100 (D-422): %s" % [threats]
	)
	var conquered: Array = save["conquered"]
	var states := Campaign.states(Content.continents(), conquered)
	var aurelia: int = states["aurelia"]
	check(aurelia == Campaign.State.AVAILABLE, "and Aurelia opens")


## Plan row G5: each stage is named in game words for the mission panel.
func _check_stage_words() -> void:
	var words: Array[String] = []
	for stage in 3:
		words.append(Content.stage_word(stage))
	check(words == ["Young croc", "Behemoth", "Colossus"], "stages in game words: %s" % [words])
	check(Content.stage_word(3) == "", "an unknown stage has no word")
	var shown: Array[String] = []
	for pick: Dictionary in Content.continent("ostia_minor")["bonuses"]:
		shown.append(MissionPanel.bonus_text(pick, root))
	var want: Array[String] = ["Stomps hit 15% harder", "10% more health", "Moves 10% faster"]
	check(shown == want, "bonuses read with the number inside (D-432): %s" % [shown])
	for def: Dictionary in Content.continents():
		for pick: Dictionary in def.get("bonuses", []):
			var scale: Dictionary = pick["scale"]
			for stat: String in scale:
				check(Content.bonus_line(stat) != "", "%s has a bonus line" % stat)


## D-423: the Komodo joins titans_unlocked after the first conquest and the serpent after the
## second, whichever continents those were; the croc is never added (it starts unlocked).
func _check_titan_unlocks() -> void:
	var key := str(Content.section("creation")["save_key"])
	var save := SaveFile.campaign()
	var none: Array = save.get(key, [])
	check(none.is_empty(), "a fresh campaign unlocks none")
	save = Campaign.conquer(save, Content.continent("ostia_minor"), "")
	var one: Array = save[key]
	check(one == ["komodo"], "the first conquest unlocks the Komodo: %s" % [one])
	save = Campaign.conquer(save, Content.continent("thule"), "")
	var two: Array = save[key]
	check(two == ["komodo", "serpent"], "the second, Thule first, unlocks the serpent: %s" % [two])
	save = Campaign.conquer(save, Content.continent("carthago"), "")
	var three: Array = save[key]
	check(three == ["komodo", "serpent"], "a third adds nothing: %s" % [three])


## D-466: a New Kaiju on a slot keeps the titans that slot already unlocked.
func _check_unlocks_survive_new_kaiju() -> void:
	var key := str(Content.section("creation")["save_key"])
	var old := Campaign.conquer(SaveFile.campaign(), Content.continent("ostia_minor"), "")
	var fresh := Campaign.carry_unlocks(old, SaveFile.new_save("reptilian", 1))
	var kept: Array = fresh.get(key, [])
	check(kept == ["komodo"], "a New Kaiju keeps the Komodo: %s" % [kept])
	# D-145 (director 2026-12-03): a demo save's unlocks stay out of the full game, and only there.
	old["demo"] = true
	var cfg := Content.section("demo")
	var was: Variant = cfg["enabled"]
	cfg["enabled"] = true
	var in_demo: Array = Campaign.carry_unlocks(old, SaveFile.new_save("reptilian", 1)).get(key, [])
	cfg["enabled"] = false
	var in_full: Array = Campaign.carry_unlocks(old, SaveFile.new_save("reptilian", 1)).get(key, [])
	cfg["enabled"] = was
	check(in_demo == ["komodo"], "the demo build keeps a demo save's Komodo: %s" % [in_demo])
	check(in_full.is_empty(), "a full build keeps nothing from a demo save: %s" % [in_full])


## Bug bash 2026-11-05: the capital offers no bonuses (D-422), so WIN used to clear the screen and
## leave no button at all, with the globe's input off. WIN on a bonus-less row now ends it won.
func _check_capital_win() -> void:
	var mission := StubMission.new()
	root.add_child(mission)
	var got: Array = []
	mission.won.connect(func(i: String, b: String) -> void: got.append([i, b]))
	var capital: Dictionary = {}
	for def: Dictionary in Content.continents():
		var offered: Array = def["bonuses"]
		if offered.is_empty():
			capital = def
	check(not capital.is_empty(), "a continent with no bonuses (the capital) exists")
	mission.start(capital)
	mission.buttons()[0].pressed.emit()  # WIN
	check(got == [[str(capital["id"]), ""]], "WIN on the capital conquers it: %s" % [got])
	mission.queue_free()
	await process_frame
