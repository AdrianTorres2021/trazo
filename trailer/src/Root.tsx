import React from "react";
import { Composition } from "remotion";
import { Trailer, type TrailerProps } from "./Trailer";
import { FPS } from "./theme";
import { TOTAL_FRAMES, type Lang } from "./timeline";

const langs: Array<{ lang: Lang; suffix: string }> = [
  { lang: "es", suffix: "ES" },
  { lang: "en", suffix: "EN" },
];

export const Root: React.FC = () => (
  <>
    {langs.map(({ lang, suffix }) => (
      <React.Fragment key={lang}>
        {/* 9:16, para Reels, TikTok, Shorts e historias. */}
        <Composition<any, TrailerProps>
          id={`TrailerVertical${suffix}`}
          component={Trailer}
          durationInFrames={TOTAL_FRAMES}
          fps={FPS}
          width={1080}
          height={1920}
          defaultProps={{ lang }}
        />
        {/* 16:9, el formato que recomienda Google Play para el vídeo de la ficha. */}
        <Composition<any, TrailerProps>
          id={`TrailerHorizontal${suffix}`}
          component={Trailer}
          durationInFrames={TOTAL_FRAMES}
          fps={FPS}
          width={1920}
          height={1080}
          defaultProps={{ lang }}
        />
      </React.Fragment>
    ))}
  </>
);
