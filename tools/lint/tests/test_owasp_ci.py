"""Intake pins for the OWASP Top 10:2025 review (intake:testing-owasp) of the CI files and the code's attack surface.

Read-only checks on tracked files: CI token permissions and untrusted expressions (A02), the gitleaks download hash
(A03), deserializers that rebuild objects (A08) and where the code may reach a network (A01, server-side request).
F-026 (supply chain, docs/intake-findings.md) has a test for how CI is today and an expected-fail test for the
intended state; each expected-fail turns into an unexpected success, so a red run, once F-026 is fixed.
tools/capture is never read.
"""

import re
import subprocess
import unittest

import helpers

REPO = helpers.REPO
WORKFLOWS = ".github/workflows"
ACTIONS = ".github/actions"
CAPTURE = "tools/capture/"
SHA_PIN = re.compile(r"@[0-9a-f]{40}\b")
EXPRESSION = re.compile(r"\$\{\{\s*([^}]*?)\s*\}\}")
# The only expressions run scripts may hold inline: neither carries text an outsider writes.
SAFE_INLINE = {"github.event_name", "github.event.pull_request.number"}
UNTRUSTED = ("github.event.", "github.head_ref", "inputs.")
EXACT_PIN = re.compile(r"^[A-Za-z0-9_.\-\[\]]+==\d+(\.\d+)+$")
LOCKFILES = re.compile(r"(^|/)(requirements[^/]*\.txt|poetry\.lock|Pipfile\.lock|pylock[^/]*\.toml|uv\.lock)$")
UNSAFE_CS = re.compile(
    r"BinaryFormatter|SoapFormatter|NetDataContractSerializer|LosFormatter|ObjectStateFormatter|TypeNameHandling"
    r"|JavaScriptSerializer|XmlSerializer|XmlDocument|XmlReader|DataContractSerializer"
)
UNSAFE_GD = re.compile(r"get_var\(\s*true|bytes_to_var_with_objects|str_to_var|allow_objects\s*=\s*true")
NETWORK_CS = re.compile(
    r"UnityWebRequest|HttpClient|WebClient|WebRequest\.Create|TcpClient|UdpClient|\bSocket\b|new WWW\(|System\.Net\."
)
NETWORK_GD = re.compile(r"HTTPRequest|HTTPClient|StreamPeerTCP|PacketPeerUDP|WebSocketPeer|TCPServer|UDPServer")
AUDIO_CLIPS = "unity/Assets/Scripts/Game/Audio/AudioClips.cs"


def tracked(*specs):
    """Tracked paths matching the git pathspecs, the capture tools excluded."""
    out = subprocess.run(
        ["git", "ls-files", "--", *specs], cwd=REPO, capture_output=True, text=True, check=True, timeout=60
    ).stdout
    return [line for line in out.splitlines() if line and not line.startswith(CAPTURE)]


def text(rel):
    return (REPO / rel).read_text(encoding="utf-8")


def ci_files():
    return tracked(f"{WORKFLOWS}/*.yml", f"{ACTIONS}/*.yml")


def run_scripts(rel):
    """(line number, script text) for every run: step in a CI file, block scalars included."""
    lines = text(rel).splitlines()
    scripts = []
    i = 0
    while i < len(lines):
        match = re.match(r"^(\s*)(?:-\s+)?run:\s*(.*)$", lines[i])
        if not match:
            i += 1
            continue
        indent, rest = len(match.group(1)), match.group(2)
        start = i + 1
        body = [] if rest.strip() in ("|", ">", "|-", ">-") else [rest]
        i += 1
        while i < len(lines) and (not lines[i].strip() or len(lines[i]) - len(lines[i].lstrip()) > indent):
            body.append(lines[i])
            i += 1
        scripts.append((start, "\n".join(body)))
    return scripts


def pip_requirements():
    """(file:line, requirement) for every package a CI pip install names."""
    found = []
    for rel in ci_files():
        for number, line in enumerate(text(rel).splitlines(), 1):
            match = re.search(r"pip install (.*)$", line)
            if not match:
                continue
            for word in re.findall(r'"[^"]+"|\S+', match.group(1)):
                word = word.strip('"')
                if not word.startswith("-"):
                    found.append((f"{rel}:{number}", word))
    return found


def third_party_uses():
    """(file, action ref) for every uses: that is not a local ./ action."""
    found = []
    for rel in ci_files():
        for match in re.finditer(r"uses:\s*([^\s#]+)", text(rel)):
            if not match.group(1).startswith("./"):
                found.append((rel, match.group(1)))
    return found


def godot_download_step():
    return text(f"{ACTIONS}/setup-godot/action.yml")


