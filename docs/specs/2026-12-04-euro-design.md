# Euro, libra y otras monedas (1.7.0)

## Objetivo
Que piRadar sirva en Europa: el euro (EUR) y la libra esterlina (GBP) como monedas nuevas, con su formato, en el
lector de recibos, la importación, las tasas y el respaldo. Quien ya usa la app (COP/USD) no nota nada salvo la opción nueva en Ajustes.

## Decisiones del usuario (2026-12-04)
- **Monedas que uso**: casillas en Ajustes. Los selectores muestran solo esas monedas, más siempre la base y las que ya
  tienen movimientos. Sin el ajuste guardado = COP y USD: los usuarios actuales conservan lo que tienen.
- **Formato**: español `12,50 €` y `12,50 £` (símbolo al final, como en España; negativo `-12,50 €`); inglés `€12.50`
  y `£12.50` (`-€12.50`).
- **Instalación nueva según la región del teléfono** (una sola moneda en uso, que es también la base):
  país del euro ⇒ EUR; Reino Unido (GB, GG, JE, IM) ⇒ GBP; Colombia ⇒ COP; cualquier otro país de América ⇒ USD;
  resto del mundo ⇒ USD (supuesto, no lo definió el usuario). Aplica también a "Empezar de cero". Las BD existentes
  no cambian.

- **Más monedas** (pedido del usuario, mismo día): dólar australiano (AUD, `A$`), yuan (CNY, `CN¥`), yen (JPY, `¥`,
  sin decimales) y nuevo séquel (ILS, `₪`), con símbolo delante. Regiones: AU y sus territorios ⇒ AUD, CN ⇒ CNY,
  JP ⇒ JPY, IL ⇒ ILS. Recibos: `¥` suelto ⇒ CNY si la base es CNY, si no JPY; con base AUD solo `US$`/`USD`
  explícitos dan USD. Rusia se descartó.
- **Idioma**: español solo si el teléfono está en español; cualquier otro idioma ⇒ inglés (antes: inglés solo si era
  inglés). La preferencia guardada en Ajustes manda. El OCR solo lee alfabeto latino: en recibos en chino, japonés o
  hebreo se leen montos y fechas, no nombres.

## Dominio (Core)
- `Currency.EUR` y `Currency.GBP` (al final, se guardan como texto "EUR"/"GBP"); `Scale` = 2; `Symbol` = "€"/"£";
  `SymbolAfter` = EUR o GBP en español. `ParseCode`.
- `Money.ToString` y `ChartFormat.Compact` respetan `SymbolAfter` (`1,2 M €`, `450 mil €`, `12 €`). `MoneyInput` pone
  el símbolo al final cuando va al final.
- `MoneyParser` acepta `€`, `EUR`, `£`, `GBP`, delante o detrás, con o sin espacio (`12,50 €`, `€12.50`, `1.234,56€`).
- `RegionCurrency` (nuevo): código de región ISO → moneda inicial. EUR para la eurozona (21 países, con Bulgaria desde
  2026) y los que usan euro sin ser miembros (AD, MC, SM, VA, ME, XK); GBP para GB, GG, JE, IM; COP para CO; USD para
  el resto. Lista propia y probada, no la de ICU (puede estar atrasada).
- `CurrencyConverter` ya es genérico (par directo o inverso). **Sin triangulación**: con varias monedas, el consolidado
  necesita las tasas de cada par contra la base. Se avisa igual que hoy ("sin tasa").

## Lector de recibos y de archivos
- `ReceiptParser.DetectCurrency`: NIT ⇒ COP (igual que hoy); `€`/`EUR` ⇒ EUR; `£`/`GBP` ⇒ GBP; luego las reglas
  de USD; si no, la moneda base. `IsPlausible` de EUR y GBP = la de USD. Fecha: día primero (solo USD prefiere mes primero).
- Montos con `€`/`£` pegado o detrás (`12,50€`, `TOTAL 12,50 €`, `£4.20`) se leen como montos. Todas las pruebas actuales
  (fixtures reales de Colombia y EE. UU.) deben seguir pasando. Palabras de recibos europeos (IMPORTE, MwSt, TVA…)
  quedan fuera: solo moneda.
- `ImportRowParser`: `€`, `EUR`, `EURO`, `EUROS` ⇒ EUR; `£`, `GBP`, `LIBRA(S)`, `POUND(S)`, `STERLING` ⇒ GBP. La exportación CSV ya escribe el código.

## Datos
- **Migration003** sin cambios de tablas: solo sube `user_version` a 3. Motivo: una app 1.6 que restaurara un respaldo
  con movimientos en EUR o GBP lo cargaría y luego fallaría al leerlos (`ParseCode`), con la BD ya reemplazada. Con el
  esquema 3, la 1.6 rechaza el respaldo con el mensaje de "versión más nueva" antes de tocar nada.
- `AppSetting` `Currencies` = "EUR" o "COP,USD" (orden libre); se respalda con lo demás. `ISettingsRepository`:
  `GetCurrenciesInUseAsync` (con la base y las monedas con movimientos siempre incluidas) y `SetCurrenciesInUseAsync`.
  Cambiar la base a una moneda la agrega a las que se usan.
- Moneda inicial por región: `DatabaseHost` sabe cuándo crea la BD (no había archivo, o tras "Empezar de cero"); tras
  abrirla guarda la base y `Currencies` con esa sola moneda. Migration001 no se toca (sigue poniendo la base por idioma
  y luego se sobrescribe).

## Interfaz
- Ajustes: "Monedas que uso" (casillas COP, USD, EUR, GBP; la base y las que tienen movimientos, marcadas y bloqueadas, con
  la razón). Moneda base: elegir entre las que se usan.
- `CurrencyToggle` recibe la lista (base primero) en Nuevo movimiento (si se edita uno en otra moneda, también aparece),
  Importar, Tasas de cambio y su diálogo (par por defecto: otra moneda en uso → base).
- Ayuda es/en: moneda base y monedas que uso, euro y libra.

## Fuera de alcance
Otras monedas (MXN, CAD…: la estructura queda lista), palabras clave de recibos europeos, idiomas nuevos, semilla de
billeteras, textos de la ficha de las tiendas (se proponen al publicar).
