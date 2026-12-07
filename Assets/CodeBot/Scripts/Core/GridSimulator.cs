using System.Collections.Generic;
using UnityEngine;

namespace CodeBot.Core
{
    public enum StepResult { Continue, Win, Fail }

    public enum FailReason
    {
        None,
        Obstacle,      // a mers într-un zid / poartă închisă / consolă / obstacol
        JumpBlocked,   // saltul ar trece printr-un zid sau o poartă închisă
        Fall,          // a căzut în gol
        Water,         // a căzut în apă
        Laser,         // atins de un laser activ
        NotAtGoal,     // programul s-a terminat departe de destinație
        Incomplete     // a ajuns la destinație fără toate celulele de energie
    }

    /// <summary>Evenimentele produse de un pas; vizualizarea le redă în ordine.</summary>
    public enum SimEventType
    {
        Moved,          // Cell = destinația
        Jumped,         // Cell = destinația, Cell2 = celula sărită
        Turned,
        Waited,
        Interacted,     // Cell = consola, Group = grupul comutat
        InteractNothing,// nu există consolă în față (pasul se consumă)
        InteractRefused,// consola nu se poate activa: poarta s-ar închide peste robot
        Collected,      // Cell = celula de energie, Index = indexul celulei
        Teleported,     // Cell = teleportorul de plecare, Cell2 = cel de sosire
        GoalReached,    // câștig
        GoalLocked,     // pe destinație, dar lipsesc celule de energie
        Bump,           // Cell = celula care a blocat
        Fall,           // Cell = celula în care a căzut
        LaserHit        // Cell = celula laserului
    }

    public struct SimEvent
    {
        public SimEventType Type;
        public Vector2Int Cell;
        public Vector2Int Cell2;
        public int Group;
        public int Index;

        public SimEvent(SimEventType type, Vector2Int cell, Vector2Int cell2 = default, int group = -1, int index = -1)
        {
            Type = type; Cell = cell; Cell2 = cell2; Group = group; Index = index;
        }

        public override string ToString() => $"{Type}@{Cell}";
    }

    /// <summary>Rezultatul complet al unui pas de simulare.</summary>
    public class StepOutcome
    {
        public CommandType Command;
        public Vector2Int FromPos;
        public Direction FromDir;
        public Vector2Int ToPos;
        public Direction ToDir;
        /// <summary>Timpul simulării înainte și după pas (t, t+1). Laserele folosesc aceste valori.</summary>
        public int TimeBefore;
        public int TimeAfter;
        public StepResult Result;
        public FailReason Reason;
        public readonly List<SimEvent> Events = new List<SimEvent>();

        public bool Has(SimEventType t)
        {
            foreach (var e in Events) if (e.Type == t) return true;
            return false;
        }

        public bool TryGet(SimEventType t, out SimEvent ev)
        {
            foreach (var e in Events) if (e.Type == t) { ev = e; return true; }
            ev = default; return false;
        }
    }

    /// <summary>
    /// Simularea discretă a regulilor CodeBot. Este sursa de adevăr pentru rezultat:
    /// aceeași secvență de comenzi din aceeași stare inițială dă mereu același rezultat,
    /// indiferent de viteza animațiilor sau de pauze.
    ///
    /// Reguli de timp:
    ///   - fiecare comandă simplă consumă exact un pas (t crește cu 1);
    ///   - în timpul mișcării laserele păstrează starea de la pasul anterior (t);
    ///     robotul nu are voie să intre / să sară printr-un laser activ;
    ///   - la finalul pasului laserele trec în starea t+1; dacă laserul se aprinde
    ///     pe celula robotului, robotul este lovit.
    /// </summary>
    public class GridSimulator
    {
        public LevelLayout Layout { get; }
        public Vector2Int Position { get; private set; }
        public Direction Facing { get; private set; }
        public int Time { get; private set; }
        public bool Finished { get; private set; }
        public StepResult FinalResult { get; private set; } = StepResult.Continue;

        private readonly bool[] _collected;
        private readonly bool[] _groupToggled = new bool[LevelLayout.GroupCount];

        public GridSimulator(LevelLayout layout)
        {
            Layout = layout;
            _collected = new bool[layout.EnergyCells.Count];
            Reset();
        }

        public void Reset()
        {
            Position = Layout.Start;
            Facing = Layout.StartDirection;
            Time = 0;
            Finished = false;
            FinalResult = StepResult.Continue;
            for (int i = 0; i < _collected.Length; i++) _collected[i] = false;
            for (int i = 0; i < _groupToggled.Length; i++) _groupToggled[i] = false;
        }

        public int CollectedCount
        {
            get { int n = 0; foreach (var c in _collected) if (c) n++; return n; }
        }

        public int EnergyTotal => _collected.Length;
        public bool AllCollected => CollectedCount == EnergyTotal;
        public bool IsCollected(int index) => _collected[index];
        public bool IsGroupToggled(int group) => group >= 0 && group < _groupToggled.Length && _groupToggled[group];

        // ---------- starea mecanismelor ----------

