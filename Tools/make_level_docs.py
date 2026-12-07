"""Generează Docs/Niveluri.md și Docs/Solutii_niveluri.md din Tools/levels.json (sursa unică a nivelurilor)."""
import json, os, sys
sys.path.insert(0, os.path.dirname(__file__))
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
d = json.load(open(os.path.join(ROOT, 'Tools', 'levels.json'), encoding='utf-8'))['levels']
ZONES = ['Zona 1 – Laboratorul', 'Zona 2 – Grădina tehnologică', 'Zona 3 – Centrala']
NAMES = {'F': 'Înainte', 'L': 'Stânga', 'R': 'Dreapta', 'J': 'Salt', 'I': 'Interacțiune', 'W': 'Așteaptă', 'P': 'Repetă'}
DIRS = {'N': 'nord (sus pe hartă)', 'E': 'est (dreapta)', 'S': 'sud (jos)', 'W': 'vest (stânga)'}
LEGEND = ("Legendă hartă: `S` start, `G` destinație, `.` podea, `#` zid/obstacol înalt, `_` gol, `~` apă, "
          "`e` celulă de energie, `o` obstacol jos (se poate sări peste el), `1 2 3` console, "
          "`A B C` porți închise (`a b c` deschise), `X Y Z` poduri retrase (`x y z` extinse), "
          "`L M N` lasere, `T U` teleportoare (perechi). Litera grupului leagă consola de mecanisme: 1→A/X, 2→B/Y, 3→C/Z.")

def cmds(l): return ', '.join(NAMES[c] for c in l['commands'])
def energy(l): return sum(r.count('e') for r in l['map'])
def lasers(l):
    if not l.get('lasers'): return '–'
    return '; '.join(f"{x['key']}: perioadă {x['period']}, activ {x['onSteps']} pas(i), decalaj {x['offset']}" for x in l['lasers'])

def expand(notation):
    """Notația (F R)x3 J → lista de pași executați."""
    out, i, toks = [], 0, notation.replace('(', ' ( ').replace(')', ' ) ').split()
    while i < len(toks):
        if toks[i] == '(':
            j = toks.index(')', i); body = toks[i+1:j]; n = int(toks[j+1][1:]); out += body * n; i = j + 2
        else: out.append(toks[i]); i += 1
    return out

def blocks(notation):
    toks = notation.replace('(', ' ( ').replace(')', ' ) ').split()
    n = 0
    for t in toks:
        if t == '(': n += 1
        elif t == ')' or t.startswith('x'): pass
        else: n += 1
    return n

def readable(notation):
    s = notation
    for k, v in NAMES.items():
        s = ' '.join(v if t == k else t for t in s.split())
    return s.replace('(', 'Repetă { ').replace(')x', ' } × ')

lv = ['# CodeBot – Descrierea nivelurilor', '',
      'Fișier generat de `Tools/make_level_docs.py` din `Tools/levels.json`. Soluțiile sunt în `Solutii_niveluri.md` (separat, pentru susținere).', '',
      LEGEND, '']
for l in d:
    lv += [f"## Nivelul {l['number']} – {l['title']}", '',
           f"- **Zonă:** {ZONES[l['zone']]}",
           f"- **Obiectiv:** {l['objective']}",
           f"- **Orientare inițială:** {DIRS[l.get('dir', 'E')]}",
           f"- **Comenzi disponibile:** {cmds(l)}" + (f" (noi: {', '.join(NAMES[c] for c in l['newCommands'])})" if l.get('newCommands') else ''),
           f"- **Celule de energie necesare:** {energy(l)}",
           f"- **Limită de blocuri:** {l['limit'] if l.get('limit') else 'fără limită'}",
           f"- **Lasere:** {lasers(l)}",
           f"- **Condiție de câștig:** robotul se oprește pe destinație după ce a colectat toate celulele de energie, fără să cadă și fără să atingă un laser activ.",
           f"- **Prezentare în joc:** {l['introduction']}",
           f"- **Indiciu (buton „Indiciu”):** {l['hint']}", '',
           '```', *l['map'], '```', '']
open(os.path.join(ROOT, 'Docs', 'Niveluri.md'), 'w', encoding='utf-8').write('\n'.join(lv))

so = ['# CodeBot – Soluțiile nivelurilor (pentru susținere)', '',
      '> Acest fișier NU face parte din joc și nu este afișat jucătorului. Soluțiile sunt verificate automat:',
      '> testul EditMode `LevelSolutionTests` (simulatorul logic) și testul PlayMode `SolutionWinsInRealScene`',
      '> (scena reală, cu coliziuni și trigger-e Unity). Pot exista și alte soluții corecte.', '',
      'Notație: `F` Înainte, `L` Stânga, `R` Dreapta, `J` Salt, `I` Interacțiune, `W` Așteaptă, `(…)xN` Repetă de N ori.', '',
      '| Nr. | Nivel | Soluție (notație) | Blocuri | Pași executați | Limită |', '|---|---|---|---|---|---|']
for l in d:
    s = l['solution']
    so.append(f"| {l['number']} | {l['title']} | `{s}` | {blocks(s)} | {len(expand(s))} | {l['limit'] or '–'} |")
so.append('')
for l in d:
    s = l['solution']
    so += [f"## Nivelul {l['number']} – {l['title']}", '', f"**Soluție:** {readable(s)}", '',
           f"Blocuri: {blocks(s)} · pași executați: {len(expand(s))}" + (f" · limită: {l['limit']}" if l.get('limit') else ''), '',
           '```', *l['map'], '```', '']
open(os.path.join(ROOT, 'Docs', 'Solutii_niveluri.md'), 'w', encoding='utf-8').write('\n'.join(so))
print('ok', len(d))
