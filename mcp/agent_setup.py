"""Current-user MCP registration. Only the geopreviewer entry belongs to this installer."""
import argparse
import ctypes
import hashlib
import json
import os
from pathlib import Path
import re
import tempfile
import tomllib

NAME = "geopreviewer"
TABLE = "mcp_servers"
MARK = "# GeoPreviewer MCP"
STRING = r'"(?:\\.|[^"\\])*"'
JSON = json.JSONDecoder()


def unique(pairs):
    obj = dict(pairs)
    if len(obj) != len(pairs):
        raise ValueError("duplicate key")
    return obj


def clean(text):
    # Blank comments/trailing commas without changing offsets in the original JSONC.
    def blank(m):
        return m[0] if m[0].startswith('"') else ' ' * len(m[0])
    text = re.sub(STRING + r'|//[^\r\n]*|/\*[\s\S]*?\*/', blank, text)
    return re.sub(STRING + r'|,(?=\s*[}\]])', blank, text)


def members(text, start):
    pos = text.index('{', start) + 1
    result = {}
    while True:
        pos = re.compile(r'\s*').match(text, pos).end()
        if text[pos] == '}':
            return result
        key, end = JSON.raw_decode(text, pos)
        value = re.compile(r'\s*:\s*').match(text, end).end()
        _, end = JSON.raw_decode(text, value)
        result[key] = (pos, value, end)
        pos = re.compile(r'\s*').match(text, end).end()
        if text[pos] == '}':
            return result
        pos += 1


def edit_json(text, group, change):
    original = text
    if not text.strip():
        text = '{}'
    raw = clean(text)
    obj = json.loads(raw, object_pairs_hook=unique)
    items = obj.get(group, {})
    old = items.get(NAME)
    if NAME in items and not isinstance(old, dict):
        raise ValueError("invalid server")
    new = change(old)
    if new == old:
        return original
    outer = members(raw, 0)
    start = outer[group][1] if group in outer else 0
    fields = members(raw, start)
    encode = lambda x: json.dumps(x, ensure_ascii=False)
    if old is None:
        at = raw.index('{', start) + 1
        entry = encode(group) + ': ' + encode({NAME: new}) if group not in outer else encode(NAME) + ': ' + encode(new)
        result = text[:at] + entry + (', ' if fields else '') + text[at:]
    elif new is None:
        first, _, end = fields[NAME]
        after = re.compile(r'\s*,').match(raw, end)
        if after:
            end = after.end()
        elif len(fields) == 1:
            trailing = re.compile(r'\s*,').match(text, end)
            if trailing:
                end = trailing.end()
        elif len(fields) > 1:
            first = raw.rindex(',', start, first)
        result = text[:first] + text[end:]
    else:
        _, first, end = fields[NAME]
        result = text[:first] + encode(new) + text[end:]
    if new is None:
        del items[NAME]
    else:
        obj.setdefault(group, {})[NAME] = new
    if json.loads(clean(result), object_pairs_hook=unique) != obj:
        raise ValueError("unexpected change")
    return result


def edit_toml(text, change):
    obj = tomllib.loads(text)
    items = obj.get(TABLE, {})
    old = items.get(NAME)
    new = change(old)
    if new == old:
        return text
    nl = '\r\n' if '\r\n' in text else '\n'
    if old is None:
        result = text.rstrip('\r\n') + nl + nl + '[mcp_servers.geopreviewer]' + nl
        result += ''.join(f'{k} = {json.dumps(v, ensure_ascii=False)}{nl}' for k, v in new.items())
    else:
        header = re.search(r'(?m)^\s*\[mcp_servers\.geopreviewer\][ \t]*(?:#[^\n]*)?\r?$', text)
        if not header:
            raise ValueError("custom TOML layout")
        following = re.compile(r'(?m)^[ \t]*\[').search(text, header.end())
        end = following.start() if following else len(text)
        section = text[header.start():end]
        if new is None:
            section = nl + ''.join(line for line in section.splitlines(True) if line.lstrip().startswith('#'))
        else:
            for key in ('command', 'args'):
                if new.get(key) != old.get(key):
                    section = re.sub(r'(?m)^([ \t]*' + key + r'[ \t]*=[ \t]*)[^\r\n]*',
                                     lambda m: m[1] + json.dumps(new[key], ensure_ascii=False), section)
        result = text[:header.start()] + section + text[end:]
    if new is None:
        del items[NAME]
        if not items:
            obj.pop(TABLE)
    else:
        obj.setdefault(TABLE, {})[NAME] = new
    if tomllib.loads(result) != obj:
        raise ValueError("unexpected change")
    return result


