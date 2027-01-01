"""Decide whether a fresh Oxygen Not Included log is valid, without exporting personal data."""
import re
from oni_profile import EXP, OPTIONAL, DRIVER

FAILURES = {
    'steam': r'Steam not initialized in time',
    'loader': r'Failed to load mod|Exception while loading mod|mod_load_in_progress.*true',
    'harmony': r'HarmonyException|Patching exception|Undefined target method',
    'db': r'PersonalityLoader.+(not present|dictionary)|type initializer for .FoodRehydratorConfig',
    'exception': r'(?m)^(?:\[[^\]\n]+\]\s*)*(?:[\w.+]+\.)?\w*Exception(?:\x60\d+)?:|Unhandled exception|ReflectionTypeLoadException',
    'crash': r'Crash!!!|Fatal error|access violation|a crash has been intercepted|native crash detected',
    'game': r'\[ERROR\]|\[ASSERT\]|\[SlimeCI\] FAIL|Couldn.t load \[|Couldn.t start new game',
    'slime-art': (r'\[PuddingSlimes\] (?:Cannot (?:load|restore) |Using atlas for )'
                  r'|pudding_\w+_kanim\b[^\n]*tex count:\s*\[0\]'
                  r'|tex count:\s*\[0\][^\n]*pudding_\w+_kanim\b'),
}


def failures(text):
    # The existing translation mod logs a caught hotkey lookup at WARNING level.
    # Exclude only this specific signature. ERROR, unhandled and loader failures stay fatal.
    text = re.sub(r'(?m)^\[[^\n]+\] \[WARNING\] System\.NullReferenceException:[^\n]*\n(?=\s+at GameUtil\.ActionToBinding\s*\()', '', text)
    return [key for key, pattern in FAILURES.items() if re.search(pattern, text, re.I)]


def validate(text, version, target, active, mode='menu', engine='oni', extras=()):
    problems = failures(text)
    packed = re.findall(r'- (\w+_ID) loaded: (True|False)', text)
    enabled = {key for key, value in packed if value=='True'}
    if (enabled != set(active) or EXP not in enabled or
            len(dict(packed)) != len(packed) or not set((EXP,)+OPTIONAL).issubset(dict(packed))):
        problems.append('dlc')
    if ('[engine] Moono starting:' in text) != (engine=='moono'):
        problems.append('engine')
    if len(re.findall(r'-- MAIN MENU --', text)) != 1:
        problems.append('menu')
    loaded = re.findall(r'Loading mod content \S+ \[.*?:([^\]:\n]+)\] \(provides ',text)
    if set(loaded) != {target,*extras}:
        problems.append('active-mods')
    dlls = re.findall(r'Loading mod content DLL \[.*?:([^\]:\n]+)\] \(provides ',text)
    if dlls.count(target)!=1 or (mode!='menu' and dlls.count(DRIVER)!=1):
        problems.append('target')
    if text.count('Loading MOD dll: PuddingSlimes.dll')!=1:
        problems.append('dll')
    count = 19 if version in ("0.8.0", "0.8.1") else 20
    markers = ['[PuddingSlimes] '+version+' loaded', '[PuddingSlimes] Database patches ready',
               f'[PuddingSlimes] registered {count} adults', f'[PuddingSlimes] registered {count} babies','-- MAIN MENU --']
    positions=[text.find(s) for s in markers]
    if any(text.count(s)!=1 for s in markers) or positions!=sorted(positions):
        problems.append('initialization')
    icons = re.findall(r'\[PuddingSlimes\] Registered (\d+)/(\d+) station and research icons', text)
    if not icons or any(int(ok) == 0 or int(ok) != int(total) for ok, total in icons):
        problems.append('slime-icons')
    if mode=='menu':
        if '-- GAME --' in text or 'Loading save file:' in text:
            problems.append('unexpected-save')
    else:
        proof = re.search(r'\[SlimeCI\] PASS '+mode+r' cells=[1-9]\d* worlds=[1-9]\d*',text)
        game = text.find('-- GAME --')
        if not proof or not (positions[-1] < game < proof.start()):
            problems.append('world')
        if mode=='load' and not re.search(r'Loading save file: [^\n]*SlimeCI-copy\.sav',text):
            problems.append('save')
        if mode=='new' and ('[SlimeCI] LaunchClicked' not in text or 'Loading save file:' in text):
            problems.append('world-source')
    return problems
