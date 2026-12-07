#!/usr/bin/env python3
"""
CodeBot – unealtă de proiectare a nivelurilor (în afara Unity).

Oglindește regulile din Assets/CodeBot/Scripts/Core/GridSimulator.cs și caută,
prin BFS, programul liniar minim (fără Repetă) care câștigă un nivel.
Folosită doar la proiectarea puzzle-urilor; sursa de adevăr rămân testele Unity
(Assets/CodeBot/Tests/EditMode/LevelSolutionTests.cs).

Utilizare:  python3 Tools/level_solver.py [nr_nivel]
Hărțile sunt citite din Tools/levels.json (generat din aceleași definiții ca în Unity).
"""
import json, sys, os
from collections import deque

DIRS = {"N": (0, -1), "E": (1, 0), "S": (0, 1), "W": (-1, 0)}
ORDER = ["N", "E", "S", "W"]
TALL = set("#123ABC")          # zid, consolă, poartă închisă (verificat separat)
LOW = set("o")                 # obstacol jos: blochează mersul, se poate sări peste el


class Level:
    def __init__(self, d):
        self.rows = d["map"]
        self.h = len(self.rows)
        self.w = max(len(r) for r in self.rows)
        self.cmds = d["commands"]
        self.dir0 = d["dir"]
        self.lasers = {l["key"]: (l["period"], l["onSteps"], l["offset"]) for l in d.get("lasers", [])}
        self.energy = []
        self.tele = {}
        for y, r in enumerate(self.rows):
            for x, c in enumerate(r):
                if c == "S": self.start = (x, y)
                if c == "G": self.goal = (x, y)
                if c == "e": self.energy.append((x, y))
                if c in "TU": self.tele.setdefault(c, []).append((x, y))
        self.partner = {}
        for k, v in self.tele.items():
            assert len(v) == 2, "teleporter needs pair"
            self.partner[v[0]] = v[1]; self.partner[v[1]] = v[0]

    def ch(self, p):
        x, y = p
        if 0 <= y < self.h and 0 <= x < len(self.rows[y]): return self.rows[y][x]
        return "_"

    def group_of(self, c):
        return {"1": 0, "2": 1, "3": 2, "A": 0, "B": 1, "C": 2, "a": 0, "b": 1, "c": 2,
                "X": 0, "Y": 1, "Z": 2, "x": 0, "y": 1, "z": 2}.get(c)

    def gate_closed(self, c, g):
        # A/B/C închise inițial; a/b/c deschise inițial; fiecare comutare le inversează
        if c in "ABC": return not (g >> self.group_of(c) & 1)
        if c in "abc": return bool(g >> self.group_of(c) & 1)
        return False

    def bridge_up(self, c, g):
        if c in "XYZ": return bool(g >> self.group_of(c) & 1)
        if c in "xyz": return not (g >> self.group_of(c) & 1)
        return False

    def kind(self, p, g):
        c = self.ch(p)
        if c in "#": return "tall"
        if c in "123": return "console"
        if c in "ABCabc": return "tall" if self.gate_closed(c, g) else "floor"
        if c in "XYZxyz": return "floor" if self.bridge_up(c, g) else "hole"
        if c in "_~ ": return "hole"
        if c in LOW: return "low"
        return "floor"

    def laser_on(self, p, t):
        c = self.ch(p)
        if c in self.lasers:
            per, on, off = self.lasers[c]
            return ((t + off) % per) < on
        return False


