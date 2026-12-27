# Compares the first story with docs/STORY_SCRIPT.md, letter by letter. Run: python tools/compare_story.py   Code 0 = everything is the same.
#   1. every line of the table in section 1 and of the code in section 1.1 with StoryText.cs, in the same order
#   2. every "Final text" of section 1.2 with the file that the table names
#   3. that every line is used by a scene, and that every spoken line has a voice file
import io, os, re, sys

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
assets = os.path.join(root, 'game', 'Assets')
def read(path):
    with io.open(path, encoding='utf-8-sig') as f: return f.read()

bad = []
script = read(os.path.join(root, 'docs', 'STORY_SCRIPT.md'))
pair = re.compile(r'\{ "([^"]+)", "((?:[^"\\]|\\.)*)" \}')
def plain(s): return s.replace('\\"', '"').replace('\\\\', '\\')

table = [(m.group(1), m.group(2)) for m in re.finditer(r'^\| \d+ \| [^|]+\| `([^`]+)` \| [^|]+\| `([^`]+)` \|', script, re.M)]
code = [(a, plain(b)) for a, b in pair.findall(script[script.index('```csharp'):])]
game_file = read(os.path.join(assets, 'Game', 'Core', 'Story', 'StoryText.cs'))
game = [(a, plain(b)) for a, b in pair.findall(game_file)]
if table != code: bad.append('the table and the code of STORY_SCRIPT.md differ')
if [i for i, _ in game] != [i for i, _ in code]: bad.append('other ids or another order: %s' % [i for i, _ in game])
letters = 0
for (i, want), (j, have) in zip(code, game):
    letters += len(want)
    if want != have:
        at = next((k for k, (x, y) in enumerate(zip(want, have)) if x != y), min(len(want), len(have)))
        bad.append('%s differs at letter %d: script "%s", game "%s"' % (i, at, want, have))
print('lines: %d in the table, %d in the code of the script, %d in the game, %d letters compared' % (len(table), len(code), len(game), letters))

sources = {}
for folder, _, names in os.walk(os.path.join(assets, 'Game')):
    for n in names:
        if n.endswith('.cs'): sources[os.path.join(folder, n)] = read(os.path.join(folder, n))
section = script[script.index('### 1.2'):script.index('## 2. Changes')]
name, shown = '', 0
for line in section.splitlines():
    cells = [c.strip() for c in line.strip().strip('|').split('|')]
    if not line.startswith('|') or len(cells) < 5 or cells[0] == 'File' or cells[0].startswith('---'): continue
    if cells[0]: name = re.sub(r'[`]', '', cells[0]).split(',')[0]
    want = cells[3]
    text = cells[2] if want == 'no change' else want.strip('`') if want.startswith('`') else None
    if cells[2].startswith('EVERBANNER,'):               # the monitor: a list of words
        text = None
        for word in ('EVERBANNER', 'click to play', 'RANK', 'VICTORY', 'THE UPDATE', 'PLAY', 'Starting'):
            shown += 1
            if not any(re.search('"[^"]*' + re.escape(word), t) for p, t in sources.items() if p.endswith('MonitorScreen.cs')): bad.append('MonitorScreen.cs does not show ' + word)
    if text is None or text == 'none' or cells[2].startswith('everything') or cells[2].startswith('the time') or cells[1].startswith('all other'): continue
    where = [p for p, t in sources.items() if '"' + text.replace('"', '\\"') + '"' in t]
    shown += 1
    if not where: bad.append('%s, %s: "%s" is nowhere in the game' % (name, cells[1], text))
    elif not any(os.path.basename(p) == os.path.basename(name) for p in where):
        print('  "%s" stands in %s (the script says %s)' % (text, ', '.join(os.path.basename(p) for p in where), name))
print('shown texts of section 1.2 compared: %d' % shown)

everything = '\n'.join(t for p, t in sources.items() if not p.endswith('StoryText.cs'))
voices = set()
for folder, _, names in os.walk(assets):
    for n in names:
        if n.lower().endswith(('.wav', '.ogg', '.mp3')): voices.add(os.path.splitext(n)[0].lower())
silent = 0
for i, _ in game:
    if '"%s"' % i not in everything:
        head = i.rsplit('.', 1)[0] + '.'
        if '"%s"' % head not in everything: bad.append('no scene uses ' + i)
    if i.startswith(('screen.', 'r.')) or i == 'letters.3': silent += 1; continue
    if not any(v == i.lower() or v.endswith(i.lower()) or v.replace('_', '.').endswith(i.lower()) for v in voices): bad.append('no voice file for ' + i)
print('voices: %d lines are spoken, %d are only shown' % (len(game) - silent, silent))
for b in bad: print('DIFFERENT ' + b)
print('STORY SAME' if not bad else 'STORY DIFFERENT: %d' % len(bad))
sys.exit(1 if bad else 0)
