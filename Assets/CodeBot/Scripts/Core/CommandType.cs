using System;

namespace CodeBot.Core
{
    /// <summary>
    /// Blocurile pe care jucătorul le poate pune în program.
    /// RepeatStart / RepeatEnd delimitează grupul „Repetă”; ele nu consumă pași de simulare.
    /// </summary>
    public enum CommandType
    {
        Forward = 0,
        TurnLeft = 1,
        TurnRight = 2,
        Jump = 3,
        Interact = 4,
        Wait = 5,
        RepeatStart = 6,
        RepeatEnd = 7
    }

    /// <summary>Comenzile deblocate într-un nivel (mască de biți, ușor de configurat în inspector).</summary>
    [Flags]
    public enum CommandSet
    {
        None = 0,
        Forward = 1 << 0,
        TurnLeft = 1 << 1,
        TurnRight = 1 << 2,
        Jump = 1 << 3,
        Interact = 1 << 4,
        Wait = 1 << 5,
        Repeat = 1 << 6,
        All = Forward | TurnLeft | TurnRight | Jump | Interact | Wait | Repeat
    }

    public static class CommandInfo
    {
        /// <summary>Etichetă scurtă, în română, afișată pe blocuri și butoane.</summary>
        public static string Label(CommandType t)
        {
            switch (t)
            {
                case CommandType.Forward: return "Înainte";
                case CommandType.TurnLeft: return "Stânga";
                case CommandType.TurnRight: return "Dreapta";
                case CommandType.Jump: return "Salt";
                case CommandType.Interact: return "Interacțiune";
                case CommandType.Wait: return "Așteaptă";
                case CommandType.RepeatStart: return "Repetă";
                case CommandType.RepeatEnd: return "Sfârșit repetare";
                default: return t.ToString();
            }
        }

        /// <summary>Explicație completă, folosită în tutorial și în bara de stare.</summary>
        public static string Description(CommandType t)
        {
            switch (t)
            {
                case CommandType.Forward: return "Robotul avansează o celulă în direcția în care privește.";
                case CommandType.TurnLeft: return "Robotul se rotește pe loc cu 90° spre stânga.";
                case CommandType.TurnRight: return "Robotul se rotește pe loc cu 90° spre dreapta.";
                case CommandType.Jump: return "Robotul sare peste celula din față și aterizează două celule mai departe. Nu poate sări peste ziduri sau porți închise.";
                case CommandType.Interact: return "Robotul activează consola aflată exact în fața lui.";
                case CommandType.Wait: return "Robotul stă pe loc un pas. Laserele își continuă ritmul.";
                case CommandType.RepeatStart: return "Începe un grup de comenzi care se repetă de 2–5 ori.";
                case CommandType.RepeatEnd: return "Închide grupul „Repetă”.";
                default: return "";
            }
        }

        /// <summary>Flag-ul care deblochează comanda (RepeatEnd folosește același flag ca RepeatStart).</summary>
        public static CommandSet ToSet(CommandType t)
        {
            switch (t)
            {
                case CommandType.Forward: return CommandSet.Forward;
                case CommandType.TurnLeft: return CommandSet.TurnLeft;
                case CommandType.TurnRight: return CommandSet.TurnRight;
                case CommandType.Jump: return CommandSet.Jump;
                case CommandType.Interact: return CommandSet.Interact;
                case CommandType.Wait: return CommandSet.Wait;
                default: return CommandSet.Repeat;
            }
        }

        /// <summary>Comenzile care consumă un pas de simulare.</summary>
        public static bool IsPrimitive(CommandType t) => t != CommandType.RepeatStart && t != CommandType.RepeatEnd;

        /// <summary>Litera folosită în fișierul de soluții (Tools/levels.json): F L R J I W.</summary>
        public static bool TryParseLetter(string token, out CommandType t)
        {
            switch (token)
            {
                case "F": t = CommandType.Forward; return true;
                case "L": t = CommandType.TurnLeft; return true;
                case "R": t = CommandType.TurnRight; return true;
                case "J": t = CommandType.Jump; return true;
                case "I": t = CommandType.Interact; return true;
                case "W": t = CommandType.Wait; return true;
                default: t = CommandType.Forward; return false;
            }
        }

        public static CommandSet ParseSet(string letters)
        {
            CommandSet s = CommandSet.None;
            foreach (char c in letters)
            {
                switch (c)
                {
                    case 'F': s |= CommandSet.Forward; break;
                    case 'L': s |= CommandSet.TurnLeft; break;
                    case 'R': s |= CommandSet.TurnRight; break;
                    case 'J': s |= CommandSet.Jump; break;
                    case 'I': s |= CommandSet.Interact; break;
                    case 'W': s |= CommandSet.Wait; break;
                    case 'P': s |= CommandSet.Repeat; break;
                }
            }
            return s;
        }
    }
}
