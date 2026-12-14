import json
import os
from pathlib import Path
import sys
import tempfile
import tomllib
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from agent_setup import sync, clean


class Registration(unittest.TestCase):
    def setUp(self):
        base = tempfile.TemporaryDirectory()
        self.addCleanup(base.cleanup)
        self.root = Path(base.name)
        self.exe = self.root / "版本 5/app/GeoPreviewer.Mcp.exe"
        self.toml = self.root / "custom/config.toml"
        self.work = self.root / ".workbuddy/mcp.json"
        self.env = {"CODEX_HOME": str(self.toml.parent)}

    def run_setup(self, mode="sync", exe=None, only=None):
        return sync(mode, exe or self.exe, self.root, self.root / 'roaming', self.root / 'local', self.env, only)

    def test_empty_profile_and_explicit_setup(self):
        self.assertEqual({}, self.run_setup())
        self.assertEqual("registered", self.run_setup(only="workbuddy")["workbuddy"])
        self.assertEqual("current", self.run_setup("status")["workbuddy"])
        self.run_setup("remove")
        self.assertNotIn("geopreviewer", json.loads(self.work.read_bytes())["mcpServers"])

    def test_codex_move_upgrade_and_uninstall(self):
        self.toml.parent.mkdir()
        self.toml.write_bytes(b'# pref\r\n[mcp_servers.other]\r\ncommand="other"\r\n')
        self.run_setup()
        unchanged = self.toml.read_bytes()
        self.assertEqual("current", self.run_setup()["codex"])
        self.assertEqual(self.toml.read_bytes(), unchanged)
        exe = self.root / "new/app/GeoPreviewer.Mcp.exe"
        self.assertEqual("updated", self.run_setup(exe=exe)["codex"])
        self.run_setup("remove")
        self.assertEqual(tomllib.loads(self.toml.read_text(encoding="utf8"))["mcp_servers"]["geopreviewer"]["command"], exe.as_posix())
        self.run_setup("remove", exe=exe)
        self.assertEqual(tomllib.loads(self.toml.read_text(encoding="utf8")), {"mcp_servers": {"other": {"command": "other"}}})
        self.assertIn(b"# pref\r\n", self.toml.read_bytes())

    def test_legacy(self):
        self.toml.parent.mkdir()
        self.toml.write_text('[mcp_servers.geopreviewer]\ncommand="E:/a/artifacts/mcp/0.1/GeoPreviewer.Mcp.exe"\n'
                             'args=["--app-root","old"]\ntool_timeout_sec=88\n[other]\na=1\n')
        self.assertEqual("updated", self.run_setup()["codex"])
        config = tomllib.loads(self.toml.read_text(encoding="utf8"))
        self.assertEqual(config['other']['a'], 1)
        self.assertEqual(config['mcp_servers']['geopreviewer'], dict(command=self.exe.as_posix(), args=[], tool_timeout_sec=88))

    def test_jsonc(self):
        self.work.parent.mkdir()
        for i, obj in enumerate(['{}', '{"mcpServers":{}}', '{"mcpServers":{ /* c */ "other":{"url":"https://local/a,b","args":[1,2,]},},}', '{"test":"//"}']):
            self.work.write_bytes(b'\xef\xbb\xbf// header\r\n' + obj.encode())
            self.run_setup(only="workbuddy")
            self.assertEqual("current", self.run_setup("status")["workbuddy"])
            self.run_setup("remove")
            after = self.work.read_bytes()
            self.assertTrue(after.startswith(b'\xef\xbb\xbf// header\r\n'))
            actual = json.loads(clean(after.decode('utf-8-sig')))
            expected = json.loads(clean(obj))
            expected.setdefault('mcpServers', {})
            self.assertEqual(actual, expected)

    def test_changed_and_removed(self):
        self.run_setup(only='workbuddy')
        custom = '{"mcpServers":{"geopreviewer":{"command":"elsewhere"}}}'
        self.work.write_text(custom)
        self.assertEqual("preserved", self.run_setup()["workbuddy"])
        self.run_setup("remove")
        self.assertEqual(self.work.read_text(), custom)
        self.work.unlink()
        self.assertEqual("removed-by-user", self.run_setup()["workbuddy"])
        self.assertFalse(self.work.exists())

    def test_malformed_and_duplicate(self):
        self.work.parent.mkdir()
        for bad in ['{"mcpServers":{}, "mcpServers":{}}', '{', '{"mcpServers":1}', '[]']:
            self.work.write_text(bad)
            self.assertTrue(self.run_setup()['workbuddy'].startswith('skipped'))
            self.assertEqual(bad, self.work.read_text())

    def test_managed_uninstall_and_user_opt_out(self):
        self.run_setup(only="codex")
        self.assertEqual("current", self.run_setup("status")["codex"])
        self.toml.write_text(self.toml.read_text(encoding="utf8") + "enabled = false\n", encoding="utf8")
        saved = self.toml.read_bytes()
        self.assertEqual("disabled", self.run_setup("status")["codex"])
        self.assertEqual("preserved", self.run_setup()["codex"])
        self.run_setup("remove")
        self.assertEqual(saved, self.toml.read_bytes())

    def test_existing_manual_entry_retained(self):
        self.work.parent.mkdir()
        before = {"mcpServers": {"geopreviewer": {"command": self.exe.as_posix(), "args": []}}}
        self.work.write_text(json.dumps(before))
        self.assertEqual("current", self.run_setup()["workbuddy"])
        self.run_setup("remove")
        self.assertEqual(json.loads(self.work.read_bytes()), before)

    def test_dsh(self):
        patch = self.root / '.dsh/profiles/headless/cordis.patch.yml'
        patch.parent.mkdir(parents=True)
        for text in ["# default\n[]\n", "- id: unaffected\n  disabled: true\n"]:
            patch.write_text(text)
            self.assertEqual("registered", self.run_setup()['dsh-headless'])
            self.assertEqual("current", self.run_setup()['dsh-headless'])
            self.assertEqual(patch.read_text(encoding="utf8").count('insert:'), 1)
            self.run_setup("remove")
            self.assertEqual(patch.read_text(), text)


if __name__ == '__main__':
    unittest.main()
