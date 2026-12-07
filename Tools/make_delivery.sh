#!/bin/bash
# Creează folderul Predare/ cu arhivele pentru Drive. Rulează din rădăcina proiectului, după commit.
# Sursele se iau cu `git archive` din commitul curent → arhiva conține exact fișierele versionate
# (fără Library, Temp, Logs, builduri). Nu încarcă nimic nicăieri.
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=Predare
if [ -n "$(git status --porcelain)" ]; then
  echo "Există modificări necomise – fă commit înainte (arhiva surselor se ia din commit)." >&2; exit 1
fi
[ -d Builds/macOS/CodeBot.app ] || { echo "Lipsește Builds/macOS/CodeBot.app" >&2; exit 1; }
rm -rf "$OUT"; mkdir -p "$OUT"
COMMIT=$(git rev-parse --short HEAD)

git archive --format=zip --prefix=CodeBot/ -o "$OUT/CodeBot_Sursa_Unity6000.6.4f1.zip" HEAD
ditto -c -k --sequesterRsrc --keepParent Builds/macOS/CodeBot.app "$OUT/CodeBot_macOS.zip"
if [ -f Builds/WebGL/index.html ]; then
  (cd Builds && ditto -c -k --keepParent WebGL "../$OUT/CodeBot_WebGL.zip")
fi
cp Docs/Documentatie_semestru/CodeBot_Documentatie.pdf "$OUT/"
cp Docs/Documentatie_semestru/CodeBot_Documentatie.docx "$OUT/"

cat > "$OUT/CITESTE.txt" <<EOF
CodeBot – Programează robotul
Proiect de semestru, Sisteme de programare vizuală – Lupu Denisa Eleonora, grupa 22C41B, UGAL 2026
Versiunea surselor: commit $COMMIT

1. Jocul (macOS): dezarhivează CodeBot_macOS.zip, apoi click dreapta pe CodeBot.app -> Open -> Open
   (aplicația nu este semnată cu certificat Apple; la prima pornire macOS cere confirmarea).
2. Jocul în browser (opțional): dezarhivează CodeBot_WebGL.zip, în folderul WebGL rulează
   "python3 -m http.server 8000" și deschide http://localhost:8000
3. Proiectul Unity: instalează Unity 6000.6.4f1 din Unity Hub, dezarhivează CodeBot_Sursa_Unity6000.6.4f1.zip,
   Unity Hub -> Add -> Add project from disk -> folderul CodeBot. Scena de pornire:
   Assets/CodeBot/Scenes/MainMenu.unity -> Play.
4. Documentația: CodeBot_Documentatie.pdf / .docx; detalii suplimentare în CodeBot/Docs/ din arhiva surselor
   (soluțiile nivelurilor: Docs/Solutii_niveluri.md).
EOF

(cd "$OUT" && shasum -a 256 *.zip *.pdf *.docx > SHA256SUMS.txt)

# verificări de integritate
for z in "$OUT"/*.zip; do unzip -tq "$z" >/dev/null && echo "OK  $(basename "$z")"; done
if unzip -l "$OUT/CodeBot_Sursa_Unity6000.6.4f1.zip" | grep -qE 'CodeBot/(Library|Temp|Logs|Builds|obj)/'; then
  echo "EROARE: arhiva surselor conține foldere generate" >&2; exit 1
fi
ls -lh "$OUT"
