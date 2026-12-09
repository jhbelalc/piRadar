# Video de promoción 1.5

`promo-1.5.html` es la animación (1080×1920, 26 s; `?lang=en` para inglés). `render.js` la graba cuadro a cuadro a MP4:

```sh
cd <carpeta temporal> && npm i puppeteer-core ffmpeg-static && cp <repo>/store/promo/* .
node render.js es ~/Desktop/piRadar-1.5-promo-es.mp4
node render.js en ~/Desktop/piRadar-1.5-promo-en.mp4
node render.js es stills/es --stills 5,12,20   # cuadros sueltos para revisar
node render.js es ~/Desktop/piRadar-1.5-promo-es-horizontal.mp4 --h   # 1920×1080 para YouTube
```

## Con voz (`--voice`, 33 s)
`?voice=1` estira la animación (mapa `K` al final del HTML) para que cada texto coincida con su frase. `voice.py` arma la
pista de narración a partir de la grabación (`~/Desktop/voz-es.m4a`, `voz-en.m4a`; no se versionan): tramos de voz
sacados con `silencedetect`, agrupados por frase del guion y ubicados en `AT`; luego filtro de ruido, compresor y
`loudnorm` a −16 LUFS.

```sh
python3 voice.py ~/Desktop/voz-es.m4a voice-es.wav es
node render.js es tmp.mp4 --voice [--h]
ffmpeg -i tmp.mp4 -i voice-es.wav -map 0:v -map 1:a -c:v copy -c:a aac -b:a 192k -shortest out.mp4
```
Con una grabación nueva hay que volver a medir los tramos (`-af silencedetect=noise=-35dB:d=0.6`) y ajustar `G` en `voice.py`.

# Video "Un día con piRadar" (1.6)
`promo-dia.html` (43 s, 1080×1920; `?lang=en`, `?fmt=h` para 1920×1080). Una persona alegre registra un recibo con
foto en un restaurante, comparte desde el tren el comprobante PDF de su banco, recibe por chat una cuenta en PDF, la
registra y la paga, y en la noche ve el análisis del día. Documentos, banco y chat genéricos, sin marcas.

```sh
PROMO=promo-dia.html node render.js es ~/Desktop/piRadar-un-dia-es.mp4 [--h]
PROMO=promo-dia.html node render.js en stills/en --stills 5,17,36
```
Sin voz; los textos en pantalla llevan el mensaje.

# Video "8 monedas" (1.7)
`promo-monedas.html` (45 s, 1080×1920; `?lang=en`, `?fmt=h` para 1920×1080). Logo con el radar dando un giro completo
en 0,9 s → globo terráqueo; COP y USD con los países que las usan (principal primero, el resto en orden alfabético del
idioma) iluminados en el globo, "¡Ahora 8 monedas!" y luego EUR, GBP, AUD, CNY, JPY e ILS con el mismo patrón. Solo
países soberanos (con los microestados del euro); sin Zimbabue. Sin voz ni música.

El globo usa `lib/` (no se versiona): d3-array, d3-geo, topojson-client y los países 50m de Natural Earth (dominio público):
```sh
npm i puppeteer-core ffmpeg-static d3-geo d3-array topojson-client world-atlas && mkdir -p lib
cp node_modules/d3-array/dist/d3-array.min.js node_modules/d3-geo/dist/d3-geo.min.js node_modules/topojson-client/dist/topojson-client.min.js lib/
node -e 'require("fs").writeFileSync("lib/world-50m.js","window.WORLD="+JSON.stringify(require("world-atlas/countries-50m.json"))+";")'
PROMO=promo-monedas.html node render.js es ~/Desktop/piRadar-1.7-monedas-es.mp4 [--h]
```

# Video "Bloqueo" (1.8.1)
`promo-bloqueo.html` (34 s, 1080×1920; `?lang=en`, `?fmt=h` para 1920×1080). Logo nuevo (un giro en 0,9 s, el punto no se
mueve y se ilumina al paso de la línea) → en un café alguien presta su celular, la otra persona toca piRadar y la app
pide identificarse de inmediato (rostro en un teléfono, huella en el otro); no entra y lo devuelve; el dueño sí entra.
Cierra con Más › Ajustes › Bloqueo. Teléfonos y métodos genéricos, sin marcas. Sin voz ni música; no necesita `lib/`.

```sh
PROMO=promo-bloqueo.html node render.js es ~/Desktop/piRadar-1.8.1-bloqueo-es.mp4 [--h]
```
