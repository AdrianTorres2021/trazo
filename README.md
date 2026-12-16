# TRAZO

Juego casual de laberintos para Android (y con versión web), en vertical: la punta de un lápiz avanza sola y deja un trazo; dos botones la hacen girar 90°. Chocar con una pared o con el propio trazo cuesta un corazón. Prototipo de la versión 0.1 descrita en [docs/PRD_TRAZO_v0_1.md](docs/PRD_TRAZO_v0_1.md).

**Jugar en el navegador:** <https://trazo-game.vercel.app>

- **Motor:** Unity 6000.6.8f1, plantilla Universal 2D (URP).
- **Interfaz:** UI Toolkit. Todo lo dibujado a mano (laberinto, trazo, lápiz, corazones, flechas, chispas) es vectorial, sin imágenes.
- **Proyecto de Unity:** carpeta [Trazo/](Trazo/). Las referencias visuales están en `Trazo/Referencias/`.

El tráiler promocional y cómo regenerarlo están en [trailer/](trailer/README.md).

## Abrir y jugar

1. Abre la carpeta `Trazo/` con Unity Hub (editor 6000.6.8f1).
2. Abre la escena `Assets/Trazo/Scenes/Trazo.unity` y pulsa Play.
3. En el Editor se gira con las flechas ← → o con A / D. Escape hace de botón Atrás.

Para ver la proporción de un móvil, elige en la vista Game una resolución vertical (por ejemplo 1080 × 2400).

## Compilar para Android

Las dos compilaciones están en el menú **Trazo** del Editor y salen en `Trazo/Builds/Android/`.

| Menú | Resultado | Para qué |
| --- | --- | --- |
| Compilar APK de pruebas | `Trazo.apk`, identificador `com.trazo.game.dev`, nombre «TRAZO dev» | Instalar por USB. Convive en el teléfono con la versión de Google Play. |
| Compilar AAB para Google Play | `Trazo-<versión>-<código>.aab`, identificador `com.trazo.game`, firmado | Subir a Play Console. |

La ventana del AAB pide la versión, el código de versión y la contraseña de la clave de firma. Cada subida a Google Play necesita un código de versión mayor que el de la anterior.

**Clave de firma.** La primera vez, la misma ventana crea la clave en `firma/trazo-upload.keystore` (en la raíz del repositorio, fuera de git) con la contraseña que elijas. La contraseña no se guarda en ningún sitio: guarda una copia del archivo y apúntala, porque hacen falta para firmar todas las actualizaciones. Es la clave de *subida*; la de firma definitiva la custodia Google (Play App Signing), así que si se pierde se puede pedir a Google que la sustituya.

Sin abrir el Editor, con la contraseña en la variable de entorno `TRAZO_KEYSTORE_PASS`:

```bash
unity build Trazo --target Android --execute-method Trazo.EditorTools.TrazoBuild.BuildRelease
```

El juego no pide ningún permiso ni envía datos: no usa red, anuncios ni analíticas, y los diagnósticos del motor están desactivados.

## Versión web

El mismo juego se compila para navegador (WebGL) y se publica como sitio estático.

- **Compilar:** menú **Trazo → Compilar versión web**. El resultado sale en `web/`, en la raíz del repositorio, y esa carpeta entera es el sitio: `index.html`, `Build/`, `TemplateData/` y `vercel.json`. Al terminar, el Editor vuelve solo a la plataforma Android.
- **Sin abrir el Editor:**

  ```bash
  unity build Trazo --target WebGL --execute-method Trazo.EditorTools.TrazoBuild.BuildWeb
  ```

- **Probar en local:** hace falta un servidor; abrir `index.html` con doble clic no funciona.

  ```bash
  python -m http.server 8377 --directory web
  ```

  y abrir `http://localhost:8377`.
