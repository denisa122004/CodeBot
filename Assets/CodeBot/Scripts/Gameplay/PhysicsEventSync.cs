using System;
using System.Collections.Generic;
using CodeBot.Core;
using UnityEngine;

namespace CodeBot.Gameplay
{
    /// <summary>
    /// Sincronizarea dintre logica discretă (GridSimulator) și fizica Unity.
    ///
    /// La începutul fiecărui pas, simulatorul spune CE trebuie să se întâmple (ex. „colectează celula (3,1)”).
    /// Evenimentul este înregistrat ca „așteptat”. Apoi robotul se mișcă în scenă, iar coliziunile și
    /// trigger-ele reale (OnTriggerEnter, Raycast) RAPORTEAZĂ evenimentul. Doar evenimentele așteptate
    /// sunt acceptate – un trigger atins accidental (de ex. la resetare sau când robotul sare peste o
    /// celulă) este ignorat, deci nu pot exista colectări duble.
    ///
    /// Dacă, din motive fizice (ex. un frame foarte lent), un trigger nu se declanșează la timp,
    /// evenimentul se aplică la finalul pasului ca rezervă și se contorizează în <see cref="FallbackCount"/>
    /// (testele PlayMode verifică faptul că acest contor rămâne 0).
    /// </summary>
    public class PhysicsEventSync
    {
        private struct Pending
        {
            public SimEvent Event;
            public bool Done;
        }

        private readonly List<Pending> _pending = new List<Pending>();

        /// <summary>Apelat o singură dată pentru fiecare eveniment aplicat (viaPhysics = true dacă a venit din fizică).</summary>
        public event Action<SimEvent, bool> Applied;

        public int FallbackCount { get; private set; }
        public int PhysicsCount { get; private set; }

        /// <summary>Evenimentele care sunt livrate de fizică (restul se aplică direct de prezentare).</summary>
        public static bool IsPhysical(SimEventType t)
        {
            switch (t)
            {
                case SimEventType.Collected:
                case SimEventType.GoalReached:
                case SimEventType.LaserHit:
                case SimEventType.Fall:
                case SimEventType.Bump:
                case SimEventType.Teleported:
                case SimEventType.Interacted:
                    return true;
                default:
                    return false;
            }
        }

        public void Begin(StepOutcome outcome)
        {
            _pending.Clear();
            foreach (var e in outcome.Events)
                if (IsPhysical(e.Type)) _pending.Add(new Pending { Event = e });
        }

        /// <summary>Golește lista: după aceasta, niciun trigger nu mai este acceptat (ex. la resetare).</summary>
        public void Clear() => _pending.Clear();

        public void ResetCounters()
        {
            FallbackCount = 0;
            PhysicsCount = 0;
        }

        /// <summary>
        /// Raportare din fizică. <paramref name="cell"/> null = orice celulă (ex. zona de cădere).
        /// Returnează true dacă evenimentul era așteptat și a fost aplicat acum.
        /// </summary>
        public bool Report(SimEventType type, Vector2Int? cell)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.Done || p.Event.Type != type) continue;
                if (cell.HasValue && p.Event.Cell != cell.Value) continue;
                p.Done = true;
                _pending[i] = p;
                PhysicsCount++;
                Applied?.Invoke(p.Event, true);
                return true;
            }
            return false;
        }

        public bool IsDone(SimEventType type)
        {
            foreach (var p in _pending)
                if (p.Event.Type == type) return p.Done;
            return true; // nu era așteptat
        }

        public bool IsPending(SimEventType type)
        {
            foreach (var p in _pending)
                if (p.Event.Type == type && !p.Done) return true;
            return false;
        }

        public bool AllDone
        {
            get
            {
                foreach (var p in _pending) if (!p.Done) return false;
                return true;
            }
        }

        /// <summary>Aplică evenimentele unui anumit tip rămase neconfirmate (rezervă).</summary>
        public void Force(SimEventType type)
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.Done || p.Event.Type != type) continue;
                p.Done = true;
                _pending[i] = p;
                FallbackCount++;
                Debug.LogWarning($"[CodeBot] Evenimentul {p.Event} nu a fost confirmat de fizică; aplicat ca rezervă.");
                Applied?.Invoke(p.Event, false);
            }
        }

        /// <summary>Aplică toate evenimentele rămase neconfirmate (rezervă).</summary>
        public void ForceAll()
        {
            for (int i = 0; i < _pending.Count; i++)
            {
                var p = _pending[i];
                if (p.Done) continue;
                p.Done = true;
                _pending[i] = p;
                FallbackCount++;
                Debug.LogWarning($"[CodeBot] Evenimentul {p.Event} nu a fost confirmat de fizică; aplicat ca rezervă.");
                Applied?.Invoke(p.Event, false);
            }
        }
    }
}
