# CodeBot – Predarea (Drive) și distribuirea executabilului

GitHub (repository privat) păstrează istoricul codului, dar **nu înlocuiește predarea în Drive**.

## Ce conține folderul `Predare/`
Se creează cu `bash Tools/make_delivery.sh` (din folderul proiectului, după commit). Folderul nu este versionat în Git.

| Fișier | Conținut |
|---|---|
| `CodeBot_Sursa_Unity6000.6.4f1.zip` | proiectul complet: `Assets`, `Packages`, `ProjectSettings`, `Docs`, `Tools`, `README.md` (fără `Library`, `Temp`, `Logs`, builduri) |
| `CodeBot_macOS.zip` | executabilul macOS `CodeBot.app` (universal: Apple Silicon + Intel) |
| `CodeBot_WebGL.zip` | versiunea pentru browser (necesită un server web local, vezi mai jos) |
| `CodeBot_Documentatie.pdf`, `CodeBot_Documentatie.docx` | documentația de semestru |
| `SHA256SUMS.txt` | sumele de control ale arhivelor |
| `CITESTE.txt` | pașii de pornire |

## Încărcarea în Drive (pași manuali)
1. Creează în Drive un folder, de exemplu `CodeBot – Lupu Denisa Eleonora – 22C41B`.
2. Încarcă **toate** fișierele din `Predare/` (trage-le în fereastra Drive din browser).
3. Verifică că dimensiunile din Drive corespund celor locale.
4. Distribuie folderul îndrumătoarei (Share → adresa ei, drept de vizualizare) sau trimite linkul, după cum s-a cerut la curs.

## Pornirea executabilului macOS
1. Descarcă și dezarhivează `CodeBot_macOS.zip` (dublu-click).
2. Click dreapta pe `CodeBot.app` → **Open** → **Open**. Aplicația nu este semnată cu un certificat Apple, deci la prima
   pornire macOS cere confirmarea. Dacă apare doar „Move to Trash”: System Settings → Privacy & Security → **Open Anyway**.

## Pornirea versiunii WebGL (opțional)
Browserele nu încarcă jocul direct din fișier (`file://`). Din folderul dezarhivat:
```
python3 -m http.server 8000
```
apoi deschide `http://localhost:8000` în Chrome, Safari sau Firefox.

## Deschiderea proiectului sursă
1. Instalează Unity **6000.6.4f1** din Unity Hub (cu *Mac Build Support*; pe Windows – *Windows Build Support*).
2. Dezarhivează `CodeBot_Sursa_Unity6000.6.4f1.zip`.
3. Unity Hub → **Add → Add project from disk** → folderul dezarhivat. Prima deschidere durează câteva minute (se creează `Library`).
4. Scena de pornire: `Assets/CodeBot/Scenes/MainMenu.unity` → **Play**.
