using System;
using System.Collections.Generic;

namespace CodeBot.Core
{
    /// <summary>Un bloc din programul vizual. Doar RepeatStart folosește <see cref="RepeatCount"/>.</summary>
    [Serializable]
    public struct ProgramBlock
    {
        public CommandType Type;
        public int RepeatCount;

        public ProgramBlock(CommandType type, int repeatCount = 0)
        {
            Type = type;
            RepeatCount = type == CommandType.RepeatStart ? Clamp(repeatCount <= 0 ? ProgramModel.DefaultRepeat : repeatCount) : 0;
        }

        internal static int Clamp(int n) => Math.Max(ProgramModel.MinRepeat, Math.Min(ProgramModel.MaxRepeat, n));
    }

    /// <summary>Rezultatul validării programului înainte de execuție.</summary>
    public readonly struct ValidationResult
    {
        public readonly bool IsValid;
        public readonly string Message;
        /// <summary>Indexul blocului care a produs eroarea (-1 dacă nu se aplică).</summary>
        public readonly int BlockIndex;

        public ValidationResult(bool ok, string message, int index)
        {
            IsValid = ok; Message = message; BlockIndex = index;
        }

        public static ValidationResult Ok => new ValidationResult(true, "", -1);
        public static ValidationResult Error(string msg, int index = -1) => new ValidationResult(false, msg, index);
    }

    /// <summary>
    /// Programul construit de jucător: o listă ordonată de blocuri.
    /// Clasa nu știe nimic despre interfață; UI-ul doar apelează metodele și ascultă evenimentul Changed.
    ///
    /// Numărarea blocurilor (pentru limita nivelului):
    ///   - fiecare comandă simplă (Înainte, Stânga, ...) = 1 bloc;
    ///   - un grup „Repetă” (început + sfârșit) = 1 bloc, indiferent de numărul de repetări;
    ///   - comenzile din interiorul grupului se numără fiecare o dată.
    /// </summary>
    public class ProgramModel
    {
        public const int MinRepeat = 2;
        public const int MaxRepeat = 5;
        public const int DefaultRepeat = 2;
        /// <summary>Limita de siguranță pentru pașii executați după desfacerea repetărilor.</summary>
        public const int MaxExecutedSteps = 200;
        /// <summary>Limita fizică a listei (indiferent de nivel) ca UI-ul să rămână utilizabil.</summary>
        public const int MaxBlocks = 60;

        private readonly List<ProgramBlock> _blocks = new List<ProgramBlock>();

        public event Action Changed;

        public IReadOnlyList<ProgramBlock> Blocks => _blocks;
        public int Count => _blocks.Count;

        public ProgramBlock this[int i] => _blocks[i];

        /// <summary>Numărul de blocuri care contează pentru limita nivelului (vezi comentariul clasei).</summary>
        public int CountedBlocks
        {
            get
            {
                int n = 0;
                foreach (var b in _blocks)
                    if (b.Type != CommandType.RepeatEnd) n++;
                return n;
            }
        }

        /// <summary>
        /// Inserează un bloc. index = -1 înseamnă la final.
        /// Returnează indexul unde a fost pus blocul sau -1 dacă lista e plină.
        /// </summary>
        public int Insert(CommandType type, int index = -1)
        {
            if (_blocks.Count >= MaxBlocks) return -1;
            if (index < 0 || index > _blocks.Count) index = _blocks.Count;
            _blocks.Insert(index, new ProgramBlock(type));
            Changed?.Invoke();
            return index;
        }

        public void Add(CommandType type) => Insert(type);

        public bool RemoveAt(int index)
        {
            if (index < 0 || index >= _blocks.Count) return false;
            _blocks.RemoveAt(index);
            Changed?.Invoke();
            return true;
        }

        public bool RemoveLast() => RemoveAt(_blocks.Count - 1);

        public void Clear()
        {
            if (_blocks.Count == 0) return;
            _blocks.Clear();
            Changed?.Invoke();
        }

