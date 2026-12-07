# CodeBot – Asset-uri, surse și licențe

Proiectul nu folosește asset-uri cumpărate sau descărcate din Asset Store. Aproape tot conținutul este **generat prin cod**
de scripturile din `Assets/CodeBot/Editor/Generator` și aparține proiectului.

| Asset | Sursă | Licență / observații |
|---|---|---|
| Modele 3D (robot, platforme, ziduri, console, porți, poduri, lasere, teleportoare, copaci, pietre, mașini, decor) | Construite din primitivele Unity (Cube, Sphere, Cylinder, Capsule, Quad, Plane) și din meshuri generate de `MeshGen.cs` (con, prismă, cristal, inel, piatră) | Originale, create pentru proiect |
| Texturi (podele, panouri, metal, apă, iarbă, particule, săgeată) și iconițele interfeței | Generate procedural de `TextureGen.cs` (PNG) | Originale |
| Materiale și skybox-uri | `MaterialGen.cs` – shadere URP Lit/Unlit/Particles și `Skybox/Procedural` (incluse în Unity) | Originale |
| Animații robot (6 clipuri) și Animator Controller | `AnimGen.cs` | Originale |
| Efecte sonore (20) și muzica de fundal (~32 s, în buclă) | Sintetizate de `AudioGen.cs` (unde sinusoidale/triunghiulare, zgomot, anvelope) | Originale |
| Sisteme de particule (colectare, activare, reușită, teleportare, stropi, scântei) | `PrefabGen.cs` | Originale |
| Font **Liberation Sans** | Inclus în „TMP Essential Resources” din pachetul Unity uGUI (`Assets/TextMesh Pro/Fonts/LiberationSans.ttf`) | **SIL Open Font License 1.1** – permite folosirea, includerea și redistribuirea împreună cu software-ul; fontul nu se vinde separat |
| Resursele TextMesh Pro (shadere, setări) | Pachetul Unity uGUI 2.6.0 | Unity Companion License (parte din editorul Unity) |
| Pachete Unity: URP 17.6.0, Input System 1.20.0, uGUI 2.6.0, Test Framework 1.8.0 | Unity Package Manager (incluse în editor) | Unity Companion License / Unity Terms of Service |

Observații:
- Buildul afișează la pornire ecranul standard Unity (setarea implicită a proiectului).
- Nu există conținut generat de servicii externe sau descărcat de pe internet.
