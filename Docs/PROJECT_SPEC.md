# CodeBot – Specificația proiectului (transcrisă din cerința studentei)

> Sursa: mesajul inițial al studentei din 2026-12-07. Text păstrat ca referință durabilă.

## DATELE PROIECTULUI

- Titlu: CodeBot – Programează robotul
- Studentă: Lupu Denisa Eleonora
- Grupa: 22C41B
- Specializare: Calculatoare, anul IV
- Universitatea „Dunărea de Jos” din Galați
- Facultatea de Automatică, Calculatoare, Inginerie Electrică și Electronică
- Îndrumător: Ș.l. dr. ing. Cristina Elena ANTON
- Anul realizării: 2026

Aceste date se folosesc pe coperta documentației și în materialele de prezentare.

## OBIECTIV

Joc Unity 3D complet, funcțional, îngrijit vizual, cu documentație și build executabil. Scenele, obiectele, materialele, prefaburile, animațiile și UI-ul sunt generate/configurate automat prin scripturi de editor. Implementare, verificare și corectare reale; nu doar planuri. Codul trebuie să poată fi explicat la susținere. Nu se promite funcționalitate netestată.

## 1. MEDIUL

- Mac Apple Silicon, Unity 6000.6.4f1, Universal 3D / URP, module macOS Standalone + WebGL.
- Folder: /Users/denisa-eleonoralupu/UnityProjects/CodeBot
- Repository privat: https://github.com/denisa122004/CodeBot
- Se lucrează doar la acest proiect (nu se modifică alte proiecte, inclusiv huba-gis).

## 2. CERINȚELE PROFESOAREI

Joc complex și complet, cel puțin 30 de minute până la finalizare.

Funcționalități: elemente UI; meniu de început (setări, pornire joc etc.); interfață în joc (scor, inventar, viață sau informații relevante); input tastatură și/sau mouse; animații; obiecte programate și coliziuni; logică de joc și mecanici avansate (interacțiuni, inventar, misiuni, pathfinding sau echivalente).

Grila:
1. Deplasare / salt. *(roșu)*
2. Material / textură. *(roșu)*
3. Mediu: copaci / iarbă.
4. Apă / skybox.
5. Lumină / cameră. *(roșu)*
6. Prefabs. *(roșu)*
7. Sistem de particule / teleportare.
8. Meniu. *(roșu)*
9. Sunet.
10. Animații / Animator. *(roșu)*
11. Coliziuni / triggers. *(roșu)*
12. Scripturi. *(roșu)*

Minimum 9 categorii; pentru proiect se acoperă TOATE cele 12 prin elemente reale și vizibile în joc.
Asseturile/pachetele existente sunt permise, dar logica trebuie implementată în proiect.
Bonus opțional: efecte vizuale/sonore, cinematics, multiplayer. Nu se implementează multiplayer; cinematics nu sunt necesare (o scurtă prezentare a obiectivului e suficientă).

Predare: proiectul complet în Drive + versiune executabilă. GitHub nu înlocuiește predarea în Drive. Nu se încarcă în Drive fără acces și instrucțiuni explicite.

## 3. CONCEPTUL JOCULUI

Puzzle 3D: jucătorul programează vizual un robot care repornește o stație de cercetare. Construiește o secvență de comenzi, apasă Execută, robotul o urmează. Dacă nu reușește, corectează programul și reîncearcă. Robotul NU se controlează prin WASD.

Cameră: vedere de sus, înclinată (izometrică); încadrare adaptată nivelului și spațiului UI; robotul și traseele vizibile; camera nu intră în decor.

Deplasare: logică discretă pe grilă cu animație lină. Înainte = o celulă în direcția robotului. Stânga/Dreapta = rotiri de 90°. Salt = trece peste o celulă intermediară și aterizează două celule înainte, dacă destinația și traseul permit (nu prin ziduri sau porți închise). Interacțiune = activează mecanismul din fața robotului. Așteaptă = consumă un pas de simulare. Repetă = execută un grup de comenzi de un număr finit de ori. Reguli consecvente, explicate în tutorial.

## 4. EDITORUL VIZUAL DE COMENZI

Comenzi: Înainte, Rotire stânga, Rotire dreapta, Salt, Interacțiune, Așteaptă, Repetă. Fără editor textual.

