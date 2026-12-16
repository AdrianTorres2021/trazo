import clipsEn from "./clips.en.json";
import clipsEs from "./clips.es.json";

/** Idiomas del tráiler. Cada uno tiene sus propias grabaciones del juego y sus subtítulos. */
export type Lang = "es" | "en";

type ClipEvent = { frame: number; type: string };
type Clip = { clip: string; frames: number; events: ClipEvent[] };

const clipsByLang: Record<Lang, Clip[]> = {
  es: clipsEs as Clip[],
  en: clipsEn as Clip[],
};

/** Un trozo de un clip grabado, colocado en la línea de tiempo del tráiler. */
export type Shot = {
  clip: string;
  /** Fotograma del clip por el que empieza. */
  startAt: number;
  /** Fotograma del tráiler en el que aparece. */
  from: number;
  duration: number;
};

export type Caption = {
  /** Texto principal; lo que va entre asteriscos se resalta en naranja. */
  title: string;
  /** Línea manuscrita de apoyo. */
  note?: string;
};

export type Scene = {
  id: string;
  from: number;
  duration: number;
  caption: Caption;
  shots: Shot[];
  /** Imagen fija en lugar de clips (la pantalla de inicio del cierre). */
  still?: string;
};

export type Cue = { frame: number; file: string; volume: number };

export type Timeline = {
  lang: Lang;
  scenes: Scene[];
  /** Los efectos del juego, en el fotograma del tráiler donde se ve lo que los provoca. */
  cues: Cue[];
  /** Tramos en los que el lápiz se mueve en pantalla: ahí suena su roce. */
  pencilSpans: Array<{ from: number; duration: number }>;
};

const s = (seconds: number) => Math.round(seconds * 60);

// Guion: siete escenas, 18 segundos. Cada subtítulo dura lo justo para leerse de un vistazo.
// Los tiempos son los mismos en todos los idiomas; solo cambian los textos.
const plan: Array<{ id: string; seconds: number; caption: Record<Lang, Caption> }> = [
  {
    id: "calma",
    seconds: 2.3,
    caption: {
      es: { title: "*Relájate.*", note: "y afina tu atención" },
      en: { title: "*Relax.*", note: "and sharpen your focus" },
    },
  },
  {
    id: "giros",
    seconds: 3.1,
    caption: {
      es: { title: "El lápiz avanza solo.\n*Tú solo giras.*" },
      en: { title: "The pencil never stops.\n*You just turn.*" },
    },
  },
  {
    id: "choque",
    seconds: 2.3,
    caption: {
      es: { title: "No choques ni\n*cruces tu trazo*" },
      en: { title: "Don't crash or\n*cross your line*" },
    },
  },
  {
    id: "infinitos",
    seconds: 2.8,
    caption: {
      es: { title: "Laberintos\n*infinitos*", note: "nunca el mismo dos veces" },
      en: { title: "Endless\n*mazes*", note: "never the same twice" },
    },
  },
  {
    id: "velocidad",
    seconds: 2.4,
    caption: {
      es: { title: "Tú eliges\n*la velocidad*" },
      en: { title: "You choose\n*the speed*" },
    },
  },
  {
    id: "vidas",
    seconds: 2.4,
    caption: {
      es: { title: "Recupera vidas\n*por el camino*" },
      en: { title: "Win back lives\n*along the way*" },
    },
  },
  {
    id: "cierre",
    seconds: 2.7,
    caption: {
      es: { title: "¿Hasta qué nivel\n*llegas?*", note: "TRAZO · laberintos a lápiz" },
      en: { title: "How far\n*can you go?*", note: "TRAZO · pencil mazes" },
    },
  },
];

const starts: Record<string, number> = {};
const durations: Record<string, number> = {};
let cursor = 0;
for (const item of plan) {
  starts[item.id] = cursor;
  durations[item.id] = s(item.seconds);
  cursor += s(item.seconds);
}

export const TOTAL_FRAMES = cursor;

