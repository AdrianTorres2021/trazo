import React from "react";
import { AbsoluteFill } from "remotion";
import { colors } from "./theme";

/** Fondo de papel cuadriculado, como el del juego. */
export const Paper: React.FC<{ cell?: number }> = ({ cell = 54 }) => {
  const line = "rgba(35, 31, 28, 0.075)";
  return (
    <AbsoluteFill
      style={{
        backgroundColor: colors.paper,
        backgroundImage: `linear-gradient(${line} 2px, transparent 2px), linear-gradient(90deg, ${line} 2px, transparent 2px)`,
        backgroundSize: `${cell}px ${cell}px`,
        backgroundPosition: "center top",
      }}
    />
  );
};

/** Rayitas que irradian desde un punto: el adorno de chispas del juego. */
export const Sparks: React.FC<{
  size: number;
  /** Ángulo central en grados: 0 mira a la derecha, 180 a la izquierda. */
  angle: number;
  progress: number;
  color?: string;
}> = ({ size, angle, progress, color = colors.orange }) => {
  const rays = [-34, 0, 34];
  return (
    <svg width={size} height={size} viewBox="-50 -50 100 100" style={{ overflow: "visible" }}>
      {rays.map((offset, i) => {
        const a = ((angle + offset) * Math.PI) / 180;
        const inner = 14;
        const reach = (i === 1 ? 46 : 38) * progress;
        const outer = inner + Math.max(0, reach - inner);
        return (
          <line
            key={offset}
            x1={Math.cos(a) * inner}
            y1={Math.sin(a) * inner}
            x2={Math.cos(a) * outer}
            y2={Math.sin(a) * outer}
            stroke={color}
            strokeWidth={8}
            strokeLinecap="round"
            opacity={progress > 0.05 ? 1 : 0}
          />
        );
      })}
    </svg>
  );
};

/** Subrayado a mano que se dibuja de izquierda a derecha. */
export const Swoosh: React.FC<{ width: number; progress: number }> = ({ width, progress }) => {
  const length = 420;
  return (
    <svg width={width} height={width * 0.09} viewBox="0 0 400 36" style={{ overflow: "visible" }}>
      <path
        d="M 8 28 C 120 4, 260 12, 392 18"
        fill="none"
        stroke={colors.orange}
        strokeWidth={9}
        strokeLinecap="round"
        strokeDasharray={length}
        strokeDashoffset={length * (1 - progress)}
      />
    </svg>
  );
};
