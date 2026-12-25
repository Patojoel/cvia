import { MASCOT } from "./mascotColors";

/** Un trait arrondi ; `outlined` : bordé, pour rester visible sur du blanc. */
function Limb({
  d,
  width,
  color = MASCOT.paper,
  outlined = false,
}: {
  d: string;
  width: number;
  color?: string;
  outlined?: boolean;
}) {
  const line = {
    d,
    fill: "none",
    strokeLinecap: "round",
    strokeLinejoin: "round",
  } as const;
  return (
    <>
      {outlined && (
        <path {...line} stroke={MASCOT.edge} strokeWidth={width + 3} />
      )}
      <path {...line} stroke={color} strokeWidth={width} />
    </>
  );
}

/** Une main fermée et une main ouverte ; l'humeur choisit. `side` : 1 à droite, -1 à gauche. */
function Hand({ side }: { side: 1 | -1 }) {
  return (
    <>
      <g className="fist">
        <Limb outlined d="M0 0v5" width={13} />
        <Limb outlined d={`M${-5 * side} 1l${-3 * side} 4`} width={5} />
      </g>
      <g className="palm">
        <Limb
          outlined
          d={`M0 3L-6 15M0 3L-2 17.5M0 3L3 17M0 3L7.5 14M0 1l${8 * side} 1`}
          width={5}
        />
        <Limb outlined d="M0 1v3" width={12} />
      </g>
    </>
  );
}

/** Ce que tient la main droite : la loupe pour lire, le crayon pour écrire. */
function RightProps() {
  return (
    <>
      <g className="x p-lens">
        <Limb d="M0 2v14" width={6} color={MASCOT.gold} />
        <circle
          cy="31"
          r="15"
          fill="#cfe0ff"
          fillOpacity=".45"
          stroke={MASCOT.ink}
          strokeWidth="4.5"
        />
        <Limb d="M-8 27a9 9 0 0 1 6-6" width={3} />
      </g>
      <g className="x p-pen" transform="rotate(-28)">
        <path d="M-3.5-20h7V9L0 17-3.5 9z" fill={MASCOT.gold} />
        <path d="M-3.5 9L0 17l3.5-8z" fill="#ffe7c2" />
        <path d="M-1.3 14L0 17l1.3-3z" fill={MASCOT.ink} />
        <path d="M-3.5-20h7v-4a3.5 3.5 0 0 0-7 0z" fill="#e2647a" />
      </g>
    </>
  );
}

/** Ce que porte le bras gauche : le bloc pour écrire, la montre quand ça dure. */
function LeftProps() {
  return (
    <>
      <g className="x p-pad" transform="rotate(70)">
        <path
          d="M-2-13h36a3 3 0 0 1 3 3v25a3 3 0 0 1-3 3H-2z"
          fill={MASCOT.paper}
          stroke={MASCOT.edge}
          strokeWidth="2"
        />
        <Limb d="M6-5h18M6 2h22M6 9h13" width={2.5} color={MASCOT.blue} />
      </g>
      <g className="x p-watch">
        <path d="M-7-13H7" stroke={MASCOT.ink} strokeWidth="7" />
        <circle
          cy="-13"
          r="6.5"
          fill={MASCOT.gold}
          stroke={MASCOT.ink}
          strokeWidth="2"
        />
        <Limb d="M0-16v3h2.5" width={1.6} color={MASCOT.ink} />
      </g>
    </>
  );
}

/**
 * Un bras articulé : l'épaule (`lu`, `ru`) et le coude (`lf`, `rf`) tournent
 * selon l'humeur, les groupes autour portent les mouvements répétés.
 */
export function MascotArm({ side }: { side: 1 | -1 }) {
  const isRight = side === 1;
  return (
    <g
      className={isRight ? "r-arm" : "l-arm"}
      transform={`translate(${isRight ? 129 : 71} 138)`}
    >
      <g className={isRight ? "rw0" : "lw"}>
        <g className={isRight ? "ru" : "lu"}>
          <Limb outlined d="M0 10v15" width={9} />
          <Limb d="M0 0v11" width={16} color={MASCOT.blue} />
          <Limb d="M-7.5 16.5h15" width={4} color={MASCOT.gold} />
          <g transform="translate(0 25)">
            <g className={isRight ? "rf" : "lf"}>
              <g className={isRight ? "rw" : undefined}>
                <Limb outlined d="M0-2v22" width={9} />
                <g transform="translate(0 24)">
                  {isRight ? <RightProps /> : <LeftProps />}
                  <Hand side={side} />
                </g>
              </g>
            </g>
          </g>
        </g>
      </g>
    </g>
  );
}

export function MascotLeg({ side }: { side: 1 | -1 }) {
  return (
    <g transform={`translate(${side === 1 ? 114 : 86} 186)`}>
      <g className={side === 1 ? "rl" : "ll"}>
        <Limb d="M0 0v42" width={17} color={MASCOT.jeans} />
        <path
          d={`M${-8 * side} 40h${14 * side}q${12 * side} 2 ${12 * side} 9h${-26 * side}z`}
          fill={MASCOT.paper}
          stroke={MASCOT.edge}
          strokeWidth="1.5"
        />
        <path
          d={`M${-9 * side} 49h${27 * side}v4h${-27 * side}z`}
          fill={MASCOT.gold}
        />
      </g>
    </g>
  );
}
