#!/usr/bin/env python3
"""DevBridge MCP server (stdio, JSON-RPC 2.0).

Thin layer over the DevBridge MOD file queue. Two transports:
- local: DEVBRIDGE_DIR points at the DevBridge folder
  (…/LocalLow/mkarpenko/WorldBox/DevBridge) on this machine.
- ssh (default): talks to the gaming PC over SSH + PowerShell, writing
  queue JSON files and polling done/ for results. Local network only;
  nothing is exposed beyond the existing SSH connection.

Env overrides: DEVBRIDGE_SSH_HOST, DEVBRIDGE_SSH_KEY,
DEVBRIDGE_KNOWN_HOSTS, DEVBRIDGE_PROXY_CMD, DEVBRIDGE_REMOTE_DIR,
DEVBRIDGE_TIMEOUT (seconds, default 30).
"""
import base64
import json
import os
import subprocess
import sys
import time
import uuid

REMOTE_DIR = os.environ.get(
    "DEVBRIDGE_REMOTE_DIR",
    r"C:\Users\neko\AppData\LocalLow\mkarpenko\WorldBox\DevBridge",
)
LOCAL_DIR = os.environ.get("DEVBRIDGE_DIR")
TIMEOUT = float(os.environ.get("DEVBRIDGE_TIMEOUT", "30"))

TOOLS = [
    {
        "name": "worldbox_ping",
        "description": "Check the DevBridge MOD is alive in the running game.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_state_dump",
        "description": "Dump world state: speed, debug flag, current window, counts "
        "(kingdoms/cities/units/cultures/religions/clans/languages/alliances/"
        "armies/families/wars) and top kingdoms by population.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_list_windows",
        "description": "List window ids that can be opened with worldbox_open_window.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_open_window",
        "description": "Open a game window by id (see worldbox_list_windows).",
        "inputSchema": {
            "type": "object",
            "properties": {"window": {"type": "string"}},
            "required": ["window"],
        },
    },
    {
        "name": "worldbox_close_window",
        "description": "Close the current game window.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_open_pencil",
        "description": "Click the AllEditor pencil tab button in the current window.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_click_button",
        "description": "Click a UI Button by GameObject name (current window first, then scene).",
        "inputSchema": {
            "type": "object",
            "properties": {"name": {"type": "string"}},
            "required": ["name"],
        },
    },
    {
        "name": "worldbox_screenshot",
        "description": "Capture a screenshot via ScreenCapture.CaptureScreenshot and return it as an image.",
        "inputSchema": {
            "type": "object",
            "properties": {"name": {"type": "string", "description": "Optional file name"}},
        },
    },
    {
        "name": "worldbox_set_speed",
        "description": "Set game speed by id (slow_mo/x1/x2/x3/x4/x5/x10/x15/x20/x40) or multiplier.",
        "inputSchema": {
            "type": "object",
            "properties": {
                "speed": {"type": "string"},
                "multiplier": {"type": "number"},
            },
        },
    },
    {
        "name": "worldbox_set_debug",
        "description": "Turn the debug button (and sonic x40 speed availability) on or off.",
        "inputSchema": {
            "type": "object",
            "properties": {"on": {"type": "boolean"}},
            "required": ["on"],
        },
    },
    {
        "name": "worldbox_new_world",
        "description": "Generate a new debug world (clears save slot link, disables autosaves).",
        "inputSchema": {"type": "object", "properties": {"template": {"type": "string"}, "size": {"type": "string"}}},
    },
    {
        "name": "worldbox_make_civ",
        "description": "Spawn a civilization species (human/elf/orc/dwarf) on suitable land and build it up via AutoCivilization.",
        "inputSchema": {"type": "object", "properties": {"species": {"type": "string"}}},
    },
    {
        "name": "worldbox_ensure_meta",
        "description": "Create missing alliance/war/plot/army/family/item for verification.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_open_meta",
        "description": "Open detail window for first object of type: unit/species... (unit, subspecies, kingdom, city, culture, religion, clan, language, alliance, army, family, war, plot, item).",
        "inputSchema": {"type": "object", "properties": {"type": {"type": "string"}}, "required": ["type"]},
    },
    {
        "name": "worldbox_click_plus",
        "description": "Click AllEditor city resources/food plus button (kind: resources/food).",
        "inputSchema": {"type": "object", "properties": {"kind": {"type": "string"}}},
    },
    {
        "name": "worldbox_set_language",
        "description": "Set game language (en/ja/de/ar...). Persisted by the game.",
        "inputSchema": {"type": "object", "properties": {"lang": {"type": "string"}}, "required": ["lang"]},
    },
    {
        "name": "worldbox_list_buttons",
        "description": "List active buttons in current window with name/text/parent.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_open_mod_config",
        "description": "Open NML mod config window for a mod by name (default AllEditor).",
        "inputSchema": {"type": "object", "properties": {"mod": {"type": "string"}}},
    },
    {
        "name": "worldbox_hide_console",
        "description": "Hide the in-game error console overlay.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_scroll_window",
        "description": "Scroll current window content by amount (pixels).",
        "inputSchema": {"type": "object", "properties": {"amount": {"type": "number"}}},
    },
    {
        "name": "worldbox_progress_status",
        "description": "Show achievement/unlock counts and whether progress is temporarily closed in memory.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_progress_close",
        "description": "Temporarily close all achievements/unlocks in memory only (snapshot kept for restore; progress file is not written). Back up the progress file first: new unlocks while closed may make the game save the emptied state.",
        "inputSchema": {"type": "object", "properties": {}},
    },
    {
        "name": "worldbox_progress_restore",
        "description": "Restore achievements/unlocks from the in-memory snapshot taken by worldbox_progress_close.",
        "inputSchema": {"type": "object", "properties": {}},
    },
]

