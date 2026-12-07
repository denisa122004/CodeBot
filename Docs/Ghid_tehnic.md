# CodeBot – Ghid tehnic

## 1. Tehnologii folosite

| Element | Versiune / detalii |
|---|---|
| Motor | Unity **6000.6.4f1** (Unity 6) |
| Randare | Universal Render Pipeline (URP) 17.6.0, spațiu de culoare Linear, umbre soft, post-procesare (Bloom, Tonemapping, Vignette, Color Adjustments) |
| Limbaj | C# (.NET Standard 2.1, compilat de Unity) |
| Input | **Input System** 1.20.0 (singurul sistem activ; `UnityEngine.Input` nu este folosit) |
| Interfață | uGUI 2.6.0 + TextMeshPro (font LiberationSans, cu diacritice românești) |
| Fizică | PhysX (Rigidbody cinematic, collidere, trigger-e, Raycast) |
| Animații | Mecanim: Animator Controller + 6 clipuri `.anim` |
| Teste | Unity Test Framework 1.8.0 (NUnit) – EditMode și PlayMode |
| Unelte auxiliare | Python 3 (`Tools/level_solver.py`, `Tools/make_level_docs.py`) – doar pentru proiectarea nivelurilor și documentație, nu sunt necesare pentru a juca |

Jocul funcționează complet offline, fără servicii externe sau chei API.

## 2. Structura proiectului

```
CodeBot/
├── Assets/
│   ├── CodeBot/
│   │   ├── Scripts/            cod inclus în joc (asmdef CodeBot.Runtime)
│   │   │   ├── Core/           logica pură: grilă, comenzi, simulator (asmdef CodeBot.Core, fără MonoBehaviour)
│   │   │   ├── Data/           ScriptableObjects: LevelData, LevelCatalog, ZoneTheme, GameResources
│   │   │   ├── Gameplay/       vizualizarea nivelului, robot, mecanisme, trigger-e, cameră, LevelController
│   │   │   ├── UI/             meniu, HUD, editorul vizual de program, panouri
│   │   │   ├── Audio/          AudioManager, SoundLibrary
│   │   │   ├── Game/           SaveSystem (salvare locală), GameSession (navigare între scene)
│   │   │   └── Dev/            CaptureRunner (capturi automate; activ doar cu argumentul -codebotCapture)
│   │   ├── Editor/             generatorul (meniul CodeBot) și scriptul de build – NU intră în build
│   │   ├── Tests/EditMode      teste pentru logică și date
│   │   ├── Tests/PlayMode      teste în scena reală
│   │   ├── Generated/          asset-uri create de generator (texturi, materiale, meshuri, prefaburi,
│   │   │                       animații, audio, font, niveluri, date, post-procesare)
│   │   └── Scenes/             MainMenu.unity, Game.unity (generate)
│   ├── Settings/               configurația URP (PC_RPAsset, Mobile_RPAsset, renderere)
│   └── TextMesh Pro/           resursele esențiale TMP (font LiberationSans, shadere)
├── Packages/                   manifest.json, packages-lock.json
├── ProjectSettings/
├── Tools/                      levels.json (definițiile nivelurilor), solver, generator de documentație
└── Docs/                       documentația
```

Separarea pe assembly-uri (`.asmdef`) garantează că logica (`CodeBot.Core`) nu depinde de Unity UI sau de scene și că
generatorul (`CodeBot.Editor`) nu ajunge în build.

## 3. Instalare, deschidere și rulare

### Jocul gata compilat (macOS)
1. Dezarhivează `CodeBot_macOS.zip` și pornește `CodeBot.app`.
2. La prima pornire macOS poate afișa „aplicația nu poate fi verificată” (aplicația nu este semnată cu un certificat Apple):
   click dreapta pe `CodeBot.app` → **Open** → **Open**. Alternativ: System Settings → Privacy & Security → **Open Anyway**.
3. Aplicația este universală (Apple Silicon și Intel).

