import React from "react";
import { interpolate, spring, useCurrentFrame, useVideoConfig } from "remotion";
import { Sparks, Swoosh } from "./Paper";
import { colors } from "./theme";
import type { Caption } from "./timeline";

type Segment = { text: string; accent: boolean };

/** Parte una línea en tramos normales y resaltados (los que van entre asteriscos). */
const segmentsOf = (line: string): Segment[] =>
  line
    .split("*")
    .map((text, i) => ({ text, accent: i % 2 === 1 }))
    .filter((segment) => segment.text.length > 0);

/**
 * Subtítulo de una escena: entra línea a línea con un pequeño rebote, se subraya a mano y
 * sale justo antes del corte.
 */
export const CaptionBlock: React.FC<{
  caption: Caption;
  duration: number;
  fontSize: number;
  align: "center" | "left";
  maxWidth: number;
}> = ({ caption, duration, fontSize, align, maxWidth }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const lines = caption.title.split("\n");

  const exit = interpolate(frame, [duration - 9, duration - 1], [1, 0], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
  const drawn = spring({ frame: frame - 10 - lines.length * 5, fps, config: { damping: 200 }, durationInFrames: 26 });
  const noteIn = spring({ frame: frame - 16 - lines.length * 5, fps, config: { damping: 14, mass: 0.6 } });
  const sparkle = spring({ frame: frame - 6, fps, config: { damping: 12, mass: 0.5 } });

  return (
    <div
      style={{
        display: "flex",
        flexDirection: "column",
        alignItems: align === "center" ? "center" : "flex-start",
        maxWidth,
        opacity: exit,
        transform: `translateY(${(1 - exit) * -18}px)`,
      }}
    >
      {lines.map((line, i) => {
        const enter = spring({ frame: frame - i * 5, fps, config: { damping: 13, mass: 0.7, stiffness: 170 } });
        const isLast = i === lines.length - 1;
        return (
          <div
            key={line}
            style={{
              display: "flex",
              alignItems: "center",
              fontFamily: "Fredoka",
              fontWeight: 700,
              fontSize,
              lineHeight: 1.08,
              color: colors.ink,
              whiteSpace: "nowrap",
              opacity: Math.min(1, enter * 1.6),
              transform: `translateY(${(1 - enter) * 46}px) scale(${0.86 + 0.14 * enter})`,
              transformOrigin: align === "center" ? "center bottom" : "left bottom",
            }}
          >
            {isLast && align === "center" ? (
              <div style={{ marginRight: fontSize * 0.1 }}>
                <Sparks size={fontSize * 0.62} angle={180} progress={sparkle} />
              </div>
            ) : null}
            <span>
              {segmentsOf(line).map((segment) => (
                <span key={segment.text} style={{ color: segment.accent ? colors.orange : colors.ink }}>
                  {segment.text}
                </span>
              ))}
            </span>
            {isLast ? (
              <div style={{ marginLeft: fontSize * 0.1 }}>
                <Sparks size={fontSize * 0.62} angle={0} progress={sparkle} />
              </div>
            ) : null}
          </div>
        );
      })}

      <div style={{ marginTop: fontSize * 0.06 }}>
        <Swoosh width={fontSize * 4.4} progress={drawn} />
      </div>

      {caption.note ? (
        <div
          style={{
            marginTop: fontSize * 0.1,
            fontFamily: "Caveat",
            fontSize: fontSize * 0.62,
            color: colors.ink,
            whiteSpace: "nowrap",
            opacity: Math.min(1, noteIn * 1.4),
            transform: `translateY(${(1 - noteIn) * 22}px) rotate(-2deg)`,
          }}
        >
          {caption.note}
        </div>
      ) : null}
    </div>
  );
};
