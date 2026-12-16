import React from "react";
import { Img, OffthreadVideo, Sequence, interpolate, staticFile, useCurrentFrame } from "remotion";
import { colors } from "./theme";
import { TOTAL_FRAMES, type Timeline } from "./timeline";

// Proporción de las grabaciones: la pantalla de un teléfono de 1080 x 2340.
const SCREEN_RATIO = 1080 / 2340;

/** Un trozo de clip con una entrada rápida, para que cada corte se note sin marear. */
const Shot: React.FC<{ src: string; startAt: number; hardCut: boolean }> = ({ src, startAt, hardCut }) => {
  const frame = useCurrentFrame();
  const enter = hardCut ? 1 : interpolate(frame, [0, 7], [0, 1], { extrapolateRight: "clamp" });
  return (
    <OffthreadVideo
      src={staticFile(src)}
      startFrom={startAt}
      muted
      style={{
        width: "100%",
        height: "100%",
        opacity: enter,
        transform: `scale(${1.035 - 0.035 * enter})`,
      }}
    />
  );
};

/**
 * El teléfono con el juego dentro. Todo lo que se ve en su pantalla son grabaciones del
 * juego real, en el idioma del tráiler; el marco es genérico, sin marca.
 */
export const Phone: React.FC<{ height: number; timeline: Timeline }> = ({ height, timeline }) => {
  const frame = useCurrentFrame();
  const width = height * SCREEN_RATIO;
  const border = Math.round(height * 0.009);
  const radius = Math.round(height * 0.045);

  // Una respiración muy lenta: el vídeo no se queda nunca del todo quieto.
  const float = Math.sin((frame / TOTAL_FRAMES) * Math.PI * 4) * 6;
  const arrive = interpolate(frame, [0, 22], [0, 1], { extrapolateRight: "clamp" });
  const eased = 1 - Math.pow(1 - arrive, 3);

  return (
    <div
      style={{
        width: width + border * 2,
        height: height + border * 2,
        borderRadius: radius + border,
        border: `${border}px solid ${colors.ink}`,
        backgroundColor: colors.paper,
        boxShadow: "0 30px 70px rgba(35, 31, 28, 0.22), 0 6px 14px rgba(35, 31, 28, 0.16)",
        overflow: "hidden",
        boxSizing: "border-box",
        position: "relative",
        opacity: eased,
        transform: `translateY(${float + (1 - eased) * 60}px) scale(${0.96 + 0.04 * eased})`,
      }}
    >
      {timeline.scenes.map((scene) =>
        scene.still ? (
          <Sequence key={scene.id} from={scene.from} durationInFrames={scene.duration} layout="none">
            <Img src={staticFile(scene.still)} style={{ position: "absolute", inset: 0, width: "100%", height: "100%" }} />
          </Sequence>
        ) : (
          scene.shots.map((shot, i) => (
            <Sequence key={`${scene.id}-${i}`} from={shot.from} durationInFrames={shot.duration} layout="none">
              <div style={{ position: "absolute", inset: 0, backgroundColor: colors.paper }}>
                {/* La escena «giros» continúa la partida de la anterior: ahí no hay corte. */}
                <Shot
                  src={`clips/${timeline.lang}/${shot.clip}.mp4`}
                  startAt={shot.startAt}
                  hardCut={scene.id === "giros"}
                />
              </div>
            </Sequence>
          ))
        ),
      )}
    </div>
  );
};
