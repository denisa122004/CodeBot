# CodeBot – Protocol de testare cu jucători (durata de joc)

Cerința de minimum 30 de minute se poate verifica doar cu jucători reali care nu cunosc soluțiile.
Până la completarea tabelului de mai jos, **durata de joc nu este măsurată** și nu trebuie declarată ca verificată.

## Pregătire
1. Folosește buildul final (`CodeBot.app`). Înainte de sesiune: meniul principal → Setări → **Resetează progresul**.
2. Participantul nu a văzut soluțiile (`Solutii_niveluri.md`) și nu a jucat înainte.
3. Explică doar: „Este un joc în care programezi un robot. Citește indicațiile din joc.” Nu oferi ajutor în primele 3 minute
   pe nivel; după aceea poți spune doar: „Ai încercat butonul Indiciu?”.
4. Cronometrează cu telefonul, de la apăsarea „Joacă” până la ecranul „Stația a fost repornită!” (sau până la oprire).

## Ce notezi pentru fiecare nivel
| Participant | Nivel | Timp (min) | Încercări (din ecranul de reușită) | A folosit Indiciul? | A cerut ajutor? | Observații (blocaje, confuzii, bug-uri) |
|---|---|---|---|---|---|---|
| P1 | 1 | | | | | |
| P1 | 2 | | | | | |
| … | … | | | | | |

La final: timpul total, nivelul la care s-a oprit (dacă nu a terminat) și 2–3 întrebări:
- Ce a fost cel mai greu de înțeles?
- A existat un nivel frustrant? De ce?
- Interfața a fost clară (butoane, mesaje de eroare, bara laserelor)?

## Interpretare și ajustare
- Țintă: 30–45 de minute pentru prima parcurgere completă.
- Dacă un nivel durează peste ~8 minute pentru majoritatea participanților → clarifică indiciul sau simplifică harta.
- Dacă primele niveluri se termină în sub 1 minut → este în regulă (sunt explicative); nu se adaugă așteptări artificiale.
- Modificările de niveluri se fac în `Tools/levels.json`, se verifică cu `python3 Tools/level_solver.py <nr>`, apoi
  **CodeBot → Doar nivelurile** în Unity și se rulează testele (soluțiile din JSON sunt verificate automat).

## Rezultate
_De completat după sesiuni (nu s-au desfășurat încă sesiuni cu jucători)._
