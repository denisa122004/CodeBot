#!/bin/bash
# Creează folderul Predare/ cu arhivele pentru Drive. Rulează din rădăcina proiectului, după commit.
# Arhiva surselor conține DOAR căile din Tools/predare_fisiere.txt, luate cu `git archive` din commitul curent:
# fără .git, configurări locale ale asistenților (CLAUDE.md, .claude), notițe interne de lucru (Docs/PROGRESS.md,
# Docs/PROJECT_SPEC.md), Library, Temp, Logs, cache-uri, builduri sau setări personale (UserSettings, .vscode).
# Nu șterge nimic din proiectul de lucru și nu încarcă nimic nicăieri.
set -euo pipefail
cd "$(dirname "$0")/.."
OUT=Predare
LIST=Tools/predare_fisiere.txt

if [ -n "$(git status --porcelain)" ]; then
  echo "Există modificări necomise – fă commit înainte (arhiva surselor se ia din commit)." >&2; exit 1
fi
[ -d Builds/macOS/CodeBot.app ] || { echo "Lipsește Builds/macOS/CodeBot.app" >&2; exit 1; }
[ -f Builds/WebGL/index.html ] || { echo "Lipsește Builds/WebGL" >&2; exit 1; }

PATHS=()
while IFS= read -r line; do
  line="${line%%#*}"; line="$(echo "$line" | xargs)"
  [ -z "$line" ] && continue
  git ls-files --error-unmatch "$line" >/dev/null 2>&1 || { echo "Cale inexistentă în Git: $line" >&2; exit 1; }
  PATHS+=("$line")
done < "$LIST"

rm -rf "$OUT"; mkdir -p "$OUT"
COMMIT=$(git rev-parse --short HEAD)
SRC_ZIP="$OUT/CodeBot_Sursa_Unity6000.6.4f1.zip"

git archive --format=zip --prefix=CodeBot/ -o "$SRC_ZIP" HEAD -- "${PATHS[@]}"
ditto -c -k --sequesterRsrc --keepParent Builds/macOS/CodeBot.app "$OUT/CodeBot_macOS.zip"
(cd Builds && ditto -c -k --keepParent WebGL "../$OUT/CodeBot_WebGL.zip")
cp Docs/Documentatie_semestru/CodeBot_Documentatie.pdf "$OUT/"
cp Docs/Documentatie_semestru/CodeBot_Documentatie.docx "$OUT/"

cat > "$OUT/CITESTE.txt" <<EOF
CodeBot – Programează robotul
Proiect de semestru, Sisteme de programare vizuală – Lupu Denisa Eleonora, grupa 22C41B, Calculatoare, anul IV
Îndrumător: Ș.l. dr. ing. Cristina Elena ANTON – Galați, 2026
Versiunea surselor: commit $COMMIT

1. Jocul (macOS): dezarhivează CodeBot_macOS.zip, apoi click dreapta pe CodeBot.app -> Open -> Open
   (aplicația nu este semnată cu certificat Apple; la prima pornire macOS cere confirmarea).
2. Jocul în browser (opțional, neverificat complet): dezarhivează CodeBot_WebGL.zip, în folderul WebGL rulează
   "python3 -m http.server 8000" și deschide http://localhost:8000
3. Proiectul Unity: instalează Unity 6000.6.4f1 din Unity Hub, dezarhivează CodeBot_Sursa_Unity6000.6.4f1.zip,
   Unity Hub -> Add -> Add project from disk -> folderul CodeBot. Scena de pornire:
   Assets/CodeBot/Scenes/MainMenu.unity -> Play.
4. Documentația: CodeBot_Documentatie.pdf / .docx; detalii în CodeBot/Docs/ din arhiva surselor
   (soluțiile nivelurilor: Docs/Solutii_niveluri.md; licențe: Docs/Asseturi_si_licente.md).
EOF

# lista conținutului arhivei surselor (pentru verificare)
unzip -Z1 "$SRC_ZIP" > "$OUT/CONTINUT_SURSA.txt"

(cd "$OUT" && shasum -a 256 *.zip *.pdf *.docx CITESTE.txt CONTINUT_SURSA.txt > SHA256SUMS.txt)

# ---- verificări ----
for z in "$OUT"/*.zip; do unzip -tq "$z" >/dev/null && echo "OK  integritate $(basename "$z")"; done
(cd "$OUT" && shasum -a 256 -c -s SHA256SUMS.txt) && echo "OK  sume de control"
FORBIDDEN='(^|/)(\.git|\.claude|\.vscode|Library|Temp|Logs|obj|UserSettings|Builds|Predare)(/|$)|(^|/)CLAUDE\.md$|Docs/PROGRESS\.md$|Docs/PROJECT_SPEC\.md$|\.csproj$|\.slnx?$|\.DS_Store$'
if grep -qE "$FORBIDDEN" "$OUT/CONTINUT_SURSA.txt"; then
  echo "EROARE: arhiva surselor conține fișiere excluse:" >&2; grep -E "$FORBIDDEN" "$OUT/CONTINUT_SURSA.txt" >&2; exit 1
fi
echo "OK  fără fișiere excluse ($(wc -l < "$OUT/CONTINUT_SURSA.txt" | xargs) intrări)"
TMP=$(mktemp -d); unzip -q "$SRC_ZIP" -d "$TMP"
# scriptul acesta conține chiar șabloanele de căutare, deci este exclus din scanare
HITS=$(grep -rIlE "ghp_[A-Za-z0-9]{20}|github_pat_|gho_[A-Za-z0-9]{20}|BEGIN [A-Z ]*PRIVATE KEY|/Users/" "$TMP" | grep -v "/Tools/make_delivery.sh$" || true)
if [ -n "$HITS" ]; then
  echo "EROARE: posibil secret sau cale personală în arhivă:" >&2; echo "$HITS" >&2; rm -rf "$TMP"; exit 1
fi
MISSING_META=$(cd "$TMP/CodeBot" && find Assets -mindepth 1 ! -name '*.meta' | while read -r f; do [ -e "$f.meta" ] || echo "$f"; done | head -5)
rm -rf "$TMP"
[ -z "$MISSING_META" ] && echo "OK  fiecare fișier/folder din Assets are .meta" || { echo "EROARE: lipsesc .meta pentru: $MISSING_META" >&2; exit 1; }
echo "OK  fără secrete sau căi personale"
ls -lh "$OUT"
