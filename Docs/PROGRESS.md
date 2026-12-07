# CodeBot – Progres

Ultima actualizare: 2026-12-07. Specificația: `Docs/PROJECT_SPEC.md`. Instrucțiuni durabile: `CLAUDE.md`.

## Stare pe etape

| # | Etapă | Stare |
|---|-------|-------|
| 1 | Proiect Unity 6000.6.4f1 URP, Git, .gitignore/.gitattributes | ✅ terminat, pe GitHub |
| 2 | Logica de bază (grilă, comenzi, simulare, validare) + 12 niveluri | ✅ testat (EditMode) |
| 3 | Runtime: robot, mecanisme, sincronizare fizică, cameră, UI, salvare, audio | ✅ testat (PlayMode + build) |
| 4 | Generatorul din editor (texturi, materiale, meshuri, prefaburi, animații, audio, font, UI, scene) | ✅ rulat, idempotent |
| 5 | Meniuri, setări, progres | ✅ funcționale (testate parțial automat, vezi mai jos) |
| 6 | Aspect final, Animator, sunete, efecte | 🟡 verificat vizual prin capturi; sunetul NEverificat auditiv |
| 7 | Build macOS ✅ · build WebGL ✅ (generat, 49 MB) · documentație ✅ (MD + HTML/PDF/DOCX) · arhive: script `Tools/make_delivery.sh` · sesiuni de testare cu jucători ⏳ | |

## Verificat automat (2026-12-07)

- **EditMode: 80/80** – logica comenzilor, Repetă valid/invalid, limite, toate regulile, cele 12 soluții câștigă,
  niciun nivel nu se câștigă fără energie (BFS), asset-urile generate corespund `Tools/levels.json`.
- **PlayMode: 17/17** în scena reală Game:
  - soluțiile celor 12 niveluri câștigă; toate evenimentele (colectare, destinație, lasere, consolă, teleportare) sunt
    confirmate de trigger-ele/raycast-ul Unity, **0 aplicate ca rezervă**; progresul se salvează și deblochează nivelul următor;
  - destinația fără energie → eșec „obiectiv incomplet”;
  - pauză (simularea nu avansează), oprire + resetare în timpul execuției (robot, energie, program păstrat), a doua execuție
    simultană refuzată, editare blocată în execuție;
  - Repetă neînchis refuzat înainte de execuție; prezentarea nivelului apare la trecerea între niveluri;
    meniul principal pornește fără panouri deschise.
- **Build macOS** (`Builds/macOS/CodeBot.app`, universal arm64 + x86_64, ~117 MB) pornește; în modul de captură
  toate cele 12 niveluri au fost rezolvate în build cu 0 evenimente de rezervă. Capturile reale au fost inspectate
  (meniu, selectare nivel, prezentare, execuție cu Repetă, lasere, ecranul de final).
- Generatorul rulat de două ori consecutiv: a doua rulare nu raportează nicio modificare manuală falsă.

## Documentație și predare (actualizat)

- Documentația de semestru: HTML (sursa) → DOCX (`Tools/html_to_docx.py`) → Word actualizează cuprinsul și salvează →
  PDF exportat de Word (`bash Tools/export_docs.sh`). 17 pagini; verificat automat: 26/26 intrări de cuprins indică pagina
  corectă, copertă fără număr, toate celelalte pagini numerotate, diacritice ș/ț corecte; inspectat vizual pagină cu pagină.
- Capturile din documentație refăcute din buildul curent (nivelul 12 cu 3 nuclee).
- WebGL: generat; în Chrome headless motorul pornește și creează contextul WebGL 2.0 fără erori; meniul/jocul în browser neverificate.
- Arhiva surselor: listă explicită `Tools/predare_fisiere.txt`; exclude .git, CLAUDE.md, .claude, PROGRESS.md, PROJECT_SPEC.md etc.

## Necesită verificare manuală (studentă)

- Sunetul și muzica (volume, potrivire) – nu pot fi ascultate automat.
- Interacțiunea reală cu mouse/tastatură (click pe butoane, scurtături, rotire cameră Q/E, zoom).
- Durata de joc ≥ 30 min – doar prin sesiuni reale cu jucători (protocol în documentație). NU este măsurată.

## Pașii următori

1. ✅ `Predare/` creat cu `bash Tools/make_delivery.sh` (sursa 15 MB, macOS 46 MB, WebGL 17 MB, PDF, DOCX, SHA256 verificate;
   aplicația extrasă din arhivă pornește). De refăcut după orice commit nou. Încărcarea în Drive o face studenta (`Docs/Predare.md`).
   Build WebGL: generat, dar NEverificat într-un browser real (Chrome headless nu a rulat jocul).
2. Verificări manuale ale studentei (sunet, mouse/tastatură, 16:9, DOCX în Word, salvare după repornire).
3. Sesiuni de testare cu jucători (`Docs/Protocol_testare.md`) și ajustarea nivelurilor după rezultate.

## Note tehnice

- Batch mode cere Unity Hub pornit și autentificat.
- Burst AOT dezactivat pentru macOS (`ProjectSettings/BurstAotSettings_StandaloneOSX.json`): instrumentul `llvm-lipo`
  din instalarea Unity nu are drept de execuție; proiectul nu folosește Burst.
- Documentația de semestru: sursa `Docs/Documentatie_semestru/CodeBot_documentatie.html`; PDF cu Chrome headless,
  DOCX cu `python3 Tools/html_to_docx.py`. Nivelurile/soluțiile: `python3 Tools/make_level_docs.py`.
- Modul de captură: `CodeBot.app/Contents/MacOS/CodeBot -codebotCapture <folder> -codebotSolutions <Tools/levels.json>`.