- **Publicar:** `web/` va en git. El proyecto de Vercel (`trazo-game`, <https://trazo-game.vercel.app>) está conectado a este repositorio con `web` como directorio raíz y sin paso de compilación, así que cada push a `main` con una compilación nueva la publica.

En un ordenador se gira con las flechas ← → o con A / D y Escape pausa; en un teléfono, con las flechas de la pantalla, igual que en Android. Récords y preferencias se guardan en el navegador.

**Tráiler en la portada.** Al pasar el ratón por el laberinto de la pantalla de inicio aparece un botón de reproducir (en una pantalla táctil, al tocar el laberinto); al pulsarlo, la página muestra el tráiler por encima del juego, en el idioma del juego y en el formato que mejor cabe: apaisado en una ventana ancha, vertical en un teléfono. Los cuatro vídeos están en `Assets/WebGLTemplates/Trazo/Trailer/`, a 720p. Si se vuelve a renderizar el tráiler (ver [trailer/README.md](trailer/README.md)), hay que regenerarlos desde `trailer/out/`:

```bash
for v in horizontal:1280:720 vertical:720:1280; do IFS=: read f w h <<< "$v"; for l in es en; do ffmpeg -y -i trailer/out/trazo-trailer-$f-$l.mp4 -vf "scale=$w:$h:flags=lanczos" -c:v libx264 -preset slow -crf 25 -pix_fmt yuv420p -g 120 -c:a aac -b:a 128k -movflags +faststart Trazo/Assets/WebGLTemplates/Trazo/Trailer/trazo-trailer-$f-$l.mp4; done; done
```

El botón es `TrailerTeaser` (en `MenuScreens.cs`) y el puente con la página, `TrailerPlayer.cs` y `Plugins/WebGL/TrazoTrailer.jslib`. En Android no hay botón: el vídeo no viaja dentro de la app.

La página que aloja el juego es `Assets/WebGLTemplates/Trazo/index.html`: muestra el juego en una hoja vertical centrada, con una barra de carga y, si hay sitio, la ayuda de teclado al lado. Los ajustes de la compilación están en `TrazoBuild.ApplyWebSettings`: compresión Brotli con el descompresor incluido, para que cargue en cualquier alojamiento sin configurar cabeceras, y nombres de archivo con hash, que `vercel.json` aprovecha para que el navegador los guarde en caché.

## Dónde está cada cosa

| Qué | Dónde |
| --- | --- |
| Reglas: movimiento, giros y colisiones | `Assets/Trazo/Scripts/Core/TraceSimulation.cs` |
| Laberinto: paredes, entrada, salida y solución | `Assets/Trazo/Scripts/Core/MazeData.cs` |
| Generación de laberintos | `Assets/Trazo/Scripts/Core/LevelGenerator.cs` |
| Flujo de pantallas, vidas, pausa | `Assets/Trazo/Scripts/Game/TrazoGame.cs` |
| Pantallas y dibujo | `Assets/Trazo/Scripts/UI/` y `Assets/Trazo/UI/Trazo.uss` |
| Audio | `Assets/Trazo/Scripts/Audio/AudioManager.cs` |
| Pruebas automáticas | `Assets/Trazo/Tests/Editor/` |

## Ajustar sin tocar código

`Assets/Trazo/Resources/TrazoSettings.asset` reúne las decisiones que el PRD deja por validar: velocidad de EASY, MEDIUM y HARD (en celdas por segundo), radio efectivo del puntero, grosor de paredes y trazo, duración de la cuenta regresiva, volúmenes y `turnDebounce`: el tiempo (0,12 s) durante el que se ignora un segundo giro hacia el mismo lado, para que un toque doble involuntario no haga una U.

## Idiomas

El juego está en español y en inglés. La primera vez toma el idioma del teléfono (español si está en español, inglés en cualquier otro caso); después se cambia con el selector de la pantalla de inicio y la elección se guarda. El nombre TRAZO y las dificultades EASY, MEDIUM y HARD son iguales en todos los idiomas.

Todos los textos están en una sola tabla, `Assets/Trazo/Scripts/Game/Loc.cs`, y las pantallas los piden con `Loc.T("clave")`; ninguna escribe un texto a mano. Para corregir una traducción basta con editar esa fila. Para añadir un idioma: un valor más en `Language`, su nombre en `Loc.NativeNames` y una columna más en cada fila. Las pruebas fallan si a alguna fila le falta un idioma, si una traducción pierde un hueco (`{0}`) o si cambia el número de líneas.

No se usa el paquete Unity Localization: para dos idiomas y unas 45 frases en una interfaz hecha en código añadiría Addressables y una carga asíncrona sin aportar nada. Si algún día hay muchos idiomas o traductores externos, el cambio queda acotado a `Loc.cs`.

## Niveles

Cada partida empieza en el nivel 1 con tres vidas y sigue nivel tras nivel hasta quedarse sin ninguna. Lo único que se guarda es el récord de cada dificultad: el nivel más alto alcanzado (`RunRecords.cs`). EASY, MEDIUM y HARD solo cambian la velocidad.

- **Laberintos siempre distintos.** No hay archivos de laberintos: `Assets/Trazo/Scripts/Core/LevelGenerator.cs` los crea a partir del número de nivel y de una semilla que cambia en cada partida. Dentro de una partida el nivel no cambia, así que reintentar sirve para aprenderse el camino.
- **Vidas que se conservan.** Pasar de nivel no repone corazones. Si falta alguno, el laberinto trae un corazón; recogerlo devuelve una vida.
- **El corazón cuesta.** Como el trazo no se puede cruzar, de un callejón no se vuelve: el generador abre una pared para crear una segunda ruta, más larga y con más giros que la directa, y pone el corazón en mitad de ese desvío.

El generador garantiza que todo laberinto se puede completar: excava un laberinto perfecto (todas las celdas conectadas) y, antes de entregarlo, un piloto automático (`RouteRunner.cs`) lo recorre con las reglas reales; lo mismo con la ruta del corazón. Si nada cumple las exigencias del nivel tras muchos intentos, las afloja por etapas, de modo que siempre devuelve un laberinto.

La exigencia sube con el número de nivel. Todo está en `LevelGenerator.SpecFor`:

| Niveles | Tamaño | Entrada → salida |
| --- | --- | --- |
| 1–5 | 5×5 y 5×6 | abajo → arriba (los controles coinciden con la pantalla) |
| 6–10 | 6×7 | abajo → arriba o un lateral |
| 11–18 | 6×8 y 7×8 | abajo o un lateral → arriba o un lateral |
| 19–28 | 7×9 | además, a veces desde arriba (controles en espejo) |
| 29–40 | 8×9 y 8×10 | cualquier lado → cualquier otro |
| 41–55 | 9×11 y 9×12 | igual |
| 56–75 | 10×12 y 10×13 | igual |
| 76–90 | 10×13 y 11×13 | igual |
| 91–100 | 11×13 y 11×14 | igual |
| 101 en adelante | 11×14 (tamaño máximo) | igual |

Del nivel 41 en adelante la tabla da el tamaño con la entrada y la salida arriba o abajo. Un hueco lateral quita sitio a lo ancho, porque el lápiz o el rótulo necesitan espacio y el mapa va siempre centrado: esos niveles tienen 7 u 8 columnas y, si los dos huecos son laterales, hasta 16 filas (`LevelGenerator.ChooseLargeSize`).

El mapa se dibuja siempre centrado, esté donde esté la entrada o la salida. Hasta 8 columnas cabe dentro del ancho de la cabecera; con más, las paredes se extienden hacia los márgenes de la pantalla (sin llegar al borde) para que las celdas encojan lo menos posible. Ese cálculo está en `Assets/Trazo/Scripts/UI/MazeLayout.cs`.

Las celdas dejan de encoger en el tramo 76–90: desde ahí el mapa solo crece ocupando márgenes, y una prueba lo vigila. La ruta directa no crece con el mapa (80 celdas como máximo): lo que crece es el laberinto de alrededor. La cuenta regresiva dura lo mismo en todos los niveles; leer deprisa un mapa grande es parte del reto.

Con el número también crecen los giros permitidos por tramo de ruta, los giros encadenados y las bifurcaciones, y se acorta la recta inicial. Las pruebas generan los 110 primeros niveles con cuatro semillas, con y sin corazón (880 laberintos), y comprueban que todos se completan, que no hay celdas aisladas y que el corazón solo se alcanza desviándose.

## Sustituir el audio

Los sonidos de `Assets/Trazo/Resources/Audio/` son provisionales y están sintetizados con [tools/generate_audio.py](tools/generate_audio.py). Para cambiarlos, deja un archivo con el mismo nombre:

| Archivo | Uso |
| --- | --- |
| `pencil_loop` | Roce del lápiz, en bucle mientras avanza |
| `music_loop` | Instrumental de fondo, en bucle |
| `ui_click` | Botones |
| `countdown_tick`, `countdown_go` | Cuenta regresiva y arranque |
| `turn` | Giro |
| `crash`, `win`, `game_over` | Choque, victoria y fin de partida |

## Licencias

Las fuentes Fredoka y Caveat (`Assets/Trazo/Fonts/`) se distribuyen bajo la SIL Open Font License 1.1; los textos de la licencia están en esa misma carpeta.