        /// <summary>Poarta e deschisă? (starea inițială inversată de fiecare comutare a grupului).</summary>
        public bool IsGateOpen(Vector2Int p) => IsGateOpen(Layout[p], _groupToggled);

        public bool IsBridgeExtended(Vector2Int p) => IsBridgeExtended(Layout[p], _groupToggled);

        private static bool IsGateOpen(Cell c, bool[] toggled) => c.InitiallyActive ^ toggled[c.Group];
        private static bool IsBridgeExtended(Cell c, bool[] toggled) => c.InitiallyActive ^ toggled[c.Group];

        public bool IsLaserActive(Vector2Int p, int t)
        {
            var c = Layout[p];
            return c.LaserIndex >= 0 && Layout.Lasers[c.LaserIndex].IsActiveAt(t);
        }

        private enum Passability { Walkable, Hole, Tall, Low }

        /// <summary>Clasifică celula pentru mișcare, ținând cont de starea porților și podurilor.</summary>
        private Passability Classify(Vector2Int p, bool[] toggled)
        {
            if (!Layout.InBounds(p)) return Passability.Hole;
            var c = Layout[p];
            switch (c.Kind)
            {
                case CellKind.Wall:
                case CellKind.Console: return Passability.Tall;
                case CellKind.Void:
                case CellKind.Water: return Passability.Hole;
                case CellKind.LowObstacle: return Passability.Low;
                case CellKind.Gate: return IsGateOpen(c, toggled) ? Passability.Walkable : Passability.Tall;
                case CellKind.Bridge: return IsBridgeExtended(c, toggled) ? Passability.Walkable : Passability.Hole;
                default: return Passability.Walkable;
            }
        }

        private FailReason FallReasonFor(Vector2Int p)
        {
            if (Layout.InBounds(p) && Layout[p].Kind == CellKind.Water) return FailReason.Water;
            return FailReason.Fall;
        }

        // ---------- pasul de simulare ----------

