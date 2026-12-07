namespace CodeBot.Core
{
    /// <summary>Texte în română care explică jucătorului de ce a eșuat încercarea.</summary>
    public static class FailText
    {
        public static string Title(FailReason r)
        {
            switch (r)
            {
                case FailReason.Obstacle: return "Obstacol în cale";
                case FailReason.JumpBlocked: return "Salt blocat";
                case FailReason.Fall: return "Robotul a căzut";
                case FailReason.Water: return "Robotul a căzut în apă";
                case FailReason.Laser: return "Atins de laser";
                case FailReason.Incomplete: return "Obiectiv incomplet";
                case FailReason.NotAtGoal: return "Destinația nu a fost atinsă";
                default: return "Încercare eșuată";
            }
        }

        /// <param name="step">numărul pasului executat (de la 1), 0 dacă nu se aplică</param>
        /// <param name="blockNumber">numărul blocului din program (de la 1), 0 dacă nu se aplică</param>
        public static string Explain(FailReason r, int step, int blockNumber, int collected, int total)
        {
            string where = step > 0 ? $" (pasul {step}, blocul #{blockNumber})" : "";
            switch (r)
            {
                case FailReason.Obstacle:
                    return $"Robotul s-a lovit de un zid, o poartă închisă, o consolă sau un obstacol{where}. Zidurile și porțile închise blochează deplasarea; peste obstacolele joase se poate sări.";
                case FailReason.JumpBlocked:
                    return $"Saltul nu poate trece peste un zid, o consolă sau o poartă închisă{where}. Se poate sări doar peste goluri, apă, podea sau obstacole joase.";
                case FailReason.Fall:
                    return $"Robotul a pășit în gol{where}. Folosește Salt pentru goluri de o celulă sau activează podurile.";
                case FailReason.Water:
                    return $"Robotul a ajuns în apă{where}. Sari peste canalele înguste sau activează un pod.";
                case FailReason.Laser:
                    return $"Robotul a atins un laser activ{where}. Laserele își schimbă starea după fiecare pas; urmărește avertizarea portocalie și folosește Așteaptă.";
                case FailReason.Incomplete:
                    return $"Robotul a ajuns la destinație, dar a colectat doar {collected} din {total} celule de energie. Destinația se activează doar cu toate celulele.";
                case FailReason.NotAtGoal:
                    return total > 0
                        ? $"Programul s-a terminat înainte ca robotul să ajungă la destinație (energie: {collected}/{total}). Adaugă comenzile care lipsesc."
                        : "Programul s-a terminat înainte ca robotul să ajungă la destinație. Adaugă comenzile care lipsesc.";
                default:
                    return "Încearcă din nou.";
            }
        }
    }
}
