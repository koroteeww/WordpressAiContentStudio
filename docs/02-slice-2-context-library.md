# Slice 2 — Context File Library

Reference: `docs/00-tech-spec.md` sections 5, 6.2, 8, 9.

## Goal
Let Ivan upload `.md`, `.pdf`, `.docx` files, extract their plain text
immediately on upload, and manage them in a simple list. This library feeds
into Slice 3's manual context-attachment step — nothing here calls OpenAI.

## What to build

1. **NuGet packages**: `PdfPig`, `DocumentFormat.OpenXml`

2. **Data layer**
   - `Entities/ContextFile.cs` per tech spec §5 (`context_files` table):
     `Id`, `OriginalName`, `FileType`, `ExtractedText`, `SizeBytes`,
     `UploadedAt`
   - Add `DbSet<ContextFile>` to `AppDbContext`, new migration

3. **`Services/FileExtractionService.cs`**
   - `.md` → read raw text as-is (UTF-8)
   - `.pdf` → extract text per page using PdfPig, concatenate
   - `.docx` → extract body text using `DocumentFormat.OpenXml`
     (`WordprocessingDocument`, walk paragraphs)
   - Return plain text string; if extraction fails, surface a clear error
     rather than silently storing an empty string

4. **Context Library feature**
   - `Controllers/ContextLibraryController.cs`: `Index` (list), `Upload`
     (POST, multipart form), `Delete`
   - `Views/ContextLibrary/Index.cshtml`: table of file name, type, size,
     upload date, delete action, and an upload form
   - On upload: save file type + extracted text + size to the DB (the raw
     file itself does not need to be kept on disk once text is extracted —
     confirm with Ivan if he wants the original file retained too; default
     to **not** keeping the binary, to keep things simple)

## Notes
- No RAG, no chunking, no embeddings — this is explicitly out of scope
  (see tech spec §2 Non-Goals). Store the full extracted text as one blob
  per file.
- Reasonably sized files only for v1 — no special handling needed for
  huge PDFs; if extraction is slow, that's acceptable for a local tool.

## Definition of Done
- [ ] Can upload a `.md` file and see its extracted text stored
- [ ] Can upload a `.pdf` file and see its extracted text stored
- [ ] Can upload a `.docx` file and see its extracted text stored
- [ ] List view shows all uploaded files with type/size/date
- [ ] Can delete a file
- [ ] Extraction failures show a clear error instead of failing silently
