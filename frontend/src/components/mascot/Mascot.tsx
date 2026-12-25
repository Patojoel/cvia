import { cn } from "@/shared/lib/utils";

import "./mascot.css";
import { MASCOT } from "./mascotColors";
import { MascotHead } from "./MascotHead";
import { MascotArm, MascotLeg } from "./MascotLimbs";

/**
 * Ce que fait la mascotte : saluer, marcher (ça charge), lire, écrire,
 * regarder sa montre (ça dure), se réjouir, s'excuser.
 */
export type MascotMood =
  "hello" | "walk" | "read" | "write" | "wait" | "yes" | "sorry";

function Polo() {
  return (
    <>
      <path d="M69 138q1-12 15-12h32q14 0 15 12l2 40H67z" fill={MASCOT.blue} />
      <path d="M67 176h66v8H67z" fill="#7a4a24" />
      <rect
        x="94"
        y="175"
        width="12"
        height="10"
        rx="2"
        fill="none"
        stroke={MASCOT.gold}
        strokeWidth="2.5"
      />
      <path d="M97 134h6v20h-6z" fill="#24408f" />
      <circle cx="100" cy="142" r="1.6" fill="#fff" />
      <circle cx="100" cy="149" r="1.6" fill="#fff" />
      <path
        d="M84 124l16 11-10 9-10-15zM116 124l-16 11 10 9 10-15z"
        fill={MASCOT.gold}
      />
      <rect x="110" y="150" width="16" height="11" rx="2" fill="#fff" />
      <path
        d="M113 154h6M113 157.5h10"
        stroke={MASCOT.blue}
        strokeWidth="1.8"
        strokeLinecap="round"
      />
    </>
  );
}

/**
 * La mascotte de CV IA : une tête de CV, deux mains, deux pieds. Décorative :
 * le texte à côté dit ce qui se passe (`PageLoader`, `BlockLoader`). Elle passe
 * d'une humeur à l'autre sans saccade, et reste immobile si le téléphone
 * demande moins d'animations.
 */
export function Mascot({
  mood = "walk",
  className,
}: {
  mood?: MascotMood;
  className?: string;
}) {
  return (
    <svg
      viewBox="0 0 200 250"
      data-mood={mood}
      aria-hidden="true"
      className={cn("mascot h-auto w-40 shrink-0", className)}
    >
      <g transform="translate(100 239)">
        <ellipse className="gr" rx="46" ry="6" fill="#0b1230" opacity=".16" />
      </g>
      <g className="all">
        <MascotLeg side={-1} />
        <MascotLeg side={1} />
        <Polo />
        <g transform="translate(100 130)">
          <g className="hd">
            <g className="bob">
              <MascotHead />
            </g>
          </g>
        </g>
        <MascotArm side={-1} />
        <MascotArm side={1} />
      </g>
    </svg>
  );
}

/** Son visage seul, pour un bouton ou une ligne : il cligne et se balance pendant l'attente. */
export function MascotFace({
  mood = "walk",
  className,
}: {
  mood?: MascotMood;
  className?: string;
}) {
  return (
    <svg
      viewBox="-58 -120 116 124"
      data-mood={mood}
      aria-hidden="true"
      className={cn("mascot mascot-face size-7 shrink-0", className)}
    >
      <g className="bob">
        <MascotHead />
      </g>
    </svg>
  );
}
