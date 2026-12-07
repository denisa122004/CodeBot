#!/bin/bash
# Exportă documentația de semestru: HTML (sursa) → DOCX → Microsoft Word (actualizează cuprinsul și câmpurile,
# salvează DOCX-ul) → PDF exportat de Word. Astfel DOCX și PDF au aceeași paginare și același cuprins.
# Necesită Microsoft Word pentru macOS. Rulează din rădăcina proiectului: bash Tools/export_docs.sh
set -euo pipefail
cd "$(dirname "$0")/.."
DOCS=Docs/Documentatie_semestru
SRC=$DOCS/CodeBot_documentatie.html
# Word este „sandboxed”: lucrăm în containerul lui ca să nu apară cereri de acces la fișiere
WORK="$HOME/Library/Containers/com.microsoft.Word/Data/Documents/codebot_export"
mkdir -p "$WORK"
rm -f "$WORK/CodeBot_Documentatie.docx" "$WORK/CodeBot_Documentatie.pdf"

python3 Tools/html_to_docx.py "$SRC" "$WORK/CodeBot_Documentatie.docx"

osascript <<EOF
tell application "Microsoft Word"
  set d to open file name "$WORK/CodeBot_Documentatie.docx"
  -- două actualizări: a doua corectează numerele de pagină după ce cuprinsul și-a ocupat locul final
  update (table of contents 1 of d)
  repaginate d
  update (table of contents 1 of d)
  save d
  save as d file name "$WORK/CodeBot_Documentatie.pdf" file format format PDF
  close d saving no
end tell
EOF

cp "$WORK/CodeBot_Documentatie.docx" "$DOCS/CodeBot_Documentatie.docx"
cp "$WORK/CodeBot_Documentatie.pdf" "$DOCS/CodeBot_Documentatie.pdf"
ls -l "$DOCS"
