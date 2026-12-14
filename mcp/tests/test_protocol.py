"""Black-box stdio contract tests. Run against an independently built --protocol-test host.

python mcp/tests/test_protocol.py --command dotnet /path/GeoPreviewer.Mcp.dll --protocol-test
No GeoPreviewer desktop instance is opened or modified by these tests.
"""
import argparse
import base64
import json
import os
import queue
import subprocess
import threading
import time
import unittest


COMMAND = []
PREFIX = "geopreviewer_"
OPERATIONS = {
    "get_viewport", "wait_viewport_change", "list_basemaps", "get_basemap", "set_basemap",
    "layer_manage", "label_manage", "workspace_manage", "attribute_table", "data_edit",
    "data_convert", "data_quality", "map_interaction", "map_crs", "map_cartography",
    "workspace_events", "plugin_manage", "agent_panel", "plugin_runtime",
    'get_layout', 'create_layout', 'open_layout', 'apply_layout_template', 'insert_layout_element', 'patch_layout', 'restore_layout', 'save_layout', 'preview_layout', 'export_layout',
    'get_symbology_schema', 'list_color_schemes', 'list_symbols', 'get_symbology', 'analyze_symbology', 'preview_symbology', 'apply_symbology', 'patch_symbology', 'restore_symbology', 'apply_symbology_batch', 'render_map_batch', 'save_symbol', 'export_style',
    "get_capabilities", "get_state", "get_metrics", "open_source", "set_viewport",
    "preview_icon", "restore_icon", "capture_window", "pan", "zoom", "set_scale", "set_layer_visibility", "select_features", "capture_viewport",
    "inspect_source", "inspect_layer_schema", "diagnose_source", "query_attributes", "summarize_field", "select_by_sql",
    "zoom_to_layer", "zoom_to_selection", "spatial_query", "set_layer_opacity", "export_kml", "capture_layer_snapshot",
}


class Client:
    def __init__(self, extra_env=None, initialize=True):
        env = os.environ.copy()
        for name in ("GEOPREVIEWER_MCP_TEST_DELAY_MS", "GEOPREVIEWER_MCP_TEST_IGNORE_CANCEL", "GEOPREVIEWER_MCP_TEST_THROW"):
            env.pop(name, None)
        env.update(extra_env or {})
        self.process = subprocess.Popen(COMMAND, stdin=subprocess.PIPE, stdout=subprocess.PIPE,
                                        stderr=subprocess.PIPE, text=True, encoding="utf-8", bufsize=1, env=env)
        self.messages = queue.Queue()
        self.saved = {}
        self.stderr = []
        self.next_id = 1
        threading.Thread(target=self._read_output, daemon=True).start()
        threading.Thread(target=self._read_errors, daemon=True).start()
        if initialize:
            response = self.request("initialize", {
                "protocolVersion": "2025-06-18", "capabilities": {},
                "clientInfo": {"name": "protocol-contract-tests", "version": "1.0"},
            })
            if response.get("result", {}).get("protocolVersion") != "2025-06-18":
                raise AssertionError(response)
            self.notify("notifications/initialized")

    def _read_output(self):
        for line in self.process.stdout:
            try:
                value = json.loads(line)
                if not isinstance(value, dict) or value.get("jsonrpc") != "2.0":
                    raise ValueError("stdout must contain JSON-RPC objects only")
                self.messages.put(value)
            except Exception as error:
                self.messages.put(AssertionError(f"Non-protocol stdout: {line!r}: {error}"))
        self.messages.put(EOFError("Server stdout closed"))

    def _read_errors(self):
        for line in self.process.stderr:
            if len(self.stderr) < 200:
                self.stderr.append(line)

    def send(self, method, params=None, request_id=None):
        if request_id is None:
            request_id = self.next_id
            self.next_id += 1
        message = {"jsonrpc": "2.0", "id": request_id, "method": method}
        if params is not None:
            message["params"] = params
        self.raw(json.dumps(message, ensure_ascii=False))
        return request_id

    def raw(self, text):
        self.process.stdin.write(text + "\n")
        self.process.stdin.flush()

    def notify(self, method, params=None):
        value = {"jsonrpc": "2.0", "method": method}
        if params is not None:
            value["params"] = params
        self.raw(json.dumps(value))

    def receive(self, request_id, timeout=5):
        key = (type(request_id).__name__, request_id)
        if key in self.saved:
            return self.saved.pop(key)
        deadline = time.monotonic() + timeout
        while True:
            try:
                message = self.messages.get(timeout=max(0.001, deadline - time.monotonic()))
            except queue.Empty:
                raise AssertionError(f"Response {request_id!r} timed out. stderr={''.join(self.stderr)}")
            if isinstance(message, Exception):
                raise message
            actual_key = (type(message.get("id")).__name__, message.get("id"))
            if actual_key == key:
                return message
            self.saved[actual_key] = message

    def request(self, method, params=None, **kwargs):
        return self.receive(self.send(method, params, **kwargs))

    def call(self, operation, arguments=None, **kwargs):
        return self.request("tools/call", {"name": PREFIX + operation, "arguments": arguments or {}}, **kwargs)

    def close(self):
        if self.process.stdin and not self.process.stdin.closed:
            self.process.stdin.close()
        try:
            self.process.wait(timeout=3)
        except subprocess.TimeoutExpired:
            self.process.terminate()
            self.process.wait(timeout=3)
        self.process.stdout.close()
        self.process.stderr.close()