### Proiectul sursă în Unity
1. Instalează **Unity 6000.6.4f1** din Unity Hub (cu modulul *Mac Build Support*; opțional *WebGL Build Support*).
2. Unity Hub → **Add → Add project from disk** → alege folderul `CodeBot`.
3. Deschide proiectul (prima deschidere reconstruiește folderul `Library`, durează câteva minute).
4. Deschide scena `Assets/CodeBot/Scenes/MainMenu.unity` și apasă **Play**.
   Scena `Game.unity` poate fi pornită și direct (încarcă nivelul 1; câmpul `Editor Level Override` din `LevelController` alege alt nivel).
5. Build: meniul **CodeBot → Build macOS** (rezultatul în `Builds/macOS/CodeBot.app`) sau **File → Build Profiles**.

### Regenerarea conținutului
Meniul **CodeBot → Generează tot** recreează texturile, materialele, meshurile, prefaburile, animațiile, sunetele, nivelurile
și scenele. Nu este necesar pentru a juca (totul este deja generat și salvat în proiect). Generatorul:
- actualizează asset-urile pe loc (GUID-urile și referințele se păstrează, nu apar dubluri);
- ține un manifest cu amprenta SHA-1 a fiecărui fișier generat (`Generated/generation_manifest.json`); dacă un fișier a fost
  modificat de mână după generare, cere confirmarea înainte să-l suprascrie (în batch mode îl păstrează).

Din linia de comandă (Unity închis):
```
Unity -batchmode -nographics -projectPath <CodeBot> -executeMethod CodeBot.EditorTools.CodeBotGenerator.RunBatch
Unity -batchmode -nographics -projectPath <CodeBot> -executeMethod CodeBot.EditorTools.BuildScript.BuildMac
Unity -batchmode -projectPath <CodeBot> -runTests -testPlatform EditMode -testResults rezultate.xml
Unity -batchmode -projectPath <CodeBot> -runTests -testPlatform PlayMode -testResults rezultate.xml
```

## 4. Arhitectura și fluxul unui pas de execuție

```
 Editor vizual (ProgramPanelUI) ──► ProgramModel (blocuri) ──► Validate() ──► ProgramCompiler.Compile()
                                                                                  │  lista de pași (ExecStep)
                                                                                  ▼
                       LevelController.RunProgram()  ── pentru fiecare pas ──►  GridSimulator.Step()
                                                                                  │  rezultat + evenimente
              ┌───────────────────────────────────────────────────────────────────┘
              ▼
 PhysicsEventSync: înregistrează evenimentele „așteptate” (colectare, destinație, laser, cădere, lovire, teleport, consolă)
              ▼
 RobotView animă robotul (Animator + mișcare) ──► trigger-ele Unity (OnTriggerEnter) și Raycast-ul confirmă evenimentele
              ▼
 la finalul pasului: laserele trec în starea următoare; evenimentele neconfirmate (rar) se aplică „de rezervă” și se contorizează
```

- **Simulatorul (`GridSimulator`) este sursa de adevăr**: este determinist, nu depinde de timp sau de viteză. Același program
  pornit din starea inițială dă mereu același rezultat. Pauza și viteza animației schimbă doar prezentarea.
- **Fizica Unity este folosită real**: colectarea energiei, destinația, laserele, căderea, teleportoarele și lovirea de obstacole
  sunt detectate prin `OnTriggerEnter`/`OnTriggerStay` pe collidere, iar consola prin `Physics.RaycastAll`. `PhysicsEventSync`
  acceptă doar evenimentele prevăzute de simulator pentru pasul curent (nu există colectări duble sau evenimente accidentale),
  iar după o resetare ignoră orice trigger întârziat. Testele PlayMode verifică faptul că în toate cele 12 soluții
  **toate** evenimentele sunt confirmate de fizică (0 aplicate ca rezervă).

## 5. Regulile jocului (implementarea din `GridSimulator`)

- Grila: `x` = coloană, `y` = rând (0 = sus). În lume, celula (x, y) este la poziția (x, 0, −y); nord = +Z.
- **Înainte**: o celulă în direcția robotului. Zid, consolă, obstacol sau poartă închisă → eșec „obstacol” (robotul se lovește și revine).
  Gol / apă / pod retras → cădere.
