// Minimal Markdown -> DOCX converter for the ImagePimper manuals.
// Supports: # / ## / ### headings, paragraphs, - bullets, 1. numbered lists, tables, images on own line,
// inline **bold**, *italic*, `code`.
const fs = require('fs');
const path = require('path');
const {
  Document, Packer, Paragraph, TextRun, HeadingLevel, ImageRun, Table, TableRow, TableCell,
  WidthType, ShadingType, BorderStyle, AlignmentType, LevelFormat, Footer, PageNumber, TableOfContents,
} = require('docx');

const [, , mdPath, outPath, lang] = process.argv;
const md = fs.readFileSync(mdPath, 'utf8').replace(/\r\n/g, '\n');
const baseDir = path.dirname(mdPath);
const FONT = 'Segoe UI';
const ACCENT = '6D28D9';
const CONTENT_W = 9638; // A4 with 2 cm margins (DXA)

function inline(text, base = {}) {
  const runs = [];
  const re = /(\*\*[^*]+\*\*|`[^`]+`|\*[^*]+\*)/g;
  let last = 0, m;
  while ((m = re.exec(text)) !== null) {
    if (m.index > last) runs.push(new TextRun({ text: text.slice(last, m.index), ...base }));
    const t = m[0];
    if (t.startsWith('**')) runs.push(new TextRun({ text: t.slice(2, -2), bold: true, ...base }));
    else if (t.startsWith('`')) runs.push(new TextRun({ text: t.slice(1, -1), font: 'Consolas', color: '7C2D12', ...base }));
    else runs.push(new TextRun({ text: t.slice(1, -1), italics: true, ...base }));
    last = m.index + t.length;
  }
  if (last < text.length) runs.push(new TextRun({ text: text.slice(last), ...base }));
  return runs;
}

function pngSize(file) {
  const b = fs.readFileSync(file);
  return { w: b.readUInt32BE(16), h: b.readUInt32BE(20), data: b };
}

function image(alt, rel, small) {
  const file = path.join(baseDir, rel);
  const { w, h, data } = pngSize(file);
  const maxW = small ? 110 : 620;
  const scale = Math.min(1, maxW / w);
  const children = [new Paragraph({
    alignment: AlignmentType.CENTER, spacing: { before: 120, after: small ? 120 : 60 },
    children: [new ImageRun({ type: 'png', data, transformation: { width: Math.round(w * scale), height: Math.round(h * scale) }, altText: { title: alt, description: alt, name: alt } })],
  })];
  if (!small) children.push(new Paragraph({ alignment: AlignmentType.CENTER, spacing: { after: 200 }, children: [new TextRun({ text: alt, italics: true, size: 18, color: '6B7280' })] }));
  return children;
}

const border = { style: BorderStyle.SINGLE, size: 4, color: 'D1D5DB' };
function table(rows) {
  const header = rows[0];
  const aligns = rows[1].map(c => (c.trim().startsWith(':') && c.trim().endsWith(':')) ? AlignmentType.CENTER : AlignmentType.LEFT);
  const body = rows.slice(2);
  const n = header.length;
  // column widths proportional to max text length (bounded)
  const lens = header.map((_, i) => Math.min(60, Math.max(6, ...rows.filter((r, k) => k !== 1).map(r => (r[i] || '').length))));
  const sum = lens.reduce((a, b) => a + b, 0);
  const widths = lens.map(l => Math.floor(CONTENT_W * l / sum));
  widths[n - 1] += CONTENT_W - widths.reduce((a, b) => a + b, 0);
  const mk = (cells, isHead) => new TableRow({
    tableHeader: isHead,
    children: cells.map((c, i) => new TableCell({
      width: { size: widths[i], type: WidthType.DXA },
      borders: { top: border, bottom: border, left: border, right: border },
      shading: isHead ? { fill: 'EDE9FE', type: ShadingType.CLEAR, color: 'auto' } : undefined,
      margins: { top: 60, bottom: 60, left: 100, right: 100 },
      children: [new Paragraph({ alignment: aligns[i], children: inline(c.trim(), isHead ? { bold: true, size: 19 } : { size: 19 }) })],
    })),
  });
  return new Table({ width: { size: CONTENT_W, type: WidthType.DXA }, columnWidths: widths, rows: [mk(header, true), ...body.map(r => mk(r, false))] });
}

