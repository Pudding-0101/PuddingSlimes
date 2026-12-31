"""ONI Windows test profile. Only run while the game is closed."""
import contextlib
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile

WORKSHOP = '3860300081'
EXP = 'EXPANSION1_ID'
OPTIONAL = ('DLC2_ID', 'DLC3_ID', 'DLC4_ID', 'DLC5_ID', 'COSMETIC1_ID', 'COSMETIC2_ID')
SETTINGS = ('kplayerprefs.yaml', 'mods/mods.json')
DRIVER = 'SlimeSmokeDriver'
CANDIDATE = 'PuddingSlimesCI'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def ensure_idle():
    if os.name != 'nt':
        raise RuntimeError('ONI runtime checks need Windows')
    output = subprocess.check_output(['tasklist.exe', '/FO', 'CSV', '/NH'])
    if re.search(rb'^"(?:OniMoono|OxygenNotIncluded)\.exe"', output, re.I | re.M):
        raise RuntimeError('Close ONI and Moono before changing the profile')


def replace(path, data):
    with tempfile.NamedTemporaryFile(dir=path.parent, delete=False) as stream:
        stream.write(data)
    os.replace(stream.name, path)


def preferences(data, active):
    text = data.decode('utf-8-sig').replace('\r\n', '\n')
    if text.count('\nints:\n') != 1:
        raise ValueError('Unexpected kplayerprefs.yaml')
    values = {key+'.ENABLED': int(key in active) for key in (EXP,) + OPTIONAL}
    values.update(FullScreen=0, ResolutionWidth=1024, ResolutionHeight=768)
    for k in values:
        text = re.sub(r'^  ' + re.escape(k) + r':.*\n', '', text, flags=re.M)
    block = ''.join('  %s: %d\n' % item for item in values.items())
    return text.replace('\nints:\n', '\nints:\n' + block).encode()


def configuration(data, target, extras=()):
    obj = json.loads(data.decode('utf-8-sig'))
    if obj.get('mod_load_in_progress'):
        raise RuntimeError('Resolve the interrupted mod load in ONI before testing')
    wanted = {target, *extras}
    if not target or len(wanted) != len(extras)+1:
        raise ValueError('Invalid mod list')
    for identifier in (target, *extras):
        match = [m for m in obj['mods'] if m['label']['id'] == identifier]
        if not match and identifier in (DRIVER, CANDIDATE):
            obj['mods'].append(dict(label=dict(id=identifier, title=identifier, distribution_platform=0,
                                                version=0), status=1, crash_count=0))
        elif len(match) != 1:
            raise ValueError('Expected one installed mod: ' + identifier)
        elif identifier == WORKSHOP and match[0]['label']['distribution_platform'] != 1:
            raise ValueError('Steam subscription required')
    for mod in obj['mods']:
        active = mod['label']['id'] in wanted
        mod['enabled'] = False
        mod['enabledForDlc'] = [EXP] if active else []
        if active:
            mod['crash_count'] = 0
            mod['status'] = 1
    return (json.dumps(obj, ensure_ascii=False, indent=2)+'\n').encode()


def restore(profile, backup):
    ensure_idle()
    manifest = json.loads((backup/'restore.json').read_text(encoding='utf8'))
    if manifest['profile'] != str(profile.resolve()):
        raise ValueError('Different ONI profile')
    for name in SETTINGS:
        if sha(backup/name) != manifest['hashes'][name]:
            raise ValueError('Damaged backup: '+name)
    for name in SETTINGS:
        replace(profile/name, (backup/name).read_bytes())
        if sha(profile/name) != manifest['hashes'][name]:
            raise RuntimeError('Rollback failed: '+name)
    (backup/'restored').write_text('verified\n')


@contextlib.contextmanager
def profile_config(profile, backup, target, active, extras=()):
    ensure_idle()
    original = {name: (profile/name).read_bytes() for name in SETTINGS}
    changes = [preferences(original[SETTINGS[0]], active), configuration(original[SETTINGS[1]], target, extras)]
    backup.mkdir(parents=True, exist_ok=False)
    (backup/'mods').mkdir()
    for name, data in original.items():
        (backup/name).write_bytes(data)
    manifest = dict(profile=str(profile.resolve()), hashes={name:sha(backup/name) for name in SETTINGS})
    (backup/'restore.json').write_text(json.dumps(manifest), encoding='utf8')
    ensure_idle()
    if any((profile/name).read_bytes()!=data for name,data in original.items()):
        raise RuntimeError('Player settings changed before launch')
    try:
        for name, data in zip(SETTINGS,changes):
            replace(profile/name, data)
        yield
    finally:
        restore(profile, backup)
