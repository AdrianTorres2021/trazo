# Tráiler de TRAZO

Vídeo promocional de 18 segundos, montado con [Remotion](https://www.remotion.dev/) sobre grabaciones del juego real. Hay cuatro versiones con el mismo guion: dos formatos por cada idioma.

| | Vertical, 1080 × 1920 | Horizontal, 1920 × 1080 |
| --- | --- | --- |
| Español | `out/trazo-trailer-vertical-es.mp4` | `out/trazo-trailer-horizontal-es.mp4` |
| Inglés | `out/trazo-trailer-vertical-en.mp4` | `out/trazo-trailer-horizontal-en.mp4` |

El vertical es para Reels, TikTok, Shorts e historias. El horizontal es el formato que recomienda Google Play para el vídeo de la ficha, que se enlaza desde YouTube.

Todo lo que se ve dentro del teléfono es el juego funcionando, grabado en el idioma de cada versión; la música y los efectos son los del propio juego.

## Volver a renderizar

```bash
npm install
```

Hay un comando por versión: `render:vertical:es`, `render:horizontal:es`, `render:vertical:en` y `render:horizontal:en`. Por ejemplo:

```bash
npm run render:vertical:en
```

Para ver y retocar el montaje en el navegador:

```bash
npm run studio
```

## Cambiar los textos o el orden

El guion está en `src/timeline.ts`: la lista `plan` tiene una entrada por escena, con su duración en segundos y su subtítulo en cada idioma. Lo que va entre asteriscos sale en naranja; `note` es la línea manuscrita de debajo. Los tiempos son los mismos en todos los idiomas.

## Volver a grabar el juego

Si cambia el aspecto del juego hay que regrabar los clips, una vez por idioma (`es` o `en`):

1. Abre el proyecto de Unity, carga la escena `Assets/Trazo/Scenes/Trazo.unity`, pon la vista Game a 1080 × 2340 y entra en modo Play.
2. Ejecuta `Trazo.EditorTools.TrailerCapture.Run("<ruta>/trailer/capture-en", "en")`. Un piloto automático juega mientras se guarda cada fotograma a 60 fps exactos; tarda unos minutos. El guion de lo que se graba está en `Assets/Trazo/Editor/TrailerDirector.cs`.
3. Copia `capture-en/clips.json` a `src/clips.en.json` y `capture-en/inicio/f_00030.png` a `public/stills/inicio.en.png`.
4. Convierte cada carpeta de fotogramas en un clip:

```bash
for c in juego dificultad choque corazon nivel20 nivel45 nivel75 nivel101; do ffmpeg -y -framerate 60 -i "capture-en/$c/f_%05d.png" -c:v libx264 -crf 12 -g 15 -pix_fmt yuv420p "public/clips/en/$c.mp4"; done
```

Las partidas grabadas usan semillas fijas, así que los dos idiomas muestran exactamente los mismos laberintos y los mismos movimientos.

`capture-*/`, `public/clips/`, `out/` y `node_modules/` no se guardan en git.

## Añadir otro idioma

Primero hay que añadirlo al juego (ver el README principal). Después: un valor más en `Lang` y en `clipsByLang` (`src/timeline.ts`), su subtítulo en cada escena de `plan`, una pareja de composiciones más en `src/Root.tsx` y la grabación de sus clips.

## Licencia de Remotion

Remotion es gratuito para particulares y para empresas de hasta tres personas; a partir de ahí hace falta una licencia de empresa. Las fuentes (Fredoka y Caveat) son las del juego, con licencia OFL.