Interfața permite: adăugare prin butoane; vizualizare în ordine, cu numere și simboluri; ștergerea comenzii selectate; ștergerea ultimei comenzi; golirea programului; executare; oprire + revenire la starea inițială; reîncercare păstrând programul.

Repetă: grup vizibil cu început și sfârșit clare; număr de repetări 2–5; un singur nivel (fără imbricare); validarea grupurilor incomplete înainte de execuție; limită pentru numărul total de pași.

În execuție: evidențierea comenzii curente și a repetării curente; editare blocată; pauza și oprirea/resetarea disponibile; fără execuții simultane.

Comenzile se deblochează treptat. Se afișează limita de comenzi (dacă există) și se explică modul de numărare.

## 5. NIVELURI ȘI PROGRESIE

12 niveluri în trei zone:

Zona 1 – Laboratorul: 1. tutorial înainte + destinație; 2. rotiri; 3. celule de energie; 4. întrerupător + poartă.
Zona 2 – Grădina tehnologică: 5. salt peste goluri; 6. poduri + mecanisme; 7. mai multe celule + obstacole; 8. salturi + porți + interacțiuni.
Zona 3 – Centrala: 9. lasere periodice + Așteaptă; 10. introducerea lui Repetă; 11. repetiții + mecanisme + sincronizare; 12. puzzle final, repornirea stației.

Primele niveluri scurte și explicative; ulterioarele cer planificare. Țintă 30–45 min la prima parcurgere (nedeclarată verificată fără teste reale). Fără așteptări artificiale.

Pentru fiecare nivel: titlu și obiectiv; poziție + orientare robot; hartă și mecanisme configurabile; comenzi disponibile; celule de energie necesare; condiție de câștig; mesaj de eșec clar; cel puțin o soluție verificată, documentată separat. Soluția nu se afișează automat.

## 6. REGULI ȘI MECANICI

- Zidurile și porțile închise blochează deplasarea.
- Colectabilele se adună o singură dată pe încercare.
- Destinația validează câștigul doar după îndeplinirea obiectivelor.
- Căderea în gol/apă sau laserul activ = eșec.
- Program terminat fără obiectiv = reîncercare.
- Resetarea reface robotul, colectabilele, porțile, podurile, laserele și UI-ul.
- Tranziția la alt nivel / meniu nu lasă corutine sau obiecte active.
- Lasere: ritm determinist legat de pașii simulării, cu avertizare vizuală; moment clar de activare și verificare.
- Determinism: aceeași secvență din aceeași stare inițială = același rezultat; pauza și viteza animațiilor nu schimbă soluția.
- Coliziuni și triggers Unity reale în gameplay (obstacole, colectabile, destinație, pericole), sincronizate cu logica discretă; fără colectare dublă sau evenimente accidentale la resetare.

## 7. INTERFAȚA

Meniu principal: Joacă/Continuă; Selectare nivel; Cum se joacă; Setări; Ieșire (desktop).
În joc: nivel și zonă; obiectiv; celule colectate/necesare; programul vizual; comanda curentă; Execută și Resetează; pauză și meniu.
Final de nivel: mesaj; număr comenzi și încercări; Următorul nivel; Rejoacă; Meniu.
Final nivel 12: ecran final, confirmarea repornirii stației, revenire la selectarea nivelurilor.
Eșec: explicație concretă (obstacol, laser, cădere, obiectiv incomplet); Reîncearcă păstrând programul.
Setări: volum general, muzică, efecte.
Salvare locală a progresului și setărilor; Continuă deschide nivelul potrivit; resetarea progresului doar cu confirmare.
UI în română, font cu diacritice, contrast bun, fără suprapuneri la 1280×720 și 1920×1080. Mouse + scurtături explicate. Fără input accidental prin meniuri suprapuse.

## 8. STIL VIZUAL ȘI AUDIO

Low-poly; robot recognoscibil (corp, cap, ochi luminoși, membre); paletă albastru/cyan, alb/gri, accente portocalii; zone diferite vizual; destinația/obstacolele/elementele interactive ușor de distins.
Include: materiale + cel puțin o textură vizibilă; copaci și iarbă în grădină; apă și skybox într-o zonă exterioară; lumină și umbre; prefaburi (robot, celule, colectabile, mecanisme); particule la colectare, activare, reușită; sunete pentru comenzi, deplasare, salt, colectare, mecanisme, eșec, succes; muzică discretă.
Animator: Animator Controller + clipuri salvate; stări idle, deplasare, salt, interacțiune, succes/eșec; sincronizate cu gameplay-ul; fără root motion care strică mișcarea pe grilă.
Resurse originale sau cu licență permisivă, documentate. Optimizat pentru Mac.

