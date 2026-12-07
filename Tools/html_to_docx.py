"""Convertește documentația de semestru (HTML simplu) în DOCX, doar cu biblioteca standard Python.

Folosire: python3 Tools/html_to_docx.py Docs/Documentatie_semestru/CodeBot_documentatie.html <ieșire.docx>

Suportă exact elementele folosite în documentație: h1-h3, p, ul/ol/li, table, figure/img/figcaption, b/i/code, br.
Coperta (div.cover) este reconstruită cu paragrafe centrate; cuprinsul devine un câmp TOC Word
(se actualizează la deschidere, cu numerele de pagină).
"""
import html, os, re, struct, sys, zipfile
from html.parser import HTMLParser

SRC, OUT = sys.argv[1], sys.argv[2]
BASE = os.path.dirname(os.path.abspath(SRC))


def jpeg_size(path):
    with open(path, 'rb') as f:
        data = f.read()
    i = 2
    while i < len(data):
        if data[i] != 0xFF:
            i += 1; continue
        marker = data[i + 1]
        if marker in (0xC0, 0xC1, 0xC2):
            h, w = struct.unpack('>HH', data[i + 5:i + 9]); return w, h
        seg = struct.unpack('>H', data[i + 2:i + 4])[0]
        i += 2 + seg
    raise ValueError('JPEG fără dimensiuni: ' + path)


class Doc(HTMLParser):
    """Transformă HTML-ul într-o listă de blocuri: (tip, ...)."""

    def __init__(self):
        super().__init__(convert_charrefs=True)
        self.blocks, self.runs, self.fmt = [], None, []
        self.block_kind, self.list_stack, self.table, self.row, self.cell = None, [], None, None, None
        self.skip_depth, self.cover_depth, self.toc_depth, self.depth = 0, 0, 0, 0
        self.figure, self.cover_lines = None, []

    # -- utilitare
    def start_block(self, kind):
        self.runs, self.block_kind = [], kind

    def end_block(self):
        if self.runs is None:
            return
        runs, kind = self.runs, self.block_kind
        self.runs = None
        if self.cell is not None and kind == 'cell':
            self.cell.extend(runs); return
        if not any(t.strip() for t, _ in runs if t != '\n'):
            return
        self.blocks.append((kind, runs))

    def handle_starttag(self, tag, attrs):
        a = dict(attrs); self.depth += 1
        cls = a.get('class', '')
        if self.cover_depth:
            if tag == 'br':
                self.cover_lines[-1][1].append('\n')
            elif tag == 'div' and cls:
                self.cover_lines.append((cls, []))
            elif tag == 'div':
                self.cover_lines.append(('person', []))
            elif tag == 'b':
                self.cover_lines[-1][1].append('<b>')
            if tag not in ('br', 'img', 'meta'):
                self.cover_depth += 1
            return
        if tag == 'div' and 'cover' in cls:
            self.cover_depth = 1; return
        if tag in ('style', 'title', 'head'):
            self.skip_depth += 1; return
        if tag == 'ol' and 'toc' in cls:
            self.toc_depth = 1; self.blocks.append(('toc',)); return
        if self.toc_depth:
            self.toc_depth += 1; return
        if tag in ('h1', 'h2', 'h3'):
            self.start_block('tochead' if 'toc-title' in cls else tag)
        elif tag == 'p':
            self.start_block('note' if 'note' in cls else 'p')
        elif tag in ('ul', 'ol'):
            self.list_stack.append([tag, 0])
        elif tag == 'li':
            self.list_stack[-1][1] += 1
            self.start_block(('li', self.list_stack[-1][0], self.list_stack[-1][1]))
        elif tag == 'table':
            self.table = []
        elif tag == 'tr':
            self.row = []
        elif tag in ('td', 'th'):
            self.cell = []; self.row.append((tag == 'th', self.cell)); self.start_block('cell')
        elif tag == 'figure':
            self.figure = {'src': None, 'caption': ''}
        elif tag == 'img' and self.figure is not None:
            self.figure['src'] = a['src']
        elif tag == 'figcaption':
            self.start_block('caption')
        elif tag in ('b', 'strong'):
            self.fmt.append('b')
        elif tag in ('i', 'em'):
            self.fmt.append('i')
        elif tag == 'code':
            self.fmt.append('code')
        elif tag == 'br' and self.runs is not None:
            self.runs.append(('\n', ()))

    def handle_endtag(self, tag):
        self.depth -= 1
        if self.cover_depth:
            self.cover_depth -= 1
            if tag == 'b':
                self.cover_lines[-1][1].append('</b>')
            if self.cover_depth == 0:
                self.blocks.append(('cover', self.cover_lines))
            return
        if tag in ('style', 'title', 'head'):
            self.skip_depth -= 1; return
        if self.toc_depth:
            self.toc_depth -= 1; return
        if tag in ('h1', 'h2', 'h3', 'p', 'li', 'figcaption'):
            if tag == 'figcaption' and self.figure is not None:
                self.figure['caption'] = ''.join(t for t, _ in self.runs); self.runs = None
            else:
                self.end_block()
        elif tag in ('ul', 'ol'):
            self.list_stack.pop()
        elif tag in ('td', 'th'):
            self.end_block(); self.cell = None
        elif tag == 'tr':
            self.table.append(self.row); self.row = None
        elif tag == 'table':
            self.blocks.append(('table', self.table)); self.table = None
        elif tag == 'figure':
            self.blocks.append(('figure', self.figure)); self.figure = None
        elif tag in ('b', 'strong', 'i', 'em', 'code') and self.fmt:
            self.fmt.pop()

    def handle_data(self, data):
        if self.skip_depth or self.toc_depth:
            return
        if self.cover_depth:
            if self.cover_lines:
                t = re.sub(r'\s+', ' ', data)
                if t.strip():
                    self.cover_lines[-1][1].append(t.strip())
            return
        if self.runs is None:
            return
        t = re.sub(r'\s+', ' ', data)
        if t:
            self.runs.append((t, tuple(self.fmt)))


