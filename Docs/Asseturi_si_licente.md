# CodeBot – Asset-uri, surse și licențe

Nu au fost cumpărate și nu au fost importate pachete de asset-uri din Asset Store. Modelele, texturile, materialele,
animațiile, efectele de particule și sunetele sunt **generate procedural** de scripturile din `Assets/CodeBot/Editor/Generator`.
Resursele externe sunt fontul Liberation Sans (din resursele TextMeshPro) și pachetele/shaderele Unity, enumerate mai jos
împreună cu licențele lor.

| Asset | Sursă | Licență / observații |
|---|---|---|
| Modele 3D (robot, platforme, ziduri, console, porți, poduri, lasere, teleportoare, copaci, pietre, mașini, decor) | Construite din primitivele Unity (Cube, Sphere, Cylinder, Capsule, Quad, Plane) și din meshuri generate de `MeshGen.cs` (con, prismă, cristal, inel, piatră) | Originale, create pentru proiect |
| Texturi (podele, panouri, metal, apă, iarbă, particule, săgeată) și iconițele interfeței | Generate procedural de `TextureGen.cs` (PNG) | Originale |
| Materiale și skybox-uri | `MaterialGen.cs` – shadere URP Lit/Unlit/Particles și `Skybox/Procedural` (incluse în Unity) | Originale |
| Animații robot (6 clipuri) și Animator Controller | `AnimGen.cs` | Originale |
| Efecte sonore (20) și muzica de fundal (~32 s, în buclă) | Sintetizate de `AudioGen.cs` (unde sinusoidale/triunghiulare, zgomot, anvelope) | Originale |
| Sisteme de particule (colectare, activare, reușită, teleportare, stropi, scântei) | `PrefabGen.cs` | Originale |
| Font **Liberation Sans** (și fontul SDF `CodeBot SDF` generat din el) | „TMP Essential Resources” din pachetul Unity uGUI/TextMeshPro (`Assets/TextMesh Pro/Fonts/LiberationSans.ttf`) | **SIL Open Font License 1.1** – textul licenței este inclus în `Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt`. Atribuire: „Digitized data copyright (c) 2010 Google Corporation with Reserved Font Arimo, Tinos and Cousine. Copyright (c) 2012 Red Hat, Inc. with Reserved Font Name Liberation.” Fontul poate fi folosit și redistribuit împreună cu software-ul, dar nu vândut separat. |
| Resursele TextMesh Pro (shadere, setări) | Pachetul Unity uGUI 2.6.0 | Unity Companion License (parte din editorul Unity) |
| Pachete Unity: URP 17.6.0, Input System 1.20.0, uGUI 2.6.0, Test Framework 1.8.0 | Unity Package Manager (incluse în editor) | Unity Companion License / Unity Terms of Service |

Observații:
- Buildul afișează la pornire ecranul standard Unity (setarea implicită a proiectului).
- Licența OFL și atribuirea fontului trebuie păstrate în orice redistribuire a proiectului (sunt incluse în arhiva surselor).