class CiTokenAndInjection(unittest.TestCase):
    """A02 security misconfiguration and A05 injection in CI: least-privilege tokens, no untrusted text in shells."""

    def test_every_workflow_declares_read_only_permissions(self):
        workflows = tracked(f"{WORKFLOWS}/*.yml")
        self.assertTrue(workflows)
        for rel in workflows:
            body = text(rel)
            self.assertRegex(body, r"(?m)^permissions:\s*$", rel)
            self.assertNotRegex(body, r"(?m)^\s*[a-z-]+:\s*write\b|write-all", rel)

    def test_no_workflow_runs_on_privileged_fork_triggers(self):
        for rel in tracked(f"{WORKFLOWS}/*.yml"):
            self.assertNotRegex(text(rel), r"\bpull_request_target\b|\bworkflow_run\b", rel)

    def test_no_ci_file_reads_repository_secrets(self):
        for rel in ci_files():
            self.assertNotIn("secrets.", text(rel), rel)

    def test_run_scripts_hold_no_untrusted_inline_expression(self):
        found = []
        for rel in ci_files():
            for start, script in run_scripts(rel):
                for expr in EXPRESSION.findall(script):
                    if expr not in SAFE_INLINE and expr.startswith(UNTRUSTED):
                        found.append(f"{rel}:{start}: {expr}")
        self.assertEqual(found, [])

    def test_run_script_parser_sees_the_known_inline_expressions(self):
        # Guards the check above against a parser that finds no scripts at all.
        seen = {expr for rel in ci_files() for _, script in run_scripts(rel) for expr in EXPRESSION.findall(script)}
        self.assertIn("github.event_name", seen)


class SupplyChain(unittest.TestCase):
    """A03 software supply chain failures."""

    def test_gitleaks_download_is_checked_against_a_pinned_sha256(self):
        body = text(f"{WORKFLOWS}/lint.yml")
        self.assertRegex(body, r"GITLEAKS_SHA256:\s*[0-9a-f]{64}\b")
        self.assertRegex(body, r"GITLEAKS_SHA256\}?\s+\S+\"?\s*\|\s*sha256sum -c")

    def test_F026_third_party_actions_pinned_by_tag_current(self):
        uses = third_party_uses()
        self.assertTrue(uses)
        self.assertTrue(all(re.search(r"@v\d+$", ref) for _, ref in uses), uses)

    @unittest.expectedFailure
    def test_F026_third_party_actions_pinned_by_commit_sha_intended(self):
        loose = [f"{rel}: {ref}" for rel, ref in third_party_uses() if not SHA_PIN.search(ref)]
        self.assertEqual(loose, [])

    def test_F026_godot_download_has_no_checksum_current(self):
        body = godot_download_step()
        self.assertIn("godot.zip", body)
        self.assertNotRegex(body, r"sha256sum|sha512sum|shasum|Get-FileHash")

    @unittest.expectedFailure
    def test_F026_godot_download_checked_against_a_pinned_hash_intended(self):
        self.assertRegex(godot_download_step(), r"sha(256|512)sum -c")

    def test_F026_pip_installs_not_exact_pinned_and_no_lockfile_current(self):
        reqs = pip_requirements()
        self.assertTrue(reqs)
        self.assertTrue(any(not EXACT_PIN.match(req) for _, req in reqs), reqs)
        self.assertEqual([rel for rel in tracked() if LOCKFILES.search(rel)], [])

    @unittest.expectedFailure
    def test_F026_every_pip_install_exact_pinned_intended(self):
        loose = [f"{where}: {req}" for where, req in pip_requirements() if not EXACT_PIN.match(req)]
        self.assertEqual(loose, [])


class Deserialization(unittest.TestCase):
    """A08 software or data integrity failures: no deserializer that rebuilds objects from player files."""

    def test_unity_scripts_use_no_object_rebuilding_deserializer(self):
        files = tracked("unity/Assets/Scripts/*.cs")
        self.assertTrue(files)
        found = [rel for rel in files if UNSAFE_CS.search(text(rel))]
        self.assertEqual(found, [])

    def test_godot_scripts_decode_no_objects_from_data(self):
        files = tracked("*.gd")
        self.assertTrue(files)
        found = [rel for rel in files if UNSAFE_GD.search(text(rel))]
        self.assertEqual(found, [])


class NetworkReach(unittest.TestCase):
    """A01 broken access control (server-side request forgery): the game reaches no network."""

    def test_unity_network_api_only_loads_bundled_audio_files(self):
        found = [rel for rel in tracked("unity/Assets/Scripts/*.cs") if NETWORK_CS.search(text(rel))]
        self.assertEqual(found, [AUDIO_CLIPS])
        self.assertIn("new Uri(PathOf(", text(AUDIO_CLIPS))

    def test_godot_scripts_open_no_network_connection(self):
        found = [rel for rel in tracked("*.gd") if NETWORK_GD.search(text(rel))]
        self.assertEqual(found, [])


if __name__ == "__main__":
    unittest.main()