p = Doc(); p.feed(open(SRC, encoding='utf-8').read())


# ---------------- scrierea WordprocessingML ----------------
def esc(t):
    return html.escape(t, quote=False)


def run(text, fmt=(), size=None, bold=False, italic=False):
    props = []
    if 'b' in fmt or bold: props.append('<w:b/>')
    if 'i' in fmt or italic: props.append('<w:i/>')
    if 'code' in fmt: props.append('<w:rFonts w:ascii="Menlo" w:hAnsi="Menlo" w:cs="Menlo"/><w:sz w:val="19"/>')
    if size: props.append(f'<w:sz w:val="{size}"/><w:szCs w:val="{size}"/>')
    rpr = f'<w:rPr>{"".join(props)}</w:rPr>' if props else ''
    if text == '\n':
        return f'<w:r>{rpr}<w:br/></w:r>'
    return f'<w:r>{rpr}<w:t xml:space="preserve">{esc(text)}</w:t></w:r>'


def runs_xml(runs, strip=True):
    out, first = [], True
    for i, (t, f) in enumerate(runs):
        if strip and first: t = t.lstrip()
        if strip and i == len(runs) - 1: t = t.rstrip()
        if t == '' : continue
        first = False
        out.append(run(t, f))
    return ''.join(out)


def para(content, style=None, align=None, spacing_after=None, keep_next=False, page_break_before=False, ind=None):
    ppr = []
    if style: ppr.append(f'<w:pStyle w:val="{style}"/>')
    if keep_next: ppr.append('<w:keepNext/>')
    if page_break_before: ppr.append('<w:pageBreakBefore/>')
    if spacing_after is not None: ppr.append(f'<w:spacing w:after="{spacing_after}"/>')
    if ind: ppr.append(f'<w:ind w:left="{ind[0]}" w:hanging="{ind[1]}"/>')
    if align: ppr.append(f'<w:jc w:val="{align}"/>')
    return f'<w:p><w:pPr>{"".join(ppr)}</w:pPr>{content}</w:p>'