## 9. AUTOMATIZAREA UNITY

Scripturi de editor pentru: scene, niveluri, prefaburi, materiale, Animator Controllers și clipuri, Canvas și legături UI, referințe, lista scenelor de build, configurația URP. Generator re-rulabil fără dubluri și fără a șterge modificări manuale fără avertizare. Scenele și asseturile se salvează pe disc. API-uri Unity, nu YAML scris manual. Batch mode permis când proiectul nu e deschis în altă instanță; nu se forțează închiderea editorului și nu se șterg fișiere de blocare.

## 10. CODUL

C# simplu și clar; separarea logicii (grilă/comenzi, animații, niveluri, UI, sunet, salvare); date configurabile (ScriptableObjects); fără script uriaș; sistemul de input al proiectului (Input System); comentarii utile; fără chei API / servicii externe; offline; cod de editor separat; curățarea corectă a referințelor și evenimentelor.

## 11. VERIFICARE

Compilare; referințe/scripturi lipsă; butoane și tranziții; adăugare/ștergere/validare comenzi; repetiții valide/invalide; oprire și resetare în execuție; pauză/reluare; coliziuni, colectare, porți, poduri, salturi, lasere; câștig și eșec; salvare/reluare progres; fiecare nivel cu soluția sa; niveluri necâștigabile fără obiective; build macOS generat și pornit. Teste automate pentru comenzi și reguli + Play Mode unde e posibil. Listă sinceră a testelor automate vs. manuale. Durata de 30 min se evaluează prin sesiuni reale cu un protocol de testare; nu se inventează timpi.

## 12. GITHUB

Repository PRIVAT (denisa122004). Se păstrează .meta/GUID-uri; se includ Assets, Packages, ProjectSettings; se exclud cache, loguri, temporare, credențiale, builduri. Atribute git corecte (nu toate .asset ca text). Git LFS doar dacă e necesar. Verificarea dimensiunii fișierelor înainte de push. Commituri descriptive în engleză, push după fiecare etapă verificată. Fără force push, fără rescrierea istoricului, fără alte repository-uri. La final: local main sincronizat cu origin/main.

## 13. DOCUMENTAȚIA ȘI PREDAREA

În Docs: descriere și obiective; structura proiectului; tehnologii; instalare/deschidere/rulare; scripturi și mecanici; niveluri; soluții (fișier separat); asseturi, surse, licențe; rezultatele verificărilor și limitări; ghid de susținere; matricea celor 12 cerințe.

Documentația de semestru: copertă (universitate, facultate, PROIECT DE SEMESTRU, disciplina Sisteme de programare vizuală, tema, îndrumător, studentă, grupa, Galați 2026); cuprins; 1. Introducere și tipul jocului; 2. Platforma Unity și asseturile; 3. Tehnologiile, logica și scopul jocului; 4. Prezentarea aplicației (capturi reale); 5. Concluzii; 6. Bibliografie/webografie. DOCX și PDF dacă se pot genera și verifica; altfel Markdown + instrucțiuni de conversie.

Predare: build macOS; build WebGL opțional; arhivă ZIP a surselor (Assets, Packages, ProjectSettings, Docs; fără Library/Temp); buildurile separat; instrucțiuni pentru Drive. Verificarea arhivelor. Repository-ul nu devine public; jocul nu se publică online fără instrucțiune separată.

## 14. MODUL DE LUCRU

Ordinea: 1) proiect URP; 2) un nivel complet jucabil; 3) toate mecanicile + editorul de comenzi; 4) 12 niveluri + soluții verificate; 5) meniuri, setări, progres; 6) aspect, Animator, sunete, efecte; 7) testare, builduri, documentație.
Lucru autonom; intervenția studentei doar pentru blocaje reale. Raport scurt la fiecare etapă (ce funcționează, ce s-a verificat, ce rămâne, commit/push). Starea se păstrează în Docs/PROGRESS.md.
