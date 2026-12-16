import { continueRender, delayRender, staticFile } from "remotion";

// Los mismos colores que el juego (Assets/Trazo/Scripts/UI/Palette.cs).
export const colors = {
  paper: "#FBF3E4",
  paperLight: "#FFF9EE",
  ink: "#231F1C",
  graphite: "#6E6862",
  orange: "#DD6B2C",
  orangeDark: "#B9531B",
  orangeSoft: "#FCE6CC",
};

export const FPS = 60;

// Las fuentes del juego. El render espera a que estén cargadas para no medir con otra.
const fonts: Array<[string, string, string]> = [
  ["Fredoka", "fonts/Fredoka-Bold.ttf", "700"],
  ["Fredoka", "fonts/Fredoka-SemiBold.ttf", "600"],
  ["Fredoka", "fonts/Fredoka-Medium.ttf", "500"],
  ["Fredoka", "fonts/Fredoka-Regular.ttf", "400"],
  ["Caveat", "fonts/Caveat-Regular.ttf", "400"],
];

if (typeof document !== "undefined") {
  const handle = delayRender("Cargando las fuentes del juego");
  Promise.all(
    fonts.map(([family, file, weight]) => {
      const face = new FontFace(family, `url(${staticFile(file)})`, { weight });
      return face.load().then((loaded) => {
        (document.fonts as unknown as { add(font: FontFace): void }).add(loaded);
      });
    }),
  )
    .then(() => continueRender(handle))
    .catch((error) => {
      console.error("No se pudieron cargar las fuentes", error);
      continueRender(handle);
    });
}