        /// <summary>Schimbă numărul de repetări al unui bloc RepeatStart (limitat la 2–5).</summary>
        public bool SetRepeatCount(int index, int count)
        {
            if (index < 0 || index >= _blocks.Count) return false;
            var b = _blocks[index];
            if (b.Type != CommandType.RepeatStart) return false;
            int clamped = ProgramBlock.Clamp(count);
            if (clamped == b.RepeatCount) return false;
            b.RepeatCount = clamped;
            _blocks[index] = b;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Înlocuiește tot programul (folosit de teste și de reîncărcare).</summary>
        public void SetBlocks(IEnumerable<ProgramBlock> blocks)
        {
            _blocks.Clear();
            _blocks.AddRange(blocks);
            Changed?.Invoke();
        }

        /// <summary>
        /// Adâncimea de indentare a fiecărui bloc (0 sau 1), folosită de UI pentru a desena grupul.
        /// Calculată tolerant: funcționează și pe programe încă invalide (în curs de editare).
        /// </summary>
        public int IndentOf(int index)
        {
            int depth = 0;
            for (int i = 0; i < index && i < _blocks.Count; i++)
            {
                if (_blocks[i].Type == CommandType.RepeatStart) depth = 1;
                else if (_blocks[i].Type == CommandType.RepeatEnd) depth = 0;
            }
            if (index < _blocks.Count && _blocks[index].Type == CommandType.RepeatEnd) depth = 0;
            return depth;
        }

        /// <summary>True dacă ultimul „Repetă” deschis nu a fost încă închis.</summary>
        public bool HasOpenRepeat
        {
            get
            {
                bool open = false;
                foreach (var b in _blocks)
                {
                    if (b.Type == CommandType.RepeatStart) open = true;
                    else if (b.Type == CommandType.RepeatEnd) open = false;
                }
                return open;
            }
        }

        /// <summary>
        /// Verifică structura programului: grupuri „Repetă” complete, neimbricate și nevide,
        /// comenzi permise de nivel și limita de blocuri.
        /// </summary>
        public ValidationResult Validate(CommandSet allowed, int blockLimit)
        {
            if (_blocks.Count == 0)
                return ValidationResult.Error("Programul este gol. Adaugă cel puțin o comandă.");

            int openIndex = -1;
            int insideCount = 0;
            for (int i = 0; i < _blocks.Count; i++)
            {
                var b = _blocks[i];
                if ((allowed & CommandInfo.ToSet(b.Type)) == 0)
                    return ValidationResult.Error($"Comanda „{CommandInfo.Label(b.Type)}” nu este disponibilă în acest nivel.", i);

                switch (b.Type)
                {
                    case CommandType.RepeatStart:
                        if (openIndex >= 0)
                            return ValidationResult.Error("Nu poți pune un „Repetă” în interiorul altui „Repetă”. Închide mai întâi grupul.", i);
                        if (b.RepeatCount < MinRepeat || b.RepeatCount > MaxRepeat)
                            return ValidationResult.Error($"Numărul de repetări trebuie să fie între {MinRepeat} și {MaxRepeat}.", i);
                        openIndex = i;
                        insideCount = 0;
                        break;
                    case CommandType.RepeatEnd:
                        if (openIndex < 0)
                            return ValidationResult.Error("„Sfârșit repetare” nu are un „Repetă” pereche înaintea lui.", i);
                        if (insideCount == 0)
                            return ValidationResult.Error("Grupul „Repetă” este gol. Pune cel puțin o comandă între început și sfârșit.", openIndex);
                        openIndex = -1;
                        break;
                    default:
                        if (openIndex >= 0) insideCount++;
                        break;
                }
            }
            if (openIndex >= 0)
                return ValidationResult.Error("Grupul „Repetă” nu este închis. Adaugă „Sfârșit repetare”.", openIndex);

            if (blockLimit > 0 && CountedBlocks > blockLimit)
                return ValidationResult.Error($"Programul are {CountedBlocks} blocuri, dar limita nivelului este {blockLimit}.");

            if (ProgramCompiler.CountExecutedSteps(this) > MaxExecutedSteps)
                return ValidationResult.Error($"Programul ar executa peste {MaxExecutedSteps} de pași. Simplifică-l.");

            return ValidationResult.Ok;
        }
    }
}