const children = [];
const lines = md.split('\n');
let numberedRef = 0;
let inNumbered = false;
for (let i = 0; i < lines.length; i++) {
  const line = lines[i];
  if (!line.trim()) { inNumbered = false; continue; }
  let m;
  if ((m = line.match(/^!\[(.*)\]\((.*)\)\s*$/))) { children.push(...image(m[1], m[2], m[2].includes('icon'))); continue; }
  if ((m = line.match(/^# (.*)/))) { children.push(new Paragraph({ heading: HeadingLevel.TITLE, children: [new TextRun(m[1])] })); continue; }
  if ((m = line.match(/^## (.*)/))) { children.push(new Paragraph({ heading: HeadingLevel.HEADING_1, children: [new TextRun(m[1])] })); continue; }
  if ((m = line.match(/^### (.*)/))) { children.push(new Paragraph({ heading: HeadingLevel.HEADING_2, children: [new TextRun(m[1])] })); continue; }
  if (line.startsWith('|')) {
    const rows = [];
    while (i < lines.length && lines[i].startsWith('|')) {
      rows.push(lines[i].trim().replace(/^\||\|$/g, '').split(/(?<!\\)\|/).map(s => s.replace(/\\\|/g, '|')));
      i++;
    }
    i--;
    children.push(table(rows));
    children.push(new Paragraph({ spacing: { after: 60 }, children: [] }));
    continue;
  }
  if ((m = line.match(/^- (.*)/))) { children.push(new Paragraph({ numbering: { reference: 'bullets', level: 0 }, children: inline(m[1]) })); continue; }
  if ((m = line.match(/^\d+\. (.*)/))) {
    if (!inNumbered) { numberedRef++; inNumbered = true; }
    children.push(new Paragraph({ numbering: { reference: 'numbers', level: 0, instance: numberedRef }, children: inline(m[1]) }));
    continue;
  }
  inNumbered = false;
  children.push(new Paragraph({ children: inline(line) }));
}

// table of contents right after the version line
const tocTitle = lang === 'de' ? 'Inhalt' : 'Contents';
const versionIdx = children.findIndex((c, idx) => idx > 1 && c instanceof Paragraph);
children.splice(versionIdx + 1, 0,
  new Paragraph({ spacing: { before: 360, after: 120 }, children: [new TextRun({ text: tocTitle, bold: true, size: 32, color: ACCENT })] }),
  new TableOfContents(tocTitle, { hyperlink: true, headingStyleRange: '1-2' }));

const heading = (size, color, before, after) => ({ run: { font: FONT, size, bold: true, color }, paragraph: { spacing: { before, after }, keepNext: true } });
const doc = new Document({
  creator: 'ImagePimper',
  title: lang === 'de' ? 'ImagePimper – Benutzerhandbuch' : 'ImagePimper – User Manual',
  features: { updateFields: true },
  styles: {
    default: { document: { run: { font: FONT, size: 21 }, paragraph: { spacing: { after: 100, line: 276 } } } },
    paragraphStyles: [
      { id: 'Title', name: 'Title', basedOn: 'Normal', next: 'Normal', run: { font: FONT, size: 48, bold: true, color: ACCENT }, paragraph: { alignment: AlignmentType.CENTER, spacing: { before: 0, after: 120 }, keepNext: true } },
      { id: 'Heading1', name: 'Heading 1', basedOn: 'Normal', next: 'Normal', quickFormat: true, ...heading(32, ACCENT, 360, 120), paragraph: { spacing: { before: 360, after: 120 }, keepNext: true, outlineLevel: 0 } },
      { id: 'Heading2', name: 'Heading 2', basedOn: 'Normal', next: 'Normal', quickFormat: true, ...heading(26, '374151', 240, 100), paragraph: { spacing: { before: 240, after: 100 }, keepNext: true, outlineLevel: 1 } },
    ],
  },
  numbering: {
    config: [
      { reference: 'bullets', levels: [{ level: 0, format: LevelFormat.BULLET, text: '•', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 270 } } } }] },
      { reference: 'numbers', levels: [{ level: 0, format: LevelFormat.DECIMAL, text: '%1.', alignment: AlignmentType.LEFT, style: { paragraph: { indent: { left: 540, hanging: 300 } } } }] },
    ],
  },
  sections: [{
    properties: { page: { size: { width: 11906, height: 16838 }, margin: { top: 1134, bottom: 1134, left: 1134, right: 1134 } } },
    footers: {
      default: new Footer({ children: [new Paragraph({ alignment: AlignmentType.CENTER, children: [
        new TextRun({ text: (lang === 'de' ? 'ImagePimper – Benutzerhandbuch · Seite ' : 'ImagePimper – User Manual · Page '), size: 16, color: '6B7280' }),
        new TextRun({ children: [PageNumber.CURRENT], size: 16, color: '6B7280' })] })] }),
    },
    children,
  }],
});
Packer.toBuffer(doc).then(buf => { fs.writeFileSync(outPath, buf); console.log('written', outPath, buf.length); });