body, rels, media = [], [], []
img_id = 0
EMU_CM = 360000

for b in p.blocks:
    kind = b[0]
    if kind == 'cover':
        lines = b[1]
        get = lambda c: next((l for cls, l in lines if cls == c), [])
        top = ' '.join(get('top')).replace(' \n ', '\n').split('\n')
        body.append(para(''.join(run(t.strip(), bold=True, size=28) + ('' if i == len(top) - 1 else run('\n')) for i, t in enumerate(top)), align='center', spacing_after=2400))
        body.append(para(run('PROIECT DE SEMESTRU', bold=True, size=52), align='center', spacing_after=360))
        body.append(para(run('Disciplina: Sisteme de programare vizuală', size=28), align='center', spacing_after=160))
        body.append(para(run('Tema:', size=28), align='center', spacing_after=160))
        body.append(para(run('CodeBot – Programează robotul', bold=True, size=40), align='center', spacing_after=2600))
        cells = [('Îndrumător:', ['Ș.l. dr. ing. Cristina Elena ANTON']),
                 ('Studentă:', ['Lupu Denisa Eleonora', 'Grupa 22C41B', 'Calculatoare, anul IV'])]
        tc = []
        for i, (h, ls) in enumerate(cells):
            content = para(run(h, bold=True, size=26), align='left' if i == 0 else 'left') + ''.join(para(run(l, size=26)) for l in ls)
            tc.append(f'<w:tc><w:tcPr><w:tcW w:w="4600" w:type="dxa"/></w:tcPr>{content}</w:tc>')
        body.append('<w:tbl><w:tblPr><w:tblW w:w="9200" w:type="dxa"/><w:tblBorders><w:top w:val="nil"/><w:left w:val="nil"/><w:bottom w:val="nil"/><w:right w:val="nil"/><w:insideH w:val="nil"/><w:insideV w:val="nil"/></w:tblBorders></w:tblPr>'
                    '<w:tblGrid><w:gridCol w:w="4600"/><w:gridCol w:w="4600"/></w:tblGrid><w:tr>' + ''.join(tc) + '</w:tr></w:tbl>')
        body.append(para('', spacing_after=2200))
        body.append(para(run('Galați, 2026', bold=True, size=28), align='center'))
    elif kind == 'toc':
        # titlul „Cuprins” a fost deja emis ca h1; aici câmpul TOC
        body.append('<w:p><w:r><w:fldChar w:fldCharType="begin" w:dirty="true"/></w:r>'
                    '<w:r><w:instrText xml:space="preserve"> TOC \\o "1-2" \\h \\z \\u </w:instrText></w:r>'
                    '<w:r><w:fldChar w:fldCharType="separate"/></w:r>'
                    '<w:r><w:t>Cuprinsul se actualizează automat la deschidere (sau: click dreapta → Actualizare câmp).</w:t></w:r>'
                    '<w:r><w:fldChar w:fldCharType="end"/></w:r></w:p>')
    elif kind == 'tochead':
        body.append(para(runs_xml(b[1]), style='TOCHeading'))
    elif kind in ('h1', 'h2', 'h3'):
        style = {'h1': 'Heading1', 'h2': 'Heading2', 'h3': 'Heading3'}[kind]
        body.append(para(runs_xml(b[1]), style=style))
    elif kind == 'p':
        body.append(para(runs_xml(b[1]), style='BodyText', align='both'))
    elif kind == 'note':
        body.append(para(runs_xml(b[1]), style='Note'))
    elif kind == 'caption':
        body.append(para(runs_xml(b[1]), style='Caption', align='center'))
    elif isinstance(kind, tuple) and kind[0] == 'li':
        _, lt, n = kind
        bullet = f'{n}.\t' if lt == 'ol' else '•\t'
        body.append(para(run(bullet) + runs_xml(b[1]), style='BodyText', ind=(567, 340)))
    elif kind == 'table':
        rows = b[1]
        ncol = max(len(r) for r in rows)
        width = 9200
        # lățimi: prima coloană îngustă dacă e număr
        first_short = all(len(''.join(t for t, _ in r[0][1]).strip()) <= 4 for r in rows)
        if first_short and ncol > 2:
            ws = [700] + [int((width - 700) / (ncol - 1))] * (ncol - 1)
        else:
            ws = [int(width / ncol)] * ncol
        trs = []
        for ri, r in enumerate(rows):
            last = ri == len(rows) - 1
            tcs = []
            for ci, (is_h, cr) in enumerate(r):
                shade = '<w:shd w:val="clear" w:color="auto" w:fill="E6E6E6"/>' if is_h else ''
                fmt_runs = [(t, f + (('b',) if is_h else ())) for t, f in cr]
                # keepNext pe toate rândurile în afară de ultimul → tabelul nu se rupe între pagini
                tcs.append(f'<w:tc><w:tcPr><w:tcW w:w="{ws[ci]}" w:type="dxa"/>{shade}</w:tcPr>{para(runs_xml(fmt_runs), style="TableText", keep_next=not last)}</w:tc>')
            hdr = '<w:tblHeader/>' if ri == 0 and r and r[0][0] else ''
            trs.append(f'<w:tr><w:trPr><w:cantSplit/>{hdr}</w:trPr>' + ''.join(tcs) + '</w:tr>')
        grid = ''.join(f'<w:gridCol w:w="{w}"/>' for w in ws)
        body.append('<w:tbl><w:tblPr><w:tblStyle w:val="TableGrid"/><w:tblW w:w="9200" w:type="dxa"/>'
                    '<w:tblBorders><w:top w:val="single" w:sz="4" w:color="777777"/><w:left w:val="single" w:sz="4" w:color="777777"/>'
                    '<w:bottom w:val="single" w:sz="4" w:color="777777"/><w:right w:val="single" w:sz="4" w:color="777777"/>'
                    '<w:insideH w:val="single" w:sz="4" w:color="777777"/><w:insideV w:val="single" w:sz="4" w:color="777777"/></w:tblBorders>'
                    '<w:tblCellMar><w:left w:w="80" w:type="dxa"/><w:right w:w="80" w:type="dxa"/></w:tblCellMar></w:tblPr>'
                    f'<w:tblGrid>{grid}</w:tblGrid>' + ''.join(trs) + '</w:tbl>')
        body.append(para('', spacing_after=0))
    elif kind == 'figure':
        fig = b[1]
        path = os.path.normpath(os.path.join(BASE, fig['src']))
        w, h = jpeg_size(path)
        img_id += 1
        name = f'image{img_id}.jpg'
        media.append((name, path))
        rid = f'rIdImg{img_id}'
        rels.append(f'<Relationship Id="{rid}" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/image" Target="media/{name}"/>')
        cx = int(12.5 * EMU_CM); cy = int(cx * h / w)
        drawing = (f'<w:r><w:drawing><wp:inline distT="0" distB="0" distL="0" distR="0"><wp:extent cx="{cx}" cy="{cy}"/>'
                   f'<wp:docPr id="{img_id}" name="Imagine {img_id}"/>'
                   '<wp:cNvGraphicFramePr><a:graphicFrameLocks noChangeAspect="1"/></wp:cNvGraphicFramePr>'
                   '<a:graphic><a:graphicData uri="http://schemas.openxmlformats.org/drawingml/2006/picture"><pic:pic>'
                   f'<pic:nvPicPr><pic:cNvPr id="{img_id}" name="{name}"/><pic:cNvPicPr/></pic:nvPicPr>'
                   f'<pic:blipFill><a:blip r:embed="{rid}"/><a:stretch><a:fillRect/></a:stretch></pic:blipFill>'
                   f'<pic:spPr><a:xfrm><a:off x="0" y="0"/><a:ext cx="{cx}" cy="{cy}"/></a:xfrm><a:prstGeom prst="rect"><a:avLst/></a:prstGeom>'
                   '<a:ln w="6350"><a:solidFill><a:srgbClr val="999999"/></a:solidFill></a:ln></pic:spPr>'
                   '</pic:pic></a:graphicData></a:graphic></wp:inline></w:drawing></w:r>')
        body.append(para(drawing, align='center', keep_next=True, spacing_after=60))
        body.append(para(run(fig['caption'], italic=True, size=21), style='Caption', align='center'))

