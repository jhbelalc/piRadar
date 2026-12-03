# Plan: comprobantes en PDF (1.6.0, build 30)

Diseño: `docs/specs/2026-12-03-pdf-receipts-design.md`. Carril crítico (extensión nativa y entrada de compartir).

1. **Core**: reglas de comprobantes en `ReceiptParser` + `ReceiptParseResult.Description`; `PdfContentBounds`
   (recuadro con contenido sobre píxeles RGBA); pruebas `BankReceiptTests` (ya escritas) y de `PdfContentBounds`.
   Terminado: `dotnet test` en verde.
2. **App**: `IPdfRenderer` (Android `PdfRenderer`, iOS CoreGraphics): número de páginas, miniaturas, página para OCR
   en dos pasadas, error de contraseña. `/scan`: "Elegir PDF", selector de páginas, `scan-in.pdf` (Debug), sin recorte
   automático tras PDF. `TransactionEdit` usa `Description`. `IncomingDocument`; Android acepta `application/pdf`.
   Terminado: compila en ambas plataformas; un PDF de prueba llena el formulario en el simulador iOS y el emulador.
3. **Extensión iOS** (Swift): regla de activación imagen o PDF; copia el PDF; `ShareInbox` por firma. Se valida en
   el iPhone (TestFlight).
4. **Cierre**: ayuda (es/en, `HelpTopics.Scan`), web de ayuda, `CLAUDE.md`, versión 1.6.0 (30), notas es/en.