def edit_dsh(text, change):
    # Only append to a block list or the stock empty profile. Do not reserialize YAML.
    lines = text.splitlines(True)
    marked = [i for i, line in enumerate(lines) if line.startswith('- insert: [') and line.rstrip().endswith(MARK)]
    other = [line for i, line in enumerate(lines) if i not in marked and line.strip() and not line.lstrip().startswith('#')]
    if len(marked) > 1 or any('geopreviewer' in line.lower() for line in other):
        raise ValueError("custom registration")
    old = None
    if marked:
        old = json.loads(lines[marked[0]].split(': ', 1)[1].split(MARK)[0])[0]['config']
    new = change(old)
    if old == new:
        return text
    if marked:
        lines.pop(marked[0])
    nl = '\r\n' if '\r\n' in text else '\n'
    if other and other[0].strip() == '[]' and len(other) == 1:
        lines.remove(other[0])
        other = []
    if other and (not other[0].startswith('- ') or any(s.strip() in ('...', '---') for s in other)):
        raise ValueError("custom YAML layout")
    result = ''.join(lines)
    if result and not result.endswith('\n'):
        result += nl
    if new:
        item = {'id': 'mcp-geopreviewer', 'name': '@deepseek-ai/dsh-mcp-client', 'config': new}
        result += '- insert: ' + json.dumps([item], ensure_ascii=False) + ' ' + MARK + nl
    elif not other:
        result += '[]' + nl
    return result


def targets(home, roaming, local, env):
    codex = Path(env.get('CODEX_HOME') or home / '.codex')
    yield 'codex', codex / 'config.toml', 'toml', codex.is_dir()
    claude_user = Path(env['CLAUDE_CONFIG_DIR']) if env.get('CLAUDE_CONFIG_DIR') else home
    yield 'claude-code', claude_user / '.claude.json', 'json', (home / '.claude').is_dir() or 'CLAUDE_CONFIG_DIR' in env
    claude = roaming / 'Claude'
    packaged = local / 'Packages/Claude_pzs8sxrjxfjjc/LocalCache/Roaming/Claude'
    if (packaged / 'claude_desktop_config.json').exists() or not claude.exists() and packaged.exists():
        claude = packaged
    yield 'claude-desktop', claude / 'claude_desktop_config.json', 'json', claude.is_dir()
    yield 'vscode', roaming / 'Code/User/mcp.json', 'vscode', (roaming / 'Code/User').is_dir()
    for product in ('cursor', 'workbuddy'):
        base = home / ('.' + product)
        yield product, base / 'mcp.json', 'json', base.is_dir()
    buddy = home / '.codebuddy'
    paths = [buddy / '.mcp.json', buddy / 'mcp.json', home / '.codebuddy.json']
    yield 'codebuddy', next((p for p in paths if p.is_file()), paths[1]), 'json', buddy.is_dir()
    gemini = home / '.gemini'
    yield 'gemini', gemini / 'settings.json', 'json', (gemini / 'settings.json').exists()
    yield 'antigravity', gemini / 'config/mcp_config.json', 'json', (gemini / 'config').is_dir()
    for name in ('antigravity', 'antigravity-ide'):
        legacy = gemini / name / 'mcp_config.json'
        if not (gemini / 'config/.migrated').exists():
            yield name + '-legacy', legacy, 'json', legacy.exists()
    dsh = Path(env.get('DSH_HOME') or home / '.dsh') / 'profiles'
    for profile in ('headless', 'desktop', 'web', 'tui'):
        base = dsh / profile
        yield 'dsh-' + profile, base / 'cordis.patch.yml', 'dsh', base.is_dir() or profile == 'headless' and dsh.is_dir()


def atomic(path, before, after):
    path.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as handle:
        tmp = Path(handle.name)
        handle.write(after)
    try:
        if before is None:
            tmp.rename(path)  # Windows refuses an existing target
        else:
            if path.read_bytes() != before:
                raise ValueError("concurrent edit")
            # Preserve the original ACL on Windows.
            if os.name == 'nt':
                if not ctypes.windll.kernel32.ReplaceFileW(str(path), str(tmp), None, 0, None, None):
                    raise ctypes.WinError()
            else:
                os.replace(tmp, path)
    finally:
        tmp.unlink(missing_ok=True)


