# Comprobantes en PDF (1.6.0)

## Objetivo
Crear un movimiento a partir de un PDF (comprobante de pago de un banco, pasarela o planilla), con texto o con una
imagen adentro, igual que con una foto: elegido en `/scan` o compartido desde otra app. Word queda fuera.

## Decisión: dibujar la página y pasarla por el OCR de siempre
- No se extrae la capa de texto: Android no la ofrece de forma fiable antes de API 35 y, sin posiciones, rompe
  `RowBuilder`. Dibujar la página sirve igual para PDF de texto y PDF escaneado, y la imagen sale plana y nítida.
- Dibujo nativo, sin paquetes: Android `PdfRenderer` (necesita un archivo con `seek`: se escribe en la caché y se borra
  en `finally`), iOS `CGPDFDocument` + `CGBitmapContext` (CoreGraphics, en `Task.Run`; nada de UIKit).
- **Escala explícita**: `CGPDFPage.GetDrawingTransform` nunca agranda; con él las páginas salían diminutas y el OCR no
  leía casi nada. Se calcula la escala a mano.
- **Dos pasadas**: una a ~600 px para hallar el recuadro con contenido (`PdfContentBounds`, Core: píxeles no blancos +
  margen) y otra solo de ese recuadro con el lado mayor a 2400 px para el OCR. Una captura de pantalla guardada como
  PDF ocupaba 30 % de la página.
- Lo que se guarda en `ReceiptImage` es la versión de ~1600 px de esa imagen; sin migración ni cambios en el respaldo.
  `OcrEngine` lleva el sufijo `+pdf`. Tras un PDF no se aplica el recorte automático (ya viene recortado al contenido).
- PDF cifrado con contraseña de **apertura**: mensaje "Este PDF tiene contraseña". Uno cifrado solo con permisos
  (contraseña de propietario vacía para abrir) se abre normal: hay uno así entre las muestras.
- Varias páginas: hasta 10; si hay más de una, un selector con miniaturas de cada página antes del OCR.

## Entradas
- `/scan`: botón "Elegir PDF" (`FilePicker`, tipo PDF). Debug: `scan-in.pdf` en `AppDataDirectory`.
- Compartir: `IncomingPhoto` → `IncomingDocument` (bytes + tipo imagen/PDF por firma `%PDF`). Android:
  `ShareReceiverActivity` acepta también `application/pdf`. iOS: la extensión acepta 1 imagen **o** 1 PDF y lo copia al
  App Group sin abrirlo; `ShareInbox` decide el tipo por la firma, no por la extensión.

## Parser (comprobantes)
Muestras: 5 PDF reales del usuario (fuera del repo, `~/Desarrollos/Recibos/pdf/`); en el repo solo filas anonimizadas
(`BankReceiptTests`). Con el parser actual: total 5/5 y fecha 5/5, comercio mal en 4/5. Cambios:
- **Etiqueta → valor**, en la misma fila ("Valor pagado: $ 975.000") o en la siguiente ("Destino del pago" /
  "APORTES FACIL OI").
- `VALOR PAGADO`, `VALOR TRANSFERIDO` y `VALOR DEL PAGO` mandan sobre las demás etiquetas y confirman el total.
  `MONTO` y `VALOR` solo confirman si coinciden con el total elegido (en un datáfono "MONTO" es antes de la propina).
  `TOTAL` a secas no confirma, igual que en un recibo de tienda.
- Comercio por etiqueta: `DESTINO DEL PAGO`, `PAGADO A`, `PARA`, `DESTINATARIO`, `COMERCIO`, `RAZON SOCIAL…`.
  `RAZON SOCIAL` no cuenta después de una fila de cliente/adquiriente/comprador (es la del comprador). Los estados
  cortos ("Aprobado", "Pendiente", "Exitosa") se excluyen solo si son la fila entera: como prefijo ocultaban "ÉXITO SUBA".
  Nunca: quien paga (`REALIZADO POR`, `NOMBRE`, `EMPRESA`, `TITULAR`, `ORIGEN`), estados y títulos ("Pago pendiente",
  "Transacción aprobada", "Comprobante de pago", "Valor pagado").
- Nuevo `ReceiptParseResult.Description` desde `MOTIVO`, `DESCRIPCION DEL PAGO`, `DESCRIPCION`, `CONCEPTO`;
  `TransactionEdit` lo pone en Descripción si está vacía.
- Las reglas de recibos de tienda no cambian: todas las pruebas actuales deben seguir pasando.

## Fuera de alcance
Word (.docx), contraseña de apertura de PDF, extractos con muchos movimientos (eso es la importación CSV/Excel).