CMD_BY_TOOL = {
    "worldbox_ping": "ping",
    "worldbox_state_dump": "state_dump",
    "worldbox_list_windows": "list_windows",
    "worldbox_open_window": "open_window",
    "worldbox_close_window": "close_window",
    "worldbox_open_pencil": "open_pencil",
    "worldbox_click_button": "click_button",
    "worldbox_screenshot": "screenshot",
    "worldbox_set_speed": "set_speed",
    "worldbox_set_debug": "set_debug",
    "worldbox_new_world": "new_world",
    "worldbox_make_civ": "make_civ",
    "worldbox_ensure_meta": "ensure_meta",
    "worldbox_open_meta": "open_meta",
    "worldbox_click_plus": "click_plus",
    "worldbox_set_language": "set_language",
    "worldbox_list_buttons": "list_buttons",
    "worldbox_open_mod_config": "open_mod_config",
    "worldbox_hide_console": "hide_console",
    "worldbox_scroll_window": "scroll_window",
    "worldbox_progress_status": "progress_status",
    "worldbox_progress_close": "progress_close",
    "worldbox_progress_restore": "progress_restore",
}


def ssh_ps(script: str) -> str:
    """Run a PowerShell script on the PC, return stdout."""
    b64 = base64.b64encode(script.encode("utf-16le")).decode()
    env = dict(os.environ)
    if "https_proxy" in env:
        env["https_proxy"] = env["https_proxy"].replace("3128", "3130")
    host = os.environ.get("DEVBRIDGE_SSH_HOST", "neko@100.111.118.74")
    key = os.environ.get("DEVBRIDGE_SSH_KEY", os.path.expanduser("~/.ssh/id_ed25519"))
    known = os.environ.get(
        "DEVBRIDGE_KNOWN_HOSTS",
        os.path.expanduser("~/workspace/notes/pc-ssh/known_hosts"),
    )
    proxy = os.environ.get(
        "DEVBRIDGE_PROXY_CMD",
        os.path.expanduser("~/workspace/bin/http-connect-proxy.py") + " %h %p",
    )
    cmd = [
        "ssh", "-i", key, "-o", "IdentitiesOnly=yes",
        "-o", f"UserKnownHostsFile={known}",
        "-o", f"ProxyCommand={proxy}",
        "-o", "ConnectTimeout=20", host,
        f"powershell -NoProfile -EncodedCommand {b64}",
    ]
    proc = subprocess.run(cmd, capture_output=True, env=env, timeout=120)
    stdout = proc.stdout.decode("utf-8", errors="replace")
    if proc.returncode != 0:
        stderr = proc.stderr.decode("utf-8", errors="replace")
        raise RuntimeError(f"ssh failed ({proc.returncode}): {stderr.strip()}")
    return stdout