- **Stânga / Dreapta**: rotire pe loc cu 90°.
- **Salt**: aterizează la 2 celule. Celula intermediară poate fi gol, apă, obstacol jos (`o`) sau podea, dar NU zid, consolă
  sau poartă închisă (eșec „salt blocat”). Destinația trebuie să fie o celulă pe care se poate sta, altfel cădere/obstacol.
- **Interacțiune**: comută mecanismele grupului consolei din fața robotului (porți deschis/închis, poduri extins/retras).
  Dacă nu există consolă în față, comanda doar consumă pasul. O poartă nu se închide peste robot; dacă un pod se retrage
  sub robot, robotul cade.
- **Așteaptă**: consumă un pas.
- **Repetă N { … }**: N între 2 și 5, fără imbricare; grupul trebuie închis cu „Sfârșit repetare”. Limitele: maximum 60 de
  blocuri în program și 200 de pași executați.
- **Energie**: se colectează când robotul se oprește pe celulă (nu când sare peste ea), o singură dată pe încercare.
- **Destinația**: câștig doar dacă toate celulele au fost colectate. Dacă programul se termină în altă parte → „obiectiv incomplet”.
- **Teleportoare**: perechi (`T`–`T`, `U`–`U`); robotul care ajunge pe unul este mutat pe pereche, cu aceeași orientare.
- **Lasere** (deterministe, legate de pași): laserul cu perioada *p*, *k* pași activi și decalaj *d* este activ la pasul *t*
  dacă `(t + d) mod p < k`.
  - În timpul unui pas, laserele păstrează starea de la momentul *t*: celulele traversate (inclusiv celula intermediară a
    unui salt și celula de sosire) nu au voie să fie active.
  - La finalul pasului, laserele trec în starea *t+1*; celula în care rămâne robotul nu are voie să devină activă.
  - Avertizarea vizuală (portocaliu intermitent) arată un laser care se va aprinde la pasul următor; bara „Ritmul laserelor”
    arată starea pentru următorii 12 pași.
- **Numărarea blocurilor**: fiecare comandă = 1 bloc; un grup Repetă = 1 bloc + comenzile din interior (numărate o dată).

## 6. Scripturile principale

### Core (logica pură, testabilă fără scenă)
| Script | Rol |
|---|---|
| `Direction.cs` | Direcțiile N/E/S/W, rotiri, conversie în unghi și în text românesc. |
| `CommandType.cs` | Tipurile de comenzi, setul de comenzi permise (mască de biți), etichete. |
| `ProgramModel.cs` | Programul jucătorului: inserare/ștergere/golire, număr de repetări, indentare, numărarea blocurilor, `Validate()` (Repetă neînchis, imbricat, gol, limită depășită, comenzi nepermise). |
| `ProgramCompiler.cs` | Transformă blocurile în lista de pași executați (desface Repetă) și citește notația `(F R)x3 J`. |
| `LevelLayout.cs` | Interpretează harta text a nivelului (celule, energie, console, porți, poduri, lasere, teleportoare). |
| `GridSimulator.cs` | Simulatorul determinist: aplică o comandă, întoarce rezultatul și evenimentele; motivul eșecului. |
| `FailText.cs` | Explicațiile în română pentru fiecare tip de eșec. |

