# CodeBot – Progres

Ultima actualizare: 2026-12-07. Specificația: `Docs/PROJECT_SPEC.md`. Instrucțiuni durabile: `CLAUDE.md`.

## Stare pe etape

| # | Etapă | Stare |
|---|-------|-------|
| 1 | Proiect Unity 6000.6.4f1 URP, Git, .gitignore/.gitattributes | ✅ terminat, verificat, pe GitHub |
| 2 | Logica de bază (grilă, comenzi, simulare, validare) + niveluri | ✅ cod + teste EditMode trec |
| 3 | Runtime: robot, mecanisme, sincronizare fizică, cameră, UI, salvare, audio | 🟡 cod scris și compilat; **nerulat încă în scenă** |
| 4 | Generatorul din editor (texturi, materiale, meshuri, prefaburi, animații, audio, font, UI, scene) | 🟡 în lucru |
| 5 | Meniuri, setări, progres – integrare în scene | ⏳ după generator |
| 6 | Aspect final, Animator, sunete, efecte – verificare vizuală | ⏳ |
| 7 | Teste PlayMode, build macOS (+WebGL), arhive, documentație | ⏳ |

## Terminat și verificat

- Proiect creat din template-ul local `com.unity.template.urp-blank-17.2.1`; pachete inutile eliminate; doar Input System.
- `Assets/CodeBot/Scripts/Core`: `GridSimulator` (reguli deterministe), `ProgramModel` (editare, Repetă 2–5, fără imbricare, limită de blocuri, max. 200 pași), `ProgramCompiler`, `LevelLayout` (parser hartă), `FailText`.
- `Tools/levels.json`: 12 niveluri în 3 zone, cu texte în română și soluții documentate. `Tools/level_solver.py`: BFS pentru proiectare (oglindă a regulilor).
- **Teste EditMode: 68 trec, 0 eșuează** (12 „inconclusive” – așteaptă asset-urile generate). Includ: toate cele 12 soluții câștigă; niciun nivel nu se câștigă fără energie; Repetă valid/invalid; lasere; porți; poduri; teleportare; resetare; determinism.

## Scris, compilat, dar NEVERIFICAT în joc

- Runtime: `LevelController` (execuție pas cu pas, pauză, oprire/resetare, câștig/eșec), `PhysicsEventSync` (trigger-ele Unity confirmă evenimentele logice, cu rezervă contorizată), `RobotView` (mișcare + Animator), vederi pentru energie/destinație/porți/poduri/console/lasere/teleportoare/zona de cădere, `CameraRig`, `LevelBuilder`.
- UI: `GameUI`, `ProgramPanelUI`, `CommandBlockView`, `LaserTimelineUI`, `MainMenuUI`, `SettingsPanelUI`, `ConfirmDialog`, `OverlayPanel`, `GameInput` (scurtături).
- `SaveSystem` (PlayerPrefs JSON), `GameSession`, `AudioManager`.
- Generator (parțial): `GenGuard` (manifest SHA-1 contra suprascrierii modificărilor manuale), `TextureGen`, `MaterialGen`, `MeshGen`, `PrefabGen`, `AnimGen`, `AudioGen` – compilează, **nu au fost rulate încă**.

## Pașii următori (în ordine)

1. Generator: `FontGen` (TMP Essentials + font LiberationSans cu diacritice), `DataGen` (LevelData/catalog/teme/GameResources/UISkin), `UIGen` + `SceneGen` (MainMenu, Game), setări Player/URP/Build Settings, meniul `CodeBot ▸ Generează tot` și metoda batch.
2. Rularea generatorului în batch mode; corectarea erorilor; re-rularea testelor (inclusiv `GeneratedAssetMatchesJson`).
3. Teste PlayMode: rularea soluțiilor celor 12 niveluri în scena reală, cu verificarea că `FallbackCount == 0`; salvare/progres; butoane.
4. Build macOS + rulare automată cu capturi de ecran; inspectarea vizuală a capturilor.
5. Ajustări vizuale, documentație (Docs/), arhive pentru predare, build WebGL.

## Probleme / note

- Batch mode cere Unity Hub pornit și autentificat (rezolvat de studentă pe 2026-12-07).
- Durata de joc (țintă 30–45 min) NU este verificată: necesită sesiuni reale de testare (protocol în documentație).