sect = ('<w:sectPr><w:footerReference w:type="default" r:id="rIdFooter"/><w:pgSz w:w="11906" w:h="16838"/>'
        '<w:pgMar w:top="1247" w:right="1134" w:bottom="1247" w:left="1418" w:header="708" w:footer="567" w:gutter="0"/>'
        '<w:titlePg/></w:sectPr>')

NS = ('xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main" '
      'xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships" '
      'xmlns:wp="http://schemas.openxmlformats.org/drawingml/2006/wordprocessingDrawing" '
      'xmlns:a="http://schemas.openxmlformats.org/drawingml/2006/main" '
      'xmlns:pic="http://schemas.openxmlformats.org/drawingml/2006/picture"')
document = f'<?xml version="1.0" encoding="UTF-8" standalone="yes"?><w:document {NS}><w:body>{"".join(body)}{sect}</w:body></w:document>'

styles = '''<?xml version="1.0" encoding="UTF-8" standalone="yes"?>
<w:styles xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
<w:docDefaults><w:rPrDefault><w:rPr><w:rFonts w:ascii="Times New Roman" w:hAnsi="Times New Roman" w:cs="Times New Roman" w:eastAsia="Times New Roman"/><w:sz w:val="24"/><w:szCs w:val="24"/><w:lang w:val="ro-RO"/></w:rPr></w:rPrDefault>
<w:pPrDefault><w:pPr><w:widowControl/><w:spacing w:after="120" w:line="288" w:lineRule="auto"/></w:pPr></w:pPrDefault></w:docDefaults>
<w:style w:type="paragraph" w:default="1" w:styleId="Normal"><w:name w:val="Normal"/><w:qFormat/></w:style>
<w:style w:type="paragraph" w:styleId="BodyText"><w:name w:val="Body Text"/><w:basedOn w:val="Normal"/><w:qFormat/></w:style>
<w:style w:type="paragraph" w:styleId="Heading1"><w:name w:val="heading 1"/><w:basedOn w:val="Normal"/><w:next w:val="BodyText"/><w:qFormat/>
 <w:pPr><w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240"/><w:outlineLvl w:val="0"/></w:pPr><w:rPr><w:b/><w:sz w:val="34"/><w:szCs w:val="34"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Heading2"><w:name w:val="heading 2"/><w:basedOn w:val="Normal"/><w:next w:val="BodyText"/><w:qFormat/>
 <w:pPr><w:keepNext/><w:spacing w:before="300" w:after="140"/><w:outlineLvl w:val="1"/></w:pPr><w:rPr><w:b/><w:sz w:val="28"/><w:szCs w:val="28"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Heading3"><w:name w:val="heading 3"/><w:basedOn w:val="Normal"/><w:next w:val="BodyText"/><w:qFormat/>
 <w:pPr><w:keepNext/><w:spacing w:before="200" w:after="100"/><w:outlineLvl w:val="2"/></w:pPr><w:rPr><w:b/><w:sz w:val="25"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Caption"><w:name w:val="caption"/><w:basedOn w:val="Normal"/><w:qFormat/><w:pPr><w:spacing w:after="240"/></w:pPr><w:rPr><w:i/><w:sz w:val="21"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="Note"><w:name w:val="Note"/><w:basedOn w:val="Normal"/><w:rPr><w:i/><w:sz w:val="21"/><w:color w:val="333333"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TableText"><w:name w:val="Table Text"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:after="0" w:line="240" w:lineRule="auto"/></w:pPr><w:rPr><w:sz w:val="21"/><w:szCs w:val="21"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOCHeading"><w:name w:val="TOC Heading"/><w:basedOn w:val="Normal"/><w:next w:val="Normal"/>
 <w:pPr><w:keepNext/><w:pageBreakBefore/><w:spacing w:before="0" w:after="240"/></w:pPr><w:rPr><w:b/><w:sz w:val="34"/><w:szCs w:val="34"/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC1"><w:name w:val="toc 1"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:after="80"/></w:pPr><w:rPr><w:b/></w:rPr></w:style>
<w:style w:type="paragraph" w:styleId="TOC2"><w:name w:val="toc 2"/><w:basedOn w:val="Normal"/><w:pPr><w:spacing w:after="40"/><w:ind w:left="480"/></w:pPr></w:style>
<w:style w:type="paragraph" w:styleId="Footer"><w:name w:val="footer"/><w:basedOn w:val="Normal"/></w:style>
<w:style w:type="table" w:styleId="TableGrid"><w:name w:val="Table Grid"/></w:style>
</w:styles>'''