class ProtocolTests(unittest.TestCase):
    def client(self, **kwargs):
        client = Client(**kwargs)
        self.addCleanup(client.close)
        return client

    @staticmethod
    def structured(response):
        return response["result"]["structuredContent"]

    def test_initialize_ping_and_lifecycle(self):
        c = self.client(initialize=False)
        self.assertEqual({}, c.request("ping")["result"])
        self.assertEqual(-32002, c.request("tools/list")["error"]["code"])
        init = c.request("initialize", {"protocolVersion": "future-version", "capabilities": {}, "clientInfo": {"name": "test", "version": "1"}})
        self.assertEqual("2025-06-18", init["result"]["protocolVersion"])
        self.assertFalse(init["result"]["capabilities"]["tools"]["listChanged"])
        c.notify("notifications/initialized")
        self.assertEqual(len(OPERATIONS), len(c.request("tools/list")["result"]["tools"]))

    def test_only_fixed_tools_and_explicit_schemas(self):
        tools = self.client().request("tools/list")["result"]["tools"]
        self.assertEqual({PREFIX + name for name in OPERATIONS}, {tool["name"] for tool in tools})
        for tool in tools:
            schema = tool["inputSchema"]
            self.assertEqual("object", schema["type"])
            self.assertFalse(schema["additionalProperties"])
            self.assertEqual(60000, schema["properties"]["timeout_ms"]["default"])
            self.assertEqual(120000, schema["properties"]["timeout_ms"]["maximum"])

    def test_mapping_arguments_unicode_ids_and_timeout_is_transport_only(self):
        c = self.client()
        cases = {
            "preview_icon": {"path": "H:/测试/icon.ico"}, "restore_icon": {},
            "get_capabilities": {}, "get_state": {}, "get_metrics": {"clear": True},
            "open_source": {"path": "H:/测试/a.gdb"}, "set_viewport": {"extent": [-1.5, -2, 3, 4]},
            "pan": {"dx": 0.5, "dy": -10}, "zoom": {"factor": 1.25}, "set_scale": {"denominator": 10000},
            "set_layer_visibility": {"source_path": "H:/测试/a.gdb", "table_id": 4, "visible": False},
            "select_features": {"source_path": "H:/测试/a.gdb", "table_id": 4, "object_ids": [1, 2147483648]},
            "inspect_source": {"path": "H:/测试/a.gdb", "include_fields": True},
            "inspect_layer_schema": {"source_path": "H:/测试/a.gdb", "table_id": 4},
            "diagnose_source": {"path": "H:/测试/a.gdb", "checks": ["missing_crs", "empty_layers"]},
            "query_attributes": {"source_path": "H:/测试/a.gdb", "table_id": 4, "where": "名称 LIKE '%村%'", "fields": ["OBJECTID", "名称"], "offset": 10, "limit": 50},
            "summarize_field": {"source_path": "H:/测试/a.gdb", "table_id": 4, "field": "名称", "where": "OBJECTID > 0", "top_n": 10},
            "select_by_sql": {"source_path": "H:/测试/a.gdb", "table_id": 4, "where": "OBJECTID IN (1, 2)", "mode": "subset"},
            "zoom_to_layer": {"source_path": "H:/测试/a.gdb", "table_id": 4, "padding_ratio": 0.1},
            "zoom_to_selection": {"padding_ratio": 0.15},
            "spatial_query": {"source_path": "H:/测试/a.gdb", "table_id": 4, "extent": [0, 0, 100, 200], "limit": 25},
            "set_layer_opacity": {"source_path": "H:/测试/a.gdb", "table_id": 4, "opacity": 0.65},
            "export_kml": {"layers": [{"source_path": "H:/测试/a.gdb", "table_id": 4, "output_name": "图层A"}], "output_path": "H:/out/result.kmz", "selected_only": False, "overwrite": True},
        }
        for operation, arguments in cases.items():
            with self.subTest(operation=operation):
                response = c.call(operation, {**arguments, "timeout_ms": 120000}, request_id="test-" + operation)
                self.assertFalse(response["result"]["isError"])
                self.assertEqual({"operation": operation, "args": arguments}, self.structured(response))

    def test_image_is_native_mcp_image_and_text_without_duplicate_base64(self):
        c = self.client()
        for op, args in [("capture_window", {}), ("capture_viewport", {}), ("capture_layer_snapshot", {"source_path": "H:/测试/a.gdb", "table_id": 1})]:
            with self.subTest(op=op):
                result = c.call(op, args)["result"]
                image = next(item for item in result["content"] if item["type"] == "image")
                self.assertEqual("image/png", image["mimeType"])
                self.assertTrue(base64.b64decode(image["data"], validate=True).startswith(b"\x89PNG\r\n\x1a\n"))
                text = next(item for item in result["content"] if item["type"] == "text")
                self.assertNotIn("image_base64", json.loads(text["text"]))
                self.assertNotIn("image_base64", result["structuredContent"])

    def test_invalid_arguments_do_not_reach_backend(self):
        c = self.client()
        invalid = [
            ("preview_icon", {}), ("preview_icon", {"path": " "}), ("restore_icon", {"path": "a"}), ("capture_window", {"path": "a"}),
            ("open_source", {}), ("open_source", {"path": " "}), ("get_state", {"script": "run code"}),
            ("pan", {"dx": "1", "dy": 2}), ("zoom", {"factor": 0}), ("zoom", {"factor": -1}), ("set_scale", {"denominator": 0}), ("set_scale", {"denominator": -1}),
            ("set_viewport", {"extent": [1, 2, 3]}), ("set_viewport", {"extent": [2, 0, 1, 3]}),
            ("set_layer_visibility", {"source_path": "a", "table_id": 2147483648, "visible": True}),
            ("select_features", {"source_path": "a", "table_id": 1, "object_ids": [1.5]}),
            ("get_metrics", {"clear": "true"}), ("get_state", {"timeout_ms": 0}),
            ("get_state", {"timeout_ms": 120001}), ("get_state", {"timeout_ms": 1.5}),
            ("inspect_source", {}), ("inspect_source", {"path": "a", "include_fields": "yes"}),
            ("inspect_layer_schema", {"source_path": "a"}),
            ("diagnose_source", {"path": "a", "checks": ["unknown_check"]}),
            ("query_attributes", {"source_path": "a", "table_id": 1, "offset": -1}),
            ("query_attributes", {"source_path": "a", "table_id": 1, "limit": 0}),
            ("query_attributes", {"source_path": "a", "table_id": 1, "limit": 1001}),
            ("query_attributes", {"source_path": "a", "table_id": 1, "fields": [" "]}),
            ("summarize_field", {"source_path": "a", "table_id": 1}),
            ("summarize_field", {"source_path": "a", "table_id": 1, "field": "Name", "top_n": 0}),
            ("summarize_field", {"source_path": "a", "table_id": 1, "field": "Name", "top_n": 101}),
            ("select_by_sql", {"source_path": "a", "table_id": 1, "where": " "}),
            ("select_by_sql", {"source_path": "a", "table_id": 1, "where": "OBJECTID = 1", "mode": "replace"}),
            ("zoom_to_layer", {"source_path": "a", "table_id": 1, "padding_ratio": -0.1}),
            ("zoom_to_selection", {"padding_ratio": 2.5}),
            ("spatial_query", {"source_path": "a", "table_id": 1, "extent": [10, 0, 5, 10]}),
            ("spatial_query", {"source_path": "a", "table_id": 1, "extent": [0, 0, 10, 10], "limit": 1001}),
            ("set_layer_opacity", {"source_path": "a", "table_id": 1, "opacity": -0.1}),
            ("set_layer_opacity", {"source_path": "a", "table_id": 1, "opacity": 1.1}),
            ("export_kml", {"layers": [], "output_path": "H:/out.kml"}),
            ("export_kml", {"layers": [{"source_path": "a", "table_id": 1, "bad": 1}], "output_path": "H:/out.kml"}),
            ("capture_layer_snapshot", {"source_path": "a", "table_id": 1, "scale": 0}),
            ("capture_layer_snapshot", {"source_path": "a", "table_id": 1, "extent": [5, 0, 1, 10]}),
        ]
        for operation, arguments in invalid:
            with self.subTest(operation=operation, arguments=arguments):
                response = c.call(operation, arguments)
                self.assertTrue(response["result"]["isError"])
                self.assertEqual("not_started", self.structured(response)["effect"])
                self.assertEqual("invalid_arguments", self.structured(response)["error"]["code"])

    def test_protocol_errors_and_notification_silence(self):
        c = self.client()
        c.raw("{broken")
        self.assertEqual(-32700, c.receive(None)["error"]["code"])
        c.raw("[]")
        self.assertEqual(-32600, c.receive(None)["error"]["code"])
        self.assertEqual(-32601, c.request("execute_anything")["error"]["code"])
        self.assertEqual(-32602, c.request("tools/call", {"name": "execute_script"})["error"]["code"])
        c.notify("notifications/cancelled", {"requestId": "unknown"})
        c.notify("notifications/unrecognized")
        self.assertEqual({}, c.request("ping")["result"])
        self.assertFalse(c.saved)

    def test_ping_remains_responsive_and_client_cancellation_is_effect_unknown(self):
        c = self.client(extra_env={"GEOPREVIEWER_MCP_TEST_DELAY_MS": "700"})
        request_id = c.send("tools/call", {"name": PREFIX + "pan", "arguments": {"dx": 1, "dy": 2}})
        start = time.monotonic()
        self.assertEqual({}, c.request("ping")["result"])
        self.assertLess(time.monotonic() - start, 0.45)
        c.notify("notifications/cancelled", {"requestId": request_id, "reason": "test"})
        response = c.receive(request_id)
        self.assertTrue(response["result"]["isError"])
        self.assertEqual("unknown", self.structured(response)["effect"])
        self.assertEqual("cancelled", self.structured(response)["error"]["code"])

    def test_timeout_retains_serial_gate_until_uncooperative_backend_finishes(self):
        c = self.client(extra_env={"GEOPREVIEWER_MCP_TEST_DELAY_MS": "400", "GEOPREVIEWER_MCP_TEST_IGNORE_CANCEL": "1"})
        start = time.monotonic()
        first = c.call("zoom", {"factor": 2, "timeout_ms": 80})
        self.assertTrue(first["result"]["isError"])
        self.assertEqual("timeout", self.structured(first)["error"]["code"])
        self.assertEqual("unknown", self.structured(first)["effect"])
        self.assertLess(time.monotonic() - start, 0.35)
        self.assertEqual({}, c.request("ping")["result"])
        second = c.call("get_state", {"timeout_ms": 1500})
        self.assertFalse(second["result"]["isError"])
        self.assertGreaterEqual(time.monotonic() - start, 0.70)

    def test_queued_cancel_is_handled_without_blocking_stdio(self):
        c = self.client(extra_env={"GEOPREVIEWER_MCP_TEST_DELAY_MS": "350"})
        first = c.send("tools/call", {"name": PREFIX + "get_state"})
        second = c.send("tools/call", {"name": PREFIX + "get_metrics"})
        c.notify("notifications/cancelled", {"requestId": second})
        cancelled = c.receive(second)
        self.assertTrue(cancelled["result"]["isError"])
        self.assertEqual("unknown", self.structured(cancelled)["effect"])
        self.assertFalse(c.receive(first)["result"]["isError"])

    def test_backend_exception_is_tool_error_with_unknown_effect(self):
        c = self.client(extra_env={"GEOPREVIEWER_MCP_TEST_THROW": "1"})
        response = c.call("open_source", {"path": "H:/test/a.gdb"})
        self.assertTrue(response["result"]["isError"])
        self.assertEqual("backend_error", self.structured(response)["error"]["code"])
        self.assertEqual("unknown", self.structured(response)["effect"])


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--command", nargs=argparse.REMAINDER, required=True)
    args = parser.parse_args()
    COMMAND = args.command
    if not COMMAND:
        parser.error("--command requires an executable and arguments including --protocol-test")
    unittest.main(argv=[__file__], verbosity=2)
