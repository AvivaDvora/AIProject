from pypdf import PdfReader
from docx import Document

pdf = r"z:\מורות תשפז\הלפרין רחל\מפגש 6\מטלת פרויקט Full Stack ו-MCP.pdf"
doc = r"z:\מורות תשפז\הלפרין רחל\מפגש 6\שעורי בית.docx"

with open(r"z:\יד תשפז\פינסקי אהובה\AI\sources_extract.txt", "w", encoding="utf-8") as out:
    reader = PdfReader(pdf)
    out.write(f"PDF PAGES: {len(reader.pages)}\n")
    for i, page in enumerate(reader.pages, start=1):
        out.write(f"\n=== PDF PAGE {i} ===\n")
        out.write(page.extract_text() or "")

    document = Document(doc)
    out.write("\n=== DOCX PARAGRAPHS ===\n")
    for paragraph in document.paragraphs:
        if paragraph.text.strip():
            out.write(paragraph.text + "\n")

    out.write("\n=== DOCX TABLES ===\n")
    for table_index, table in enumerate(document.tables, start=1):
        out.write(f"TABLE {table_index}\n")
        for row in table.rows:
            out.write(" | ".join(cell.text for cell in row.cells) + "\n")