def send_command(payload: dict) -> dict:
    cmd_id = uuid.uuid4().hex[:12]
    payload = {"id": cmd_id, **payload}
    name = f"{cmd_id}.json"
    text = json.dumps(payload, ensure_ascii=False)
    if LOCAL_DIR:
        queue = os.path.join(LOCAL_DIR, "queue")
        done = os.path.join(LOCAL_DIR, "done")
        os.makedirs(queue, exist_ok=True)
        tmp = os.path.join(queue, name + ".tmp")
        with open(tmp, "w", encoding="utf-8") as f:
            f.write(text)
        os.replace(tmp, os.path.join(queue, name))
        deadline = time.time() + TIMEOUT
        result_path = os.path.join(done, name)
        while time.time() < deadline:
            if os.path.exists(result_path):
                with open(result_path, encoding="utf-8") as f:
                    return json.load(f)
            time.sleep(0.2)
        raise TimeoutError("no result from DevBridge (is the game running?)")
    # ssh transport: one PowerShell round-trip writes the command and
    # polls for the result on the PC side.
    script = f"""
[Console]::OutputEncoding = [Text.Encoding]::UTF8
$ProgressPreference = 'SilentlyContinue'
$root = '{REMOTE_DIR}'
New-Item -ItemType Directory -Force -Path "$root\\queue", "$root\\done" | Out-Null
$tmp = "$root\\queue\\{name}.tmp"
[IO.File]::WriteAllText($tmp, '{text.replace("'", "''")}', (New-Object Text.UTF8Encoding $false))
Move-Item -Force $tmp "$root\\queue\\{name}"
$deadline = (Get-Date).AddSeconds({int(TIMEOUT)})
while ((Get-Date) -lt $deadline) {{
  if (Test-Path "$root\\done\\{name}") {{
    Get-Content -Raw -Encoding UTF8 "$root\\done\\{name}"
    exit 0
  }}
  Start-Sleep -Milliseconds 200
}}
Write-Error 'timeout waiting for DevBridge result'
exit 1
"""
    out = ssh_ps(script).strip()
    return json.loads(out)


def fetch_screenshot(path: str) -> str:
    """Return base64 PNG for a screenshot path on the game machine."""
    if LOCAL_DIR:
        with open(path, "rb") as f:
            return base64.b64encode(f.read()).decode()
    script = f"[Convert]::ToBase64String([IO.File]::ReadAllBytes('{path}'))"
    return ssh_ps(script).strip()


def call_tool(name: str, args: dict) -> dict:
    cmd = CMD_BY_TOOL.get(name)
    if cmd is None:
        raise ValueError(f"unknown tool: {name}")
    result = send_command({"cmd": cmd, **(args or {})})
    content = [{"type": "text", "text": json.dumps(result, ensure_ascii=False)}]
    if cmd == "screenshot" and result.get("ok") and result.get("path"):
        try:
            content.append({
                "type": "image",
                "data": fetch_screenshot(result["path"]),
                "mimeType": "image/png",
            })
        except Exception as e:  # keep the text result even if fetch fails
            content.append({"type": "text", "text": f"screenshot fetch failed: {e}"})
    return {"content": content, "isError": not result.get("ok", False)}


def handle(req: dict):
    method = req.get("method", "")
    req_id = req.get("id")
    if method == "initialize":
        result = {
            "protocolVersion": req.get("params", {}).get("protocolVersion", "2024-11-05"),
            "capabilities": {"tools": {}},
            "serverInfo": {"name": "devbridge", "version": "0.1.0"},
        }
    elif method == "notifications/initialized":
        return None
    elif method == "ping":
        result = {}
    elif method == "tools/list":
        result = {"tools": TOOLS}
    elif method == "tools/call":
        params = req.get("params", {})
        try:
            result = call_tool(params.get("name", ""), params.get("arguments") or {})
        except Exception as e:
            result = {
                "content": [{"type": "text", "text": f"error: {e}"}],
                "isError": True,
            }
    else:
        if req_id is None:
            return None
        return {
            "jsonrpc": "2.0", "id": req_id,
            "error": {"code": -32601, "message": f"method not found: {method}"},
        }
    if req_id is None:
        return None
    return {"jsonrpc": "2.0", "id": req_id, "result": result}


def main():
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            req = json.loads(line)
        except json.JSONDecodeError:
            continue
        resp = handle(req)
        if resp is not None:
            sys.stdout.write(json.dumps(resp, ensure_ascii=False) + "\n")
            sys.stdout.flush()


if __name__ == "__main__":
    main()
