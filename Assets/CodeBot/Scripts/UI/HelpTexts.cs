namespace CodeBot.UI
{
    /// <summary>Textele de ajutor („Cum se joacă”), folosite în meniu și în joc.</summary>
    public static class HelpTexts
    {
        public static readonly string[] Pages =
        {
            "<b>Scopul jocului</b>\n" +
            "Stația de cercetare s-a oprit, iar singurul care o poate reporni este CodeBot. " +
            "Robotul nu se conduce direct: îi construiești un <b>program</b> din blocuri de comenzi, " +
            "apoi apeși <b>Execută</b>. Robotul urmează comenzile în ordine, câte o celulă pe rând.\n\n" +
            "Dacă programul greșește, robotul se oprește și îți spune de ce. Programul rămâne – îl corectezi și încerci din nou.\n\n" +
            "Treci prin 12 niveluri în trei zone: <b>Laboratorul</b>, <b>Grădina tehnologică</b> și <b>Centrala</b>.",

            "<b>Comenzile</b>\n" +
            "• <b>Înainte</b> – o celulă în direcția în care privește robotul.\n" +
            "• <b>Stânga / Dreapta</b> – rotire pe loc cu 90°.\n" +
            "• <b>Salt</b> – peste celula din față, aterizare la două celule. Se poate sări peste gol, apă îngustă sau pietre, NU peste ziduri, copaci, console sau porți închise.\n" +
            "• <b>Interacțiune</b> – activează consola aflată exact în fața robotului.\n" +
            "• <b>Așteaptă</b> – robotul stă pe loc un pas.\n" +
            "• <b>Repetă</b> … <b>Sfârșit repetare</b> – comenzile dintre ele se execută de 2–5 ori (fără Repetă în Repetă).\n\n" +
            "Comenzile noi se deblochează pe parcursul nivelurilor.",

            "<b>Reguli</b>\n" +
            "• Zidurile, consolele și porțile închise blochează robotul.\n" +
            "• Golul și apa = cădere. Un pod retras înseamnă apă.\n" +
            "• O <b>celulă de energie</b> se colectează când robotul se oprește pe ea, o singură dată pe încercare.\n" +
            "• <b>Destinația</b> funcționează doar după ce ai colectat toate celulele (devine verde).\n" +
            "• O consolă comută toate mecanismele din grupul ei (aceeași culoare și număr): porțile se deschid/închid, podurile se extind/retrag.\n" +
            "• <b>Teleportoarele</b> mută robotul pe perechea lor când ajunge pe ele cu Înainte sau Salt.",

            "<b>Laserele și timpul</b>\n" +
            "Fiecare comandă (în afară de marcajele Repetă) durează exact <b>un pas</b>. Laserele au un ritm fix și își schimbă starea la <b>finalul fiecărui pas</b>.\n\n" +
            "• Roșu = activ: robotul nu are voie să intre în el sau să sară prin el.\n" +
            "• Portocaliu care clipește = se aprinde după pasul următor: nu rămâne acolo!\n" +
            "• Verde = stins.\n\n" +
            "Bara <b>Ritm lasere</b> (stânga jos) arată starea laserelor în pașii următori; prima căsuță este starea de acum. " +
            "Viteza animației sau pauza nu schimbă rezultatul: același program dă mereu același rezultat.",

            "<b>Numărarea blocurilor</b>\n" +
            "Unele niveluri au o <b>limită de blocuri</b>. Fiecare comandă din listă = 1 bloc. Un grup <b>Repetă</b> (început + sfârșit) = 1 bloc, la care se adaugă comenzile din interiorul lui, numărate o singură dată – oricâte repetări ai alege.\n\n" +
            "Exemplu: Repetă ×4 { Înainte, Stânga } = 3 blocuri, dar 8 pași executați.\n\n" +
            "<b>Editarea</b>: click pe un bloc îl selectează; comenzile noi se adaugă după blocul selectat. " +
            "Poți șterge blocul selectat, ultimul bloc sau tot programul.",

            "<b>Tastatură și mouse</b>\n" +
            "• <b>1–7</b> sau <b>↑ ← →</b> – adaugă comenzi; <b>8</b> – Sfârșit repetare\n" +
            "• <b>Enter</b> – Execută · <b>Spațiu</b> – Pauză/continuă · <b>R</b> – Oprește și resetează\n" +
            "• <b>Backspace</b> – șterge ultima · <b>Delete</b> – șterge selecția\n" +
            "• <b>Tab</b> – viteză 1×/2× · <b>Esc</b> – meniul de pauză · <b>H</b> – ajutor\n" +
            "• <b>Q / E</b> – rotește camera · <b>rotița</b> – zoom · <b>F</b> – recentrează\n\n" +
            "Progresul și setările se salvează automat pe acest calculator."
        };

        public static string GameHelp => string.Join("\n\n", Pages[1], Pages[2], Pages[3], Pages[5]);
    }
}