def sync(action, exe, home, roaming, local, env, only=None):
    report = {}
    state = local / 'GeoPreviewer/agent-connections.json'
    prior = state.read_bytes() if state.exists() else None
    ledger = json.loads(prior) if prior else {}
    command = exe.as_posix()
    for name, path, fmt, detected in targets(home, roaming, local, env):
        if only and only != name:
            continue
        key = str(path)
        entry = ledger.get(key)
        if not detected and not path.exists() and not entry and not only:
            continue
        if action == 'remove' and (not entry or entry.get('command') != command):
            continue
        try:
            if path.is_symlink() or not path.is_absolute() or path.exists() and not path.is_file():
                raise ValueError("indirect path")
            before = path.read_bytes() if path.exists() else None
            if action == 'remove' and before is None:
                ledger.pop(key, None)
                continue
            text = (before or b'').decode('utf-8-sig')
            wanted = {'command': command, 'args': []}
            if fmt == 'toml':
                wanted['tool_timeout_sec'] = 130
            if fmt == 'vscode' or name == 'claude-code':
                wanted['type'] = 'stdio'
            if fmt == 'dsh':
                wanted.update(serverName=NAME, transport='stdio')

            def change(old):
                record = entry or {}
                if old is not None and not isinstance(old, dict):
                    raise ValueError("custom registration")
                if action == 'status':
                    if not old:
                        report[name] = 'absent'
                    elif old.get('enabled') is False or old.get('disabled') is True:
                        report[name] = 'disabled'
                    elif old.get('command', '').replace('\\', '/') == command and not old.get('args'):
                        report[name] = 'current'
                    else:
                        report[name] = 'different'
                    return old
                if old is None:
                    if action == 'remove':
                        ledger.pop(key, None)
                        return None
                    if entry and not only:
                        report[name] = 'removed-by-user'
                        return None
                    new = wanted
                else:
                    if old == wanted and action == 'sync':
                        if entry is None:
                            ledger[key] = {'command': command, 'fingerprint': fingerprint(old), 'existing': True}
                        report[name] = 'current'
                        return old
                    owned = record.get('fingerprint') == fingerprint(old)
                    previous = old.get('command', '').replace('\\', '/')
                    legacy = previous.lower().endswith('/geopreviewer.mcp.exe') and '/artifacts/mcp/' in previous.lower() and (
                        old.get('args', []) == [] or (len(old.get('args', [])) == 2 and old['args'][0] == '--app-root'))
                    if not owned and not (legacy and action == 'sync' and set(old) <= {'command','args','tool_timeout_sec','startup_timeout_sec','type'}):
                        report[name] = 'preserved'
                        return old
                    if action == 'remove':
                        if record.get('existing'):
                            report[name] = 'preserved'
                            ledger.pop(key, None)
                            return old
                        ledger.pop(key, None)
                        report[name] = 'removed'
                        return None
                    new = {**old, 'command': command, 'args': []}
                ledger[key] = {'command': command, 'fingerprint': fingerprint(new)}
                report[name] = 'registered' if old is None else 'updated'
                return new

            if fmt == 'toml':
                result = edit_toml(text, change)
            elif fmt == 'dsh':
                result = edit_dsh(text, change)
            else:
                result = edit_json(text, 'servers' if fmt == 'vscode' else 'mcpServers', change)
            if action != 'status' and result != text:
                bom = b'\xef\xbb\xbf' if before and before.startswith(b'\xef\xbb\xbf') else b''
                atomic(path, before, bom + result.encode())
            report.setdefault(name, 'absent')
        except (OSError, ValueError, TypeError, AttributeError, IndexError, KeyError, RecursionError) as error:
            if entry is None:
                ledger.pop(key, None)
            else:
                ledger[key] = entry
            report[name] = 'skipped-' + type(error).__name__
    if action != 'status' and ledger != (json.loads(prior) if prior else {}):
        atomic(state, prior, json.dumps(ledger, indent=2, ensure_ascii=False).encode())
    return report


def fingerprint(obj):
    return hashlib.sha256(json.dumps(obj, sort_keys=True).encode()).hexdigest()


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('action', choices=['sync', 'remove', 'status'])
    parser.add_argument('--client')
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[2]
    exe = root / 'app/GeoPreviewer.Mcp.exe'
    if not exe.is_file():
        parser.error('Missing bundled MCP')
    home, roaming, local = Path.home(), Path(os.environ['APPDATA']), Path(os.environ['LOCALAPPDATA'])
    if args.client and args.client not in {t[0] for t in targets(home, roaming, local, os.environ)}:
        parser.error('Unknown client')
    report = sync(args.action, exe, home, roaming, local, os.environ, args.client)
    print(json.dumps(report))
    if any(value.startswith('skipped-') for value in report.values()):
        raise SystemExit(1)
