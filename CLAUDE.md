# CLAUDE.md – instrucțiuni durabile pentru CodeBot

Proiect de semestru (Sisteme de programare vizuală): joc puzzle 3D Unity „CodeBot – Programează robotul”.
Specificația completă: `Docs/PROJECT_SPEC.md`. Starea curentă și pașii următori: `Docs/PROGRESS.md` (actualizează-l după fiecare etapă).

## Mediu
- Unity **6000.6.4f1**, URP (template local `com.unity.template.urp-blank-17.2.1`), Mac Apple Silicon.
- Editor CLI: `/Applications/Unity/Hub/Editor/6000.6.4f1/Unity.app/Contents/MacOS/Unity`
- Batch mode necesită Unity Hub pornit și autentificat (licență Personal). Dacă proiectul e deschis în alt editor (`Temp/UnityLockfile` activ), NU rula batch mode, NU forța închiderea, NU șterge lockfile-ul.
- Input: doar **Input System** (`activeInputHandler: 1`). Nu folosi `UnityEngine.Input`.

## Reguli
- Lucrează doar în `~/UnityProjects/CodeBot`. Nu atinge alte proiecte (ex. huba-gis) sau alte repository-uri.
- Repository-ul `denisa122004/CodeBot` rămâne **PRIVAT**. Fără force push, fără rescrierea istoricului. Commituri în engleză, push după etape verificate.
- Verifică dimensiunea fișierelor înainte de push; fără builduri/Library/Temp în git.
- Nu încărca nimic în Drive și nu publica jocul online fără instrucțiune explicită.
- Nu afișa tokenuri/secrete.
- UI și documentație în română (cu diacritice); cod și commituri în engleză (comentarii pot fi în română).
- Nu declara ceva testat/funcțional fără verificare reală; nu inventa capturi sau timpi de joc.

## Arhitectură (pe scurt)
- `Assets/CodeBot/Scripts/Core` – logica pură (grilă, comenzi, simulare) – fără MonoBehaviour, testabilă în EditMode.
- `Assets/CodeBot/Scripts/Gameplay` – vizualizarea nivelului, robot, mecanisme, triggers.
- `Assets/CodeBot/Scripts/UI`, `Audio`, `Save` – interfață, sunet, salvare.
- `Assets/CodeBot/Editor` – generatorul (meniu `CodeBot/…`) și validatoarele; nu intră în build.
- `Assets/CodeBot/Tests` – teste EditMode/PlayMode.
- Nivelurile sunt ScriptableObjects (`LevelData`) generate din definițiile din `Editor/LevelDefinitions.cs`.