### Gameplay
| Script | Rol |
|---|---|
| `LevelController.cs` | Coordonează nivelul: construiește scena, validează și rulează programul pas cu pas (corutină), pauză, viteză, oprire/resetare, câștig/eșec, salvarea progresului; transmite evenimente către UI. |
| `LevelBuilder.cs` | Instanțiază prefaburile pentru fiecare celulă, orientează mecanismele, adaugă apa, fundalul, decorul (copaci, iarbă, mașini) și zona de cădere. |
| `PhysicsEventSync.cs` | Sincronizarea dintre logică și fizică (evenimente așteptate / confirmate / de rezervă). |
| `RobotView.cs` | Mișcarea lină a robotului între celule, saltul pe arc, lovirea, căderea (Rigidbody devine dinamic), teleportarea, parametrii Animator-ului, Raycast spre consolă. |
| `RobotBumper.cs` | Senzorul trigger din fața robotului care detectează obstacolele. |
| `EnergyCellView`, `GoalPadView`, `GateView`, `BridgeView`, `ConsoleView`, `LaserView`, `TeleporterView`, `FallZone` | Componentele mecanismelor: animații proprii, trigger-e, stări (de ex. destinația devine verde după toată energia). |
| `CameraRig.cs` | Camera ortografică izometrică; încadrează harta în zona liberă de interfață; Q/E rotire, rotița zoom, F recentrare. |
| `WaterSurface.cs`, `Spinner.cs` | Animația apei (deplasarea texturii prin MaterialPropertyBlock) și rotiri decorative. |

### UI, audio, salvare
| Script | Rol |
|---|---|
| `ProgramPanelUI.cs` | Editorul vizual: paleta de comenzi, lista numerotată, selecție, ștergere, Repetă ±, evidențierea pasului curent și a repetării curente, blocarea editării în timpul execuției. |
| `GameUI.cs` | HUD-ul (zonă, nivel, obiectiv, energie, încercări, pas), mesajele și panourile (prezentare, reușită, eșec, pauză, ajutor, indiciu, final de joc). |
| `GameInput.cs` | Scurtăturile de la tastatură (Input System); dezactivate cât timp un panou modal este deschis. |
| `LaserTimelineUI.cs` | Bara cu ritmul laserelor. |
| `MainMenuUI.cs`, `SettingsPanelUI.cs`, `ConfirmDialog.cs`, `LevelButtonView.cs` | Meniul principal, selectarea nivelului, setările audio și confirmarea resetării progresului. |
| `OverlayPanel.cs` | Panou modal cu fundal care blochează click-urile; previne inputul accidental prin meniurile suprapuse. |
| `AudioManager.cs`, `SoundLibrary.cs` | Muzica și efectele sonore, cu volumele din setări. |
| `SaveSystem.cs` | Progresul (niveluri deblocate/terminate, cele mai bune rezultate, ultimul nivel) și setările, salvate local (PlayerPrefs, JSON). |
| `GameSession.cs` | Trecerea între scene (Game se reîncarcă la fiecare nivel, deci nu rămân obiecte sau corutine din nivelul anterior). |

### Editor (generator, nu intră în build)
`CodeBotGenerator` (punct de intrare) apelează în ordine: `TextureGen` (texturi PNG procedurale, iconițe), `MeshGen`
(con, cristal, inel, piatră), `MaterialGen` (materiale URP Lit/Unlit/particule, skybox-uri procedurale), `FontGen`
(font TMP cu diacritice), `AnimGen` (clipuri + Animator Controller), `AudioGen` (sunete sintetizate WAV),
`PrefabGen` (robot, celule, mecanisme, decor, efecte de particule), `DataGen` (niveluri din `Tools/levels.json`, teme, resurse,
skin UI), `SceneGen` + `UiBuilder` (scenele cu interfața și toate legăturile), apoi setările proiectului și lista scenelor de build.
`GenGuard` protejează modificările manuale.

## 7. Animator-ul robotului

- Controller: `Generated/Animations/Robot.controller`, pe obiectul `Robot/Model` (nu pe rădăcină → fără root motion,
  `applyRootMotion = false`; poziția pe grilă este controlată doar de cod).
- Stări: **Idle** (implicită), **Move** (parametrul bool `Moving`), **Jump**, **Interact**, **Success**, **Fail**
  (trigger-e din *Any State*), **Reset** readuce în Idle.
- Clipurile animă piesele robotului (corp, cap, antenă, brațe, picioare): mers cu brațele și picioarele în balans,
  ghemuire și extensie la salt, apăsarea butonului, bucurie (brațele sus), cap plecat la eșec.
- Viteza Animator-ului urmează viteza de execuție aleasă (1× / 2×) și se oprește în pauză.