footer = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
          '<w:ftr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:p><w:pPr><w:pStyle w:val="Footer"/><w:jc w:val="center"/></w:pPr>'
          '<w:r><w:fldChar w:fldCharType="begin"/></w:r><w:r><w:instrText xml:space="preserve"> PAGE </w:instrText></w:r>'
          '<w:r><w:fldChar w:fldCharType="separate"/></w:r><w:r><w:t>1</w:t></w:r><w:r><w:fldChar w:fldCharType="end"/></w:r></w:p></w:ftr>')

settings = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            '<w:settings xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">'
            '<w:updateFields w:val="true"/><w:defaultTabStop w:val="709"/><w:lang w:val="ro-RO"/></w:settings>')

content_types = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
                 '<Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">'
                 '<Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>'
                 '<Default Extension="xml" ContentType="application/xml"/>'
                 '<Default Extension="jpg" ContentType="image/jpeg"/>'
                 '<Override PartName="/word/document.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml"/>'
                 '<Override PartName="/word/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.styles+xml"/>'
                 '<Override PartName="/word/settings.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.settings+xml"/>'
                 '<Override PartName="/word/footer1.xml" ContentType="application/vnd.openxmlformats-officedocument.wordprocessingml.footer+xml"/>'
                 '<Override PartName="/docProps/core.xml" ContentType="application/vnd.openxmlformats-package.core-properties+xml"/>'
                 '</Types>')