const sounds: Record<string, { file: string; volume: number }> = {
  go: { file: "audio/countdown_go.wav", volume: 0.5 },
  turn: { file: "audio/turn.wav", volume: 0.45 },
  crash: { file: "audio/crash.wav", volume: 0.7 },
  win: { file: "audio/win.wav", volume: 0.6 },
  heart: { file: "audio/countdown_go.wav", volume: 0.7 },
  click: { file: "audio/ui_click.wav", volume: 0.6 },
};

const build = (lang: Lang): Timeline => {
  const clips = clipsByLang[lang];

  const clip = (name: string): Clip => {
    const found = clips.find((c) => c.clip === name);
    if (!found) {
      throw new Error(`Falta el clip "${name}" en clips.${lang}.json`);
    }
    return found;
  };

  /** Primer fotograma de un clip en el que ocurre algo (el choque, el corazón...). */
  const eventFrame = (name: string, type: string): number => {
    const found = clip(name).events.find((e) => e.type === type);
    if (!found) {
      throw new Error(`El clip "${name}" (${lang}) no tiene el evento "${type}"`);
    }
    return found.frame;
  };

  const shotsFor = (id: string): Shot[] => {
    const from = starts[id];
    const duration = durations[id];
    switch (id) {
      case "calma":
        // El final de la cuenta atrás y la salida del lápiz.
        return [{ clip: "juego", startAt: 0, from, duration }];
      case "giros":
        // La misma partida, sin corte: sigue donde la dejó la escena anterior.
        return [{ clip: "juego", startAt: durations.calma, from, duration }];
      case "choque": {
        // El choque cae pronto, para que dé tiempo a ver el aviso que sale después.
        const crash = eventFrame("choque", "crash");
        return [{ clip: "choque", startAt: Math.max(0, crash - s(0.95)), from, duration }];
      }
      case "infinitos": {
        // Cuatro laberintos cada vez más grandes, en cortes rápidos.
        const names = ["nivel20", "nivel45", "nivel75", "nivel101"];
        const each = Math.floor(duration / names.length);
        return names.map((name, i) => ({
          clip: name,
          startAt: s(0.9),
          from: from + i * each,
          duration: i === names.length - 1 ? duration - i * each : each,
        }));
      }
      case "velocidad":
        return [{ clip: "dificultad", startAt: 8, from, duration }];
      case "vidas": {
        // El corazón se recoge hacia el final, para que se vea llenarse el tercero.
        const heart = eventFrame("corazon", "heart");
        return [{ clip: "corazon", startAt: Math.max(0, heart - s(1.5)), from, duration }];
      }
      default:
        return [];
    }
  };

  const scenes: Scene[] = plan.map((item) => ({
    id: item.id,
    from: starts[item.id],
    duration: durations[item.id],
    caption: item.caption[lang],
    shots: shotsFor(item.id),
    still: item.id === "cierre" ? `stills/inicio.${lang}.png` : undefined,
  }));

  const cues: Cue[] = scenes.flatMap((scene) =>
    scene.shots.flatMap((shot) =>
      clip(shot.clip)
        .events.filter((e) => e.frame >= shot.startAt && e.frame < shot.startAt + shot.duration)
        .filter((e) => sounds[e.type] !== undefined)
        .map((e) => ({
          frame: shot.from + (e.frame - shot.startAt),
          file: sounds[e.type].file,
          volume: sounds[e.type].volume,
        })),
    ),
  );

  const pencilSpans = scenes.flatMap((scene) =>
    scene.shots.flatMap((shot) => {
      const events = clip(shot.clip).events;
      const on = events.find((e) => e.type === "pencil_on")?.frame ?? 0;
      const off = events.find((e) => e.type === "pencil_off")?.frame ?? clip(shot.clip).frames;
      const start = Math.max(on, shot.startAt);
      const end = Math.min(off, shot.startAt + shot.duration);
      if (shot.clip === "dificultad" || end - start < 6) {
        return [];
      }
      return [{ from: shot.from + (start - shot.startAt), duration: end - start }];
    }),
  );

  return { lang, scenes, cues, pencilSpans };
};

const cache: Partial<Record<Lang, Timeline>> = {};

export const timelineFor = (lang: Lang): Timeline => {
  const cached = cache[lang];
  if (cached) {
    return cached;
  }
  const built = build(lang);
  cache[lang] = built;
  return built;
};
