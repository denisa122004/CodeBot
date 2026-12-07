# CodeBot – Rezultatele verificărilor și limitări

Data: 2026-12-07. Toate rezultatele de mai jos provin din rulări reale (Unity 6000.6.4f1, batch mode, Mac Apple Silicon).

## 1. Verificat automat

| Verificare | Rezultat | Cum |
|---|---|---|
| Compilare (runtime, editor, teste) | fără erori | batch mode, log Unity |
| Generatorul (`CodeBot → Generează tot`) | rulează fără erori; a doua rulare nu modifică/dublează nimic | `CodeBotGenerator.RunBatch` de două ori |
| Teste EditMode | **80 / 80** trecute | `-runTests -testPlatform EditMode` |
| Teste PlayMode | **17 / 17** trecute | `-runTests -testPlatform PlayMode` |
| Soluțiile celor 12 niveluri în simulator | câștig | `LevelSolutionTests` |
| Soluțiile celor 12 niveluri în scena reală | câștig, energia afișată corect, progres salvat, nivelul următor deblocat | `SolutionWinsInRealScene` |
| Sincronizarea fizică | toate evenimentele confirmate de trigger-e/Raycast; **0 evenimente de rezervă** în toate nivelurile | contor `FallbackCount` |
| Nivelurile nu pot fi câștigate fără energie | nicio stare câștigătoare fără toată energia (căutare BFS exhaustivă) + destinație fără energie → „obiectiv incomplet” | EditMode + PlayMode |
| Editorul de comenzi | adăugare/inserare după selecție, ștergere selecție/ultima, golire, Repetă 2–5, limite de blocuri, numărare | `ProgramModelTests` |
| Repetă invalid (neînchis, imbricat, gol, sfârșit fără început) | refuzat înainte de execuție, cu mesaj | EditMode + PlayMode |
| Limita de pași (200) și de blocuri (60) | respectate | EditMode |
| Regulile: ziduri, porți, poduri, salt blocat, cădere, apă, lasere (traversare, aterizare, aprindere sub robot), teleportare, consolă fără efect, poartă care nu se închide peste robot | conform specificației | `SimulatorRulesTests` (26 de teste) |
| Determinism | același program → același rezultat | EditMode |
| Pauză, oprire și resetare în timpul execuției | simularea nu avansează în pauză; resetarea reface robotul, energia, mecanismele și păstrează programul; a doua execuție simultană refuzată; editare blocată | PlayMode |
| Tranziția între niveluri | panoul de prezentare apare; scena Game este reîncărcată (nu rămân corutine/obiecte) | PlayMode |
| Meniul principal | pornește fără panouri suprapuse deschise | PlayMode |
| Build WebGL – generare | se generează fără erori (~49 MB) | `BuildScript.BuildWebGL` |
| Build WebGL – în browser (parțial) | în Chrome headless (randare software), servit local: motorul pornește, creează contextul WebGL 2.0 și încarcă datele, fără erori în consolă. Meniul și jocul în browser **nu** au fost văzute (captura a prins doar ecranul de încărcare) | `python3 -m http.server` + Chrome headless |
| Build macOS | se generează (universal arm64 + x86_64, ~117 MB) și pornește | `BuildScript.BuildMac` + rulare |
| Joc complet în build | cele 12 niveluri rezolvate în build (mod de captură automat), 0 evenimente de rezervă; capturi reale în `Docs/Screenshots` | `CaptureRunner` |

## 2. Verificat vizual (capturi reale din build, inspectate)

Meniul principal, selectarea nivelului (zone, lacăte, progres), „Cum se joacă”, setările, prezentarea nivelului,
execuția cu evidențierea comenzii curente și a repetării curente, cele trei zone (laborator, grădină cu apă și copaci,
centrala cu lasere), panoul de reușită, ecranul de final „Stația a fost repornită!”.
Capturile au fost făcute în fereastră 16:10 (ecran Retina) și, pentru meniu și nivelul 1, la exact 1280×720 (16:9): fără suprapuneri.

## 3. Necesită verificare manuală

| Ce | De ce | Pași |
|---|---|---|
| Sunetul și muzica | nu pot fi ascultate automat | pornește jocul, rulează un program, mută sliderele din Setări |
| Click-uri și scurtături reale | testele apelează direct metodele, nu simulează mouse-ul | joacă nivelurile 1–3 cu mouse-ul, apoi încearcă tastele din „Cum se joacă” |
| Rezoluția 1920×1080 | 1280×720 și 16:10 au fost verificate prin capturi; 1920×1080 nu | redimensionează fereastra / ecran complet și verifică că nu se suprapun elemente |
| Salvarea după închiderea aplicației | testul verifică salvarea în aceeași sesiune | termină nivelul 1, închide aplicația, redeschide → „Continuă” trebuie să deschidă nivelul 2 |
| Jocul WebGL într-un browser obișnuit | verificarea automată a ajuns doar la ecranul de încărcare | `python3 -m http.server 8000` în `Builds/WebGL`, deschide `http://localhost:8000`, joacă nivelul 1 |
| Durata de joc ≥ 30 de minute | doar prin sesiuni cu jucători | `Protocol_testare.md` – **nemăsurată** |

## 4. Limitări cunoscute

- Aplicația macOS nu este semnată/notarizată cu un certificat Apple → la prima pornire trebuie deschisă cu click dreapta → Open.
- Burst AOT este dezactivat pentru macOS (instrumentul `llvm-lipo` din instalarea locală Unity nu are drept de execuție);
  proiectul nu folosește Burst, deci nu există impact asupra jocului.
- Ritmul laserelor și regulile sunt fixe (nu există editor de niveluri în joc); nivelurile se modifică în `Tools/levels.json`
  și se regenerează.
- Grafica este low-poly realizată din primitive și meshuri simple, fără modele importate.
