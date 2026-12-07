# CodeBot – Matricea celor 12 cerințe din grilă

Categoriile marcate cu roșu în cerințe: 1, 2, 5, 6, 8, 10, 11, 12. Proiectul acoperă toate cele 12 categorii.

| # | Cerință | Unde este implementată | Cum se demonstrează la susținere |
|---|---|---|---|
| 1 | **Deplasare / salt** | `GridSimulator` (reguli), `RobotView.MoveTo/JumpTo/Turn` (mișcare lină între celule, salt pe arc), comenzile Înainte/Stânga/Dreapta/Salt | Nivelul 5: programul cu Salt peste apă și peste piatră; un salt într-o celulă cu apă → cădere. |
| 2 | **Material / textură** | `MaterialGen` (materiale URP Lit, transparente, emisive, particule), `TextureGen` (texturi PNG procedurale: podele, panouri, metal, apă, iarbă) | Diferențele dintre podelele celor 3 zone, apa texturată animată, panourile laboratorului; în Unity: `Assets/CodeBot/Generated/Materials` și `Textures`. |
| 3 | **Mediu: copaci / iarbă** | `PrefabGen` (Tree, Garden_Tree, Garden_TechTree, Grass, Flowers, Garden_Island), `LevelBuilder` (decor și iarbă pe celule) | Zona 2 (nivelurile 5–8): copaci low-poly ca obstacole și decor, iarbă și flori pe platforme, insule cu copaci. |
| 4 | **Apă / skybox** | Prefab `Water` + `WaterSurface` (textură care curge, valuri), skybox-uri procedurale per zonă (`Sky_Lab`, `Sky_Garden`, `Sky_Plant`), `ZoneTheme` | Zona 2: apa din jurul insulelor, căderea în apă (stropi + sunet); cerul se schimbă între zone. |
| 5 | **Lumină / cameră** | Lumina direcțională cu umbre soft (culoare și unghi per zonă), lumini punctuale pe energie/destinație/teleportoare, post-procesare (Bloom, Tonemapping, Vignette); `CameraRig` (izometrică ortografică, încadrare adaptivă după spațiul UI, rotire Q/E, zoom, recentrare F) | Orice nivel: umbrele robotului, strălucirea elementelor; Q/E și rotița mouse-ului. |
| 6 | **Prefabs** | 38 de prefaburi în `Assets/CodeBot/Generated/Prefabs` (Robot, Floor, Goal, Energy, Console, Gate, Bridge, Laser, Teleporter, Water, decor, FX_*), instanțiate de `LevelBuilder` | În Unity: folderul Prefabs; în joc, toate nivelurile sunt construite din aceleași prefaburi pe baza hărții. |
| 7 | **Sistem de particule / teleportare** | Prefaburile FX (colectare, activare consolă, reușită, teleportare, stropi, scântei la lovire/laser); teleportoarele (`TeleporterView`, regula din simulator) | Nivelul 7 sau 12: teleportarea robotului cu efect de particule; colectarea energiei; artificiile de la reușită. |
| 8 | **Meniu** | Scena `MainMenu`: Joacă/Continuă, Selectare nivel (cu blocare/progres), Cum se joacă (6 pagini), Setări (volum general, muzică, efecte, ecran complet), Ieșire, resetare progres cu confirmare; în joc: pauză, reușită, eșec, final | Pornirea jocului; Continuă după închidere și redeschidere. |
| 9 | **Sunet** | `AudioManager` + `SoundLibrary`: 20 de efecte sintetizate (comenzi, mers, rotire, salt, aterizare, colectare, consolă, mecanism, teleport, laser, lovire, stropi, eșec, reușită, final) și muzică de fundal în buclă | Rularea oricărui program; sliderele din Setări. |
| 10 | **Animații / Animator** | `Robot.controller` cu stările Idle, Move, Jump, Interact, Success, Fail și 6 clipuri `.anim`; animații procedurale ale mecanismelor (porți, poduri, energie, destinație) | Robotul merge, sare, apasă consola, se bucură la reușită și pleacă capul la eșec; în Unity: fereastra Animator pe `Robot/Model`. |
| 11 | **Coliziuni / triggers** | Collidere și trigger-e reale: `EnergyCellView`, `GoalPadView`, `LaserView`, `TeleporterView`, `FallZone` (OnTriggerEnter/Stay), senzorul `RobotBumper` pentru obstacole, Raycast pentru console, Rigidbody dinamic la cădere; `PhysicsEventSync` le sincronizează cu logica | Nivelul 9 (lasere), nivelul 4 (lovirea porții închise), căderea în apă; testul PlayMode raportează 0 evenimente nesincronizate. |
| 12 | **Scripturi** | ~60 de scripturi C# separate pe responsabilități (Core, Gameplay, UI, Audio, Save, Editor), 97 de teste automate | Explicarea fluxului `ProgramModel → ProgramCompiler → GridSimulator → LevelController → RobotView` (vezi `Ghid_tehnic.md`). |

## Alte cerințe din enunț

| Cerință | Implementare |
|---|---|
| Interfață în joc (scor, inventar, informații) | HUD: zonă, nivel, obiectiv, energie colectată/necesară, încercări, pas curent; programul vizual; ritmul laserelor; mesaje de stare. |
| Input tastatură și/sau mouse | Mouse pentru toate butoanele; scurtături Input System (1–8, săgeți, Enter, Spațiu, R, Backspace, Delete, Tab, Esc, H, Q/E, F, rotița). |
| Obiecte programate și coliziuni | Mecanismele (porți, poduri, lasere, teleportoare, console) și trigger-ele de mai sus. |
| Logică de joc și mecanici avansate | Limbaj vizual de programare cu bucle, validare, interpretor pas cu pas, mecanisme sincronizate, lasere periodice, progres salvat. |
| Minimum 30 de minute de joc | 12 niveluri cu dificultate crescătoare. **Durata nu este măsurată încă** – vezi `Protocol_testare.md`. |
| Efecte vizuale și sonore (bonus) | Particule, bloom, lumini emisive, sunete sintetizate, muzică. |