        public StepOutcome Step(CommandType cmd)
        {
            var o = new StepOutcome
            {
                Command = cmd,
                FromPos = Position,
                FromDir = Facing,
                TimeBefore = Time,
                TimeAfter = Time + 1,
                Result = StepResult.Continue
            };

            if (Finished || !CommandInfo.IsPrimitive(cmd))
            {
                o.ToPos = Position; o.ToDir = Facing;
                return o;
            }

            Vector2Int pos = Position;
            Direction dir = Facing;
            Vector2Int forward = dir.ToOffset();
            // celulele prin care trece robotul în timpul mișcării (fără celula de plecare)
            var path = new List<Vector2Int>(3);
            FailReason fail = FailReason.None;
            Vector2Int failCell = pos;
            bool moved = false;

            switch (cmd)
            {
                case CommandType.TurnLeft:
                    dir = dir.TurnLeft();
                    o.Events.Add(new SimEvent(SimEventType.Turned, pos));
                    break;

                case CommandType.TurnRight:
                    dir = dir.TurnRight();
                    o.Events.Add(new SimEvent(SimEventType.Turned, pos));
                    break;

                case CommandType.Wait:
                    o.Events.Add(new SimEvent(SimEventType.Waited, pos));
                    break;

                case CommandType.Interact:
                {
                    Vector2Int front = pos + forward;
                    var fc = Layout[front];
                    if (Layout.InBounds(front) && fc.Kind == CellKind.Console)
                    {
                        var next = (bool[])_groupToggled.Clone();
                        next[fc.Group] = !next[fc.Group];
                        var here = Layout[pos];
                        // O poartă nu se închide peste robot: consola refuză comutarea.
                        if (here.Kind == CellKind.Gate && here.Group == fc.Group && !IsGateOpen(here, next))
                        {
                            o.Events.Add(new SimEvent(SimEventType.InteractRefused, front, group: fc.Group));
                        }
                        else
                        {
                            _groupToggled[fc.Group] = next[fc.Group];
                            o.Events.Add(new SimEvent(SimEventType.Interacted, front, group: fc.Group));
                            // un pod retras chiar sub robot îl face să cadă
                            if (Classify(pos, _groupToggled) == Passability.Hole)
                            {
                                fail = FallReasonFor(pos); failCell = pos;
                            }
                        }
                    }
                    else
                    {
                        o.Events.Add(new SimEvent(SimEventType.InteractNothing, front));
                    }
                    break;
                }

                case CommandType.Forward:
                {
                    Vector2Int target = pos + forward;
                    var k = Classify(target, _groupToggled);
                    if (k == Passability.Tall || k == Passability.Low)
                    {
                        fail = FailReason.Obstacle; failCell = target;
                        o.Events.Add(new SimEvent(SimEventType.Bump, target));
                    }
                    else
                    {
                        pos = target; moved = true; path.Add(target);
                        o.Events.Add(new SimEvent(SimEventType.Moved, target));
                        if (k == Passability.Hole) { fail = FallReasonFor(target); failCell = target; }
                    }
                    break;
                }

                case CommandType.Jump:
                {
                    Vector2Int mid = pos + forward;
                    Vector2Int target = pos + forward * 2;
                    var km = Classify(mid, _groupToggled);
                    var kt = Classify(target, _groupToggled);
                    if (km == Passability.Tall)
                    {
                        fail = FailReason.JumpBlocked; failCell = mid;
                        o.Events.Add(new SimEvent(SimEventType.Bump, mid));
                    }
                    else if (kt == Passability.Tall || kt == Passability.Low)
                    {
                        fail = FailReason.Obstacle; failCell = target;
                        o.Events.Add(new SimEvent(SimEventType.Bump, target));
                    }
                    else
                    {
                        pos = target; moved = true;
                        path.Add(mid); path.Add(target);
                        o.Events.Add(new SimEvent(SimEventType.Jumped, target, mid));
                        if (kt == Passability.Hole) { fail = FallReasonFor(target); failCell = target; }
                    }
                    break;
                }
            }

            // Teleportare: doar după o mișcare (Înainte/Salt) încheiată pe un teleportor.
            if (fail == FailReason.None && moved && Layout.TryGetTeleportPartner(pos, out var partner))
            {
                o.Events.Add(new SimEvent(SimEventType.Teleported, pos, partner));
                pos = partner;
                path.Add(partner);
            }

            // Lasere (1): în timpul mișcării laserele au starea de la timpul t.
            if (fail == FailReason.None || fail == FailReason.Fall || fail == FailReason.Water)
            {
                foreach (var p in path)
                {
                    if (IsLaserActive(p, o.TimeBefore))
                    {
                        fail = FailReason.Laser; failCell = p;
                        pos = p; // robotul se oprește în fascicul
                        break;
                    }
                }
            }
            // Lasere (2): la finalul pasului laserele trec în starea t+1.
            if (fail == FailReason.None && IsLaserActive(pos, o.TimeAfter))
            {
                fail = FailReason.Laser; failCell = pos;
            }

            Time = o.TimeAfter;
            Position = pos;
            Facing = dir;
            o.ToPos = pos;
            o.ToDir = dir;

            if (fail != FailReason.None)
            {
                switch (fail)
                {
                    case FailReason.Laser: o.Events.Add(new SimEvent(SimEventType.LaserHit, failCell)); break;
                    case FailReason.Fall:
                    case FailReason.Water: o.Events.Add(new SimEvent(SimEventType.Fall, failCell)); break;
                }
                o.Result = StepResult.Fail;
                o.Reason = fail;
                Finished = true;
                FinalResult = StepResult.Fail;
                return o;
            }

            // Colectare: o singură dată pe încercare, doar pe celula unde se termină pasul.
            int ei = Layout.EnergyCells.IndexOf(pos);
            if (ei >= 0 && !_collected[ei])
            {
                _collected[ei] = true;
                o.Events.Add(new SimEvent(SimEventType.Collected, pos, index: ei));
            }

            // Destinația validează câștigul doar cu toate obiectivele îndeplinite.
            if (pos == Layout.Goal)
            {
                if (AllCollected)
                {
                    o.Events.Add(new SimEvent(SimEventType.GoalReached, pos));
                    o.Result = StepResult.Win;
                    Finished = true;
                    FinalResult = StepResult.Win;
                }
                else
                {
                    o.Events.Add(new SimEvent(SimEventType.GoalLocked, pos));
                }
            }
            return o;
        }

        /// <summary>
        /// Apelată când programul s-a terminat fără câștig: stabilește motivul eșecului.
        /// </summary>
        public FailReason EndOfProgramReason()
        {
            if (FinalResult == StepResult.Win) return FailReason.None;
            return Position == Layout.Goal ? FailReason.Incomplete : FailReason.NotAtGoal;
        }

        /// <summary>Rulează rapid un program întreg (folosit de teste și de verificarea nivelurilor).</summary>
        public static RunReport Run(LevelLayout layout, ProgramModel program)
        {
            var sim = new GridSimulator(layout);
            var steps = ProgramCompiler.Compile(program);
            var report = new RunReport();
            foreach (var s in steps)
            {
                var o = sim.Step(s.Command);
                report.StepsExecuted++;
                report.Outcomes.Add(o);
                if (o.Result == StepResult.Win) { report.Result = StepResult.Win; break; }
                if (o.Result == StepResult.Fail) { report.Result = StepResult.Fail; report.Reason = o.Reason; break; }
            }
            if (report.Result == StepResult.Continue)
            {
                report.Result = StepResult.Fail;
                report.Reason = sim.EndOfProgramReason();
            }
            report.Collected = sim.CollectedCount;
            report.FinalPosition = sim.Position;
            return report;
        }
    }

    public class RunReport
    {
        public StepResult Result = StepResult.Continue;
        public FailReason Reason = FailReason.None;
        public int StepsExecuted;
        public int Collected;
        public Vector2Int FinalPosition;
        public readonly List<StepOutcome> Outcomes = new List<StepOutcome>();
    }
}
