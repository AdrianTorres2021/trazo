import React from "react";
import { AbsoluteFill, Audio, Sequence, interpolate, staticFile, useVideoConfig } from "remotion";
import { CaptionBlock } from "./CaptionBlock";
import { Paper } from "./Paper";
import { Phone } from "./Phone";
import "./theme";
import { TOTAL_FRAMES, timelineFor, type Lang, type Timeline } from "./timeline";

/** La banda sonora es la del juego: su música, el roce del lápiz y sus efectos. */
const Soundtrack: React.FC<{ timeline: Timeline }> = ({ timeline }) => (
  <>
    <Audio
      src={staticFile("audio/music_loop.wav")}
      volume={(f) =>
        1 *
        interpolate(f, [0, 20, TOTAL_FRAMES - 50, TOTAL_FRAMES - 1], [0, 1, 1, 0], {
          extrapolateLeft: "clamp",
          extrapolateRight: "clamp",
        })
      }
    />
    {timeline.pencilSpans.map((span) => (
      <Sequence key={`lapiz-${span.from}`} from={span.from} durationInFrames={span.duration} layout="none">
        <Audio
          src={staticFile("audio/pencil_loop.wav")}
          loop
          volume={(f) =>
            0.4 *
            interpolate(f, [0, 5, span.duration - 6, span.duration - 1], [0, 1, 1, 0], {
              extrapolateLeft: "clamp",
              extrapolateRight: "clamp",
            })
          }
        />
      </Sequence>
    ))}
    {timeline.cues.map((cue, i) => (
      <Sequence key={`efecto-${i}`} from={cue.frame} layout="none">
        <Audio src={staticFile(cue.file)} volume={cue.volume} />
      </Sequence>
    ))}
  </>
);

export type TrailerProps = { lang: Lang };

/**
 * El tráiler. En vertical (redes y vídeos cortos) el subtítulo va sobre el teléfono; en
 * horizontal (la ficha de Google Play) va a su lado. El idioma cambia los subtítulos y las
 * grabaciones del juego; el guion y los tiempos son los mismos.
 */
export const Trailer: React.FC<TrailerProps> = ({ lang }) => {
  const { width, height } = useVideoConfig();
  const vertical = height > width;
  const timeline = timelineFor(lang);

  return (
    <AbsoluteFill>
      <Paper cell={vertical ? 54 : 60} />

      {vertical ? (
        <AbsoluteFill style={{ alignItems: "center" }}>
          <div style={{ position: "absolute", top: 70, height: 400, display: "flex", alignItems: "center" }}>
            {timeline.scenes.map((scene) => (
              <Sequence key={scene.id} from={scene.from} durationInFrames={scene.duration} layout="none">
                <CaptionBlock caption={scene.caption} duration={scene.duration} fontSize={92} align="center" maxWidth={1000} />
              </Sequence>
            ))}
          </div>
          <div style={{ position: "absolute", top: 478 }}>
            <Phone height={1360} timeline={timeline} />
          </div>
        </AbsoluteFill>
      ) : (
        <AbsoluteFill style={{ flexDirection: "row", alignItems: "center" }}>
          <div style={{ width: 760, display: "flex", justifyContent: "center" }}>
            <Phone height={980} timeline={timeline} />
          </div>
          <div style={{ flex: 1, display: "flex", alignItems: "center", paddingLeft: 30 }}>
            {timeline.scenes.map((scene) => (
              <Sequence key={scene.id} from={scene.from} durationInFrames={scene.duration} layout="none">
                <CaptionBlock caption={scene.caption} duration={scene.duration} fontSize={104} align="left" maxWidth={1080} />
              </Sequence>
            ))}
          </div>
        </AbsoluteFill>
      )}

      <Soundtrack timeline={timeline} />
    </AbsoluteFill>
  );
};