def step(L, st, cmd):
    (x, y), d, col, g, t = st
    t2 = t + 1
    pos = (x, y)
    dx, dy = DIRS[d]
    occ = [pos]
    res = None
    if cmd == "L": d = ORDER[(ORDER.index(d) + 3) % 4]
    elif cmd == "R": d = ORDER[(ORDER.index(d) + 1) % 4]
    elif cmd == "W": pass
    elif cmd == "I":
        f = (x + dx, y + dy)
        if L.kind(f, g) == "console":
            grp = L.group_of(L.ch(f))
            ng = g ^ (1 << grp)
            # poarta nu se închide peste robot
            if L.ch(pos) in "ABCabc" and L.gate_closed(L.ch(pos), ng): ng = g
            g = ng
            if L.kind(pos, g) == "hole": res = "fall"
    elif cmd == "F":
        f = (x + dx, y + dy)
        k = L.kind(f, g)
        if k in ("tall", "console", "low"): res = "bump"
        else:
            pos = f; occ.append(f)
            if k == "hole": res = "fall"
    elif cmd == "J":
        m = (x + dx, y + dy); f = (x + 2 * dx, y + 2 * dy)
        km, kf = L.kind(m, g), L.kind(f, g)
        if km in ("tall", "console"): res = "bump"
        elif kf in ("tall", "console", "low"): res = "bump"
        else:
            occ += [m, f]; pos = f
            if kf == "hole": res = "fall"
    if res is None and cmd in "FJ" and pos in L.partner:
        pos = L.partner[pos]; occ.append(pos)
    # Regula laserelor (identică cu GridSimulator.cs):
    # 1) în timpul mișcării laserele au starea de la pasul anterior (t): celulele
    #    parcurse (fără cea de plecare) nu pot fi lasere active;
    # 2) la final laserele trec în starea t2: celula finală nu poate fi laser activ.
    if res is None or res == "fall":
        if any(L.laser_on(p, t) for p in occ[1:]): res = "laser"
        elif res is None and L.laser_on(pos, t2): res = "laser"
    if res: return None, res
    if pos in L.energy:
        col |= 1 << L.energy.index(pos)
    st2 = (pos, d, col, g, t2)
    if pos == L.goal and col == (1 << len(L.energy)) - 1: return st2, "win"
    return st2, None


def lcm_lasers(L):
    from math import lcm
    v = 1
    for per, _, _ in L.lasers.values(): v = lcm(v, per)
    return v


def solve(L, max_depth=60):
    s0 = (L.start, L.dir0, 0, 0, 0)
    P = lcm_lasers(L)
    key = lambda s: (s[0], s[1], s[2], s[3], s[4] % P)
    q = deque([(s0, [])]); seen = {key(s0)}
    while q:
        s, path = q.popleft()
        if len(path) >= max_depth: continue
        for c in L.cmds:
            if c == "P": continue  # Repetă nu e primitivă
            s2, r = step(L, s, c)
            if r == "win": return path + [c]
            if s2 is None: continue
            k = key(s2)
            if k in seen: continue
            seen.add(k); q.append((s2, path + [c]))
    return None


def run(L, prog):
    s = (L.start, L.dir0, 0, 0, 0)
    for i, c in enumerate(prog):
        s, r = step(L, s, c)
        if r: return r, i + 1
    return "incomplete", len(prog)


def expand(src):
    """'F R (F L)x3 F' -> listă primitive"""
    out = []; toks = src.replace("(", " ( ").replace(")", " ) ").split(); i = 0
    while i < len(toks):
        if toks[i] == "(":
            j = toks.index(")", i); n = int(toks[j + 1][1:])
            out += toks[i + 1:j] * n; i = j + 2
        else: out.append(toks[i]); i += 1
    return out


def blocks(src):
    toks = src.replace("(", " ( ").replace(")", " ) ").split()
    n = 0; inrep = False
    for t in toks:
        if t == "(": n += 1; inrep = True
        elif t == ")": inrep = False
        elif t.startswith("x") and t[1:].isdigit(): pass
        else: n += 1
    return n


if __name__ == "__main__":
    data = json.load(open(os.path.join(os.path.dirname(__file__), "levels.json")))["levels"]
    sel = [int(a) for a in sys.argv[1:]] or range(1, len(data) + 1)
    for i in sel:
        d = data[i - 1]; L = Level(d)
        best = solve(L)
        line = f"L{i:02d} {d['title'][:28]:28s} BFS min={len(best) if best else None}"
        if best:
            line += "  " + "".join(best)
            if "-v" in sys.argv[0:0] or os.environ.get("TRACE"):
                st=(L.start,L.dir0,0,0,0); tr=[]
                for c in best:
                    st,r=step(L,st,c); tr.append(f"{c}->{st[0] if st else r}{st[1] if st else ''}")
                line += "\n     " + " ".join(tr)
        sol = d.get("solution")
        if sol:
            r = run(L, expand(sol))
            line += f"\n     sol: {r}  pași={len(expand(sol))} blocuri={blocks(sol)} limită={d.get('limit')}"
            # verifică și că fără energie nu se câștigă (destinația blocată)
        print(line)
