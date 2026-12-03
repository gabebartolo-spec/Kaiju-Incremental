#!/usr/bin/env bash
# tools/intake/test.sh <unit|integration|e2e|all>: the intake's test layers (intake:testing-setup), built on the
# project's own runners; the stand-in for test:unit, test:integration, test:e2e and test:all (there is no package
# manifest). Every step has its own time limit and writes its full log to the scratch folder printed first.
#
#   unit         unity/SimTests with SIM_NATIVE=off (the C# alone, the intake guard and smoke checks first);
#                the Python tool tests; the guard self-test of this script; one headless Godot sim suite
#                (the reference, through tools/run_tests.sh; BLOCKED without GODOT)
#   integration  unity\native\build.bat; unity/SimTests with SIM_NATIVE=on (the DLL, the real file system,
#                Godot's golden replays); the slice bake into the git-ignored StreamingAssets/slice/; the C++ core
#                replaying its digests (tools/unity/check_core.py)
#   e2e          the Unity player's -flow-smoke: always BLOCKED here (no build, no unity/Library, and it opens a
#                window, which only bash C:/kt/gpu_slot.sh may do); the Godot reference's headless demo smoke
#                (tools/lint/log_smoke.sh ONLY=demo; BLOCKED without GODOT)
#
# Environment: GODOT (the Godot console binary), MIN_FREE_MB (default 2048 here), INTAKE_LOGS (default: a new temp
# folder), GODOT_SUITE (default campaign). Exit 1 when any step failed. A BLOCKED step is never a pass: the last
# line counts it apart, and exit 0 with blocked steps is not a green suite.
set -u
cd "$(dirname "${BASH_SOURCE[0]}")/../.." || exit 1

LAYER="${1:-all}"
LOGS="${INTAKE_LOGS:-$(mktemp -d)}"
mkdir -p "$LOGS/simlog"
GODOT_SUITE="${GODOT_SUITE:-campaign}"
export MIN_FREE_MB="${MIN_FREE_MB:-2048}"
REAL_APPDATA="${APPDATA:-}"
passed=0 failed=0 blocked=0
echo "intake test.sh: layer $LAYER, logs in $LOGS"

# step <name> <seconds> <command...>: runs it with a time limit, its output to $LOGS/<name>.log.
step() {
	local name="$1" limit="$2"
	shift 2
	# Through a child bash, so a step may be one of this script's functions (exported below).
	timeout "$limit" bash -c '"$@"' _ "$@" > "$LOGS/$name.log" 2>&1
	local rc=$?
	if [ "$rc" = 0 ]; then
		passed=$((passed + 1))
		echo "PASS    $name"
	else
		failed=$((failed + 1))
		echo "FAIL    $name (exit $rc$([ "$rc" = 124 ] && echo ', timed out'); log $LOGS/$name.log)"
	fi
	grep -E "^intake: |^[0-9]+ ticks differ|^[0-9]+ checks, " "$LOGS/$name.log" | sed 's/^/        /'
}

block() {  # <name> <reason>
	blocked=$((blocked + 1))
	echo "BLOCKED $1: $2"
}

# The Godot half of the safety guard: a run's APPDATA must be a folder under this run's scratch, never empty and
# never the user's own. Fails closed. run_tests.sh and log_smoke.sh then give each engine start its own folder.
godot_guard() {  # <appdata> <real appdata> <scratch root>
	[ -n "$1" ] || { echo "guard ABORT: APPDATA is empty"; return 1; }
	[ "$1" != "$2" ] || { echo "guard ABORT: APPDATA is the user's own ($2)"; return 1; }
	case "$1" in
		"$3"/*) return 0 ;;
		*) echo "guard ABORT: APPDATA $1 is outside the run's scratch $3"; return 1 ;;
	esac
}

# The guard's own smoke tests: one pass, one abort per case, each abort with its own reason.
guard_selftest() {
	local s="$LOGS"
	godot_guard "$s/appdata" "/real" "$s" || { echo "selftest: the local case did not pass"; return 1; }
	godot_guard "" "/real" "$s" | grep -q "is empty" || { echo "selftest: empty not refused"; return 1; }
	godot_guard "/real" "/real" "$s" | grep -q "the user's own" || { echo "selftest: the user's own not refused"; return 1; }
	godot_guard "/elsewhere/appdata" "/real" "$s" | grep -q "outside the run's scratch" || { echo "selftest: outside not refused"; return 1; }
	echo "guard selftest: 1 pass, 3 aborts as expected"
}

godot_ready() {
	[ -n "${GODOT:-}" ] && [ -x "$GODOT" ]
}

run_godot_suite() {
	godot_guard "$LOGS/appdata" "$REAL_APPDATA" "$LOGS" || return 1
	mkdir -p "$LOGS/appdata"
	APPDATA="$LOGS/appdata" LOG_DIR="$LOGS/godot_suite" SUITES_ONLY=1 VERBOSE=1 bash tools/run_tests.sh "$GODOT_SUITE"
}

run_demo_smoke() {
	godot_guard "$LOGS/appdata" "$REAL_APPDATA" "$LOGS" || return 1
	mkdir -p "$LOGS/appdata"
	APPDATA="$LOGS/appdata" ONLY=demo LOGS="$LOGS/log_smoke" bash tools/lint/log_smoke.sh
}

export -f godot_guard guard_selftest run_godot_suite run_demo_smoke
export LOGS REAL_APPDATA GODOT_SUITE

unit() {
	step simtests_off 1500 env SIM_NATIVE=off SIM_LOG_TEXT="$LOGS/simlog" dotnet run --project unity/SimTests -c Release
	step python_tools 600 python -m unittest discover -s tools/lint/tests -p 'test_*.py'
	step guard_selftest 60 guard_selftest
	if godot_ready; then
		step "godot_suite_$GODOT_SUITE" 1800 run_godot_suite
	else
		block "godot_suite_$GODOT_SUITE" "GODOT is unset or not executable"
	fi
}

integration() {
	step native_build 600 cmd //c 'unity\native\build.bat'
	step simtests_on 1500 env SIM_NATIVE=on SIM_LOG_TEXT="$LOGS/simlog" dotnet run --project unity/SimTests -c Release
	step slice_bake 900 bash tools/unity/bake_slice.sh assets/kaiju/reptilian_adult
	step core_digests 600 python tools/unity/check_core.py
}

e2e() {
	block unity_flow_smoke "no unity/Build/KaijuRampage.exe, no unity/Library, and -flow-smoke opens a window (only bash C:/kt/gpu_slot.sh may start one); this script never launches the player"
	if godot_ready; then
		step godot_demo_smoke 1800 run_demo_smoke
	else
		block godot_demo_smoke "GODOT is unset or not executable"
	fi
}

case "$LAYER" in
	unit) unit ;;
	integration) integration ;;
	e2e) e2e ;;
	all) unit; integration; e2e ;;
	*) echo "usage: tools/intake/test.sh <unit|integration|e2e|all>"; exit 2 ;;
esac
echo "intake test.sh: $passed passed, $failed failed, $blocked blocked (layer $LAYER)"
[ "$failed" = 0 ]