root_rels = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
             '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
             '<Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="word/document.xml"/>'
             '<Relationship Id="rId2" Type="http://schemas.openxmlformats.org/package/2006/relationships/metadata/core-properties" Target="docProps/core.xml"/>'
             '</Relationships>')

doc_rels = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
            '<Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">'
            '<Relationship Id="rIdStyles" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>'
            '<Relationship Id="rIdSettings" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/settings" Target="settings.xml"/>'
            '<Relationship Id="rIdFooter" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/footer" Target="footer1.xml"/>'
            + ''.join(rels) + '</Relationships>')

core = ('<?xml version="1.0" encoding="UTF-8" standalone="yes"?>'
        '<cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties" '
        'xmlns:dc="http://purl.org/dc/elements/1.1/" xmlns:dcterms="http://purl.org/dc/terms/" '
        'xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">'
        '<dc:title>CodeBot – Programează robotul</dc:title><dc:creator>Lupu Denisa Eleonora</dc:creator>'
        '<dc:language>ro-RO</dc:language></cp:coreProperties>')

with zipfile.ZipFile(OUT, 'w', zipfile.ZIP_DEFLATED) as z:
    z.writestr('[Content_Types].xml', content_types)
    z.writestr('_rels/.rels', root_rels)
    z.writestr('word/document.xml', document)
    z.writestr('word/styles.xml', styles)
    z.writestr('word/settings.xml', settings)
    z.writestr('word/footer1.xml', footer)
    z.writestr('word/_rels/document.xml.rels', doc_rels)
    z.writestr('docProps/core.xml', core)
    for name, path in media:
        z.write(path, 'word/media/' + name)
print('docx ok:', OUT, '| blocuri:', len(p.blocks), '| imagini:', len(media))
