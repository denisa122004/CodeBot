# CodeBot – Ghid pentru susținere

Durată orientativă: 8–10 minute de prezentare + întrebări.

## 1. Ce prezint (ordine recomandată)

1. **Ideea (30 s)** – un puzzle 3D în care nu controlezi robotul direct, ci îi scrii un program vizual din blocuri.
   Scopul: repornirea stației de cercetare, în 12 niveluri și 3 zone.
2. **Meniul (1 min)** – Joacă/Continuă, Selectare nivel (lacăte, progres salvat), Cum se joacă, Setări (volume, ecran complet).
3. **Nivelul 1–2 (1 min)** – construiesc programul cu click-uri, apăs Execută; arăt evidențierea comenzii curente,
   animația de mers, rotirea. Arăt o greșeală → mesajul de eșec → reîncercare cu programul păstrat.
4. **Nivelul 4 (1 min)** – consola și poarta: Interacțiune, particule de activare; lovirea porții închise (coliziune reală).
5. **Nivelul 5 sau 7 (1 min)** – grădina: copaci, iarbă, apă, skybox; saltul; căderea în apă; teleportorul.
6. **Nivelul 9 (1 min)** – laserele: bara de ritm, avertizarea portocalie, comanda Așteaptă.
7. **Nivelul 10 (1 min)** – Repetă: grupul vizual, numărul de repetări, numărarea blocurilor, „repetarea 3/5” în timpul execuției.
8. **Unity (2–3 min)** – structura folderelor, un prefab (Robot), Animator-ul robotului, un nivel ca ScriptableObject,
   meniul CodeBot (generatorul), testele din Test Runner.

Pentru demonstrare rapidă: soluțiile sunt în `Solutii_niveluri.md`. Pentru a debloca nivelurile la susținere fără
să le joci pe toate, rezolvă-le din timp pe calculatorul de prezentare (progresul rămâne salvat).

## 2. Cum explic codul

**Fluxul principal** (cel mai important de explicat):
1. Jucătorul apasă butoane → `ProgramPanelUI` adaugă blocuri în `ProgramModel`.
2. La Execută, `ProgramModel.Validate()` verifică grupurile Repetă și limitele.
3. `ProgramCompiler` „desface” buclele într-o listă de pași.
4. `LevelController` rulează o corutină: pentru fiecare pas cere `GridSimulator.Step()` rezultatul logic
   (unde ajunge robotul, ce colectează, dacă eșuează).
5. `RobotView` animă robotul spre noua celulă; trigger-ele Unity (energie, destinație, laser, apă) confirmă evenimentele prin
   `PhysicsEventSync`. Abia apoi se trece la pasul următor.

**De ce logica e separată de fizică?** Ca rezultatul să fie determinist: același program dă mereu același rezultat, indiferent de
viteză sau pauză. Fizica este folosită real pentru detectare (trigger-e, Raycast, Rigidbody la cădere), dar acceptă doar
evenimentele prevăzute de simulator, așa că nu pot apărea colectări duble.

**Întrebări posibile și răspunsuri scurte**
- *Unde sunt coliziunile?* `EnergyCellView.OnTriggerEnter`, `GoalPadView`, `LaserView` (Enter + Stay), `FallZone`,
  `TeleporterView`, senzorul `RobotBumper` pentru obstacole, `RobotView.RaycastConsole` pentru console.
- *Cum funcționează laserele?* Activ la pasul *t* dacă `(t + decalaj) mod perioadă < pași activi`; starea se schimbă
  la finalul fiecărui pas.
- *Cum se salvează progresul?* `SaveSystem` serializează un obiect în JSON și îl scrie în PlayerPrefs.
- *Cum ai creat nivelurile?* Hărți text în `Tools/levels.json` → generatorul creează ScriptableObjects `LevelData`;
  `LevelBuilder` instanțiază prefaburile pentru fiecare caracter al hărții.
- *Cum știi că nivelurile au soluție?* Testele automate rulează soluția fiecărui nivel atât în simulator, cât și în scena
  reală; un test BFS verifică faptul că niciun nivel nu se câștigă fără energie.
- *Animator?* `Robot.controller`: Idle, Move (bool), Jump, Interact, Success, Fail (trigger-e). Fără root motion – poziția o
  controlează codul, Animator-ul animă doar piesele robotului.
- *Ce face generatorul?* Creează prin API-ul Unity toate asset-urile și scenele; dacă modifici manual un fișier generat,
  nu îl suprascrie fără confirmare (amprente SHA-1).

## 3. Ce să ai pregătit
- Buildul `CodeBot.app` pornit o dată înainte (să treacă avertizarea macOS).
- Proiectul deschis în Unity 6000.6.4f1 (prima deschidere durează câteva minute – fă-o din timp).
- `Matrice_cerinte.md` pentru maparea pe grila de notare.
