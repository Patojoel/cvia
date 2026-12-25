import { MASCOT } from "./mascotColors";

/** Un trait noir arrondi : sourcil, œil fermé, bouche. */
function Ink({
  d,
  width,
  className,
}: {
  d: string;
  width: number;
  className?: string;
}) {
  return (
    <path
      className={className}
      d={d}
      fill="none"
      stroke={MASCOT.ink}
      strokeWidth={width}
      strokeLinecap="round"
    />
  );
}

function Eye({ x }: { x: number }) {
  return (
    <g transform={`translate(${x} -52)`}>
      <g className="ey">
        <ellipse
          rx="13"
          ry="15"
          fill="#fff"
          stroke={MASCOT.edge}
          strokeWidth="1.5"
        />
        <g className="pu">
          <g className="pu2">
            <circle r="9" cy="1" fill={MASCOT.iris} />
            <circle r="5.5" cy="1" fill="#120d18" />
            <circle cx="-3.2" cy="-3" r="3" fill="#fff" />
            <circle cx="3" cy="5" r="1.5" fill="#fff" />
          </g>
        </g>
        <Ink d="M-13.5-4Q-9-16 1-16T14-5M-12-8l-5-3M12.5-9l5-3" width={3} />
      </g>
      <Ink className="x joy" d="M-10 3Q0-12 10 3" width={4.5} />
    </g>
  );
}

/** Une bouche par humeur ; `mascot.css` montre celle du moment. */
function Mouths() {
  return (
    <g transform="translate(0 -23)">
      <Ink className="x m-smile" d="M-10-2Q0 9 10-2" width={3.5} />
      <g className="x m-open">
        <path d="M-13-4Q0 0 13-4 12 13 0 13T-13-4z" fill={MASCOT.mouth} />
        <path d="M-11.5-3.5Q0 0 11.5-3.5L10.5 1Q0 4-10.5 1z" fill="#fff" />
        <path d="M-7 9Q0 3 7 9 4 13 0 13T-7 9z" fill="#f28a94" />
      </g>
      <ellipse className="x m-o" rx="4.5" ry="5.5" cy="2" fill={MASCOT.mouth} />
      <Ink className="x m-flat" d="M-7 2Q0 0 7 3" width={3.5} />
      <Ink className="x m-sad" d="M-9 6Q0-4 9 6" width={3.5} />
    </g>
  );
}

/** La tête : une feuille de CV au coin plié, son trombone, et un visage. */
export function MascotHead() {
  return (
    <>
      <path
        d="M-28-114H28L52-90V-24Q52 0 28 0H-28Q-52 0-52-24V-90Q-52-114-28-114z"
        fill={MASCOT.paper}
        stroke={MASCOT.edge}
        strokeWidth="2.5"
      />
      <path
        d="M-52-32V-24Q-52 0-28 0H28Q52 0 52-24v-8Q51-7 28-7H-28Q-51-7-52-32z"
        fill={MASCOT.shade}
      />
      <path
        d="M28-114V-98Q28-90 36-90H52z"
        fill={MASCOT.gold}
        stroke={MASCOT.edge}
        strokeWidth="2"
        strokeLinejoin="round"
      />
      <rect
        x="-32"
        y="-103"
        width="40"
        height="7"
        rx="3.5"
        fill={MASCOT.blue}
      />
      <rect x="-32" y="-92" width="24" height="5" rx="2.5" fill={MASCOT.edge} />
      <path
        d="M-50-70v-20a7 7 0 0 1 14 0v17a4 4 0 0 1-8 0v-14"
        fill="none"
        stroke={MASCOT.gold}
        strokeWidth="3.5"
        strokeLinecap="round"
        transform="translate(-3 4) rotate(-6 -43 -80)"
      />
      <ellipse cx="-33" cy="-29" rx="8" ry="5" fill={MASCOT.cheek} />
      <ellipse cx="33" cy="-29" rx="8" ry="5" fill={MASCOT.cheek} />
      <Eye x={-22} />
      <Eye x={22} />
      <g transform="translate(-22 -73)">
        <g className="bl">
          <Ink d="M-8 1Q0-5 8 1" width={4} />
        </g>
      </g>
      <g transform="translate(22 -73)">
        <g className="br">
          <Ink d="M-8 1Q0-5 8 1" width={4} />
        </g>
      </g>
      <Mouths />
      <g transform="translate(44 -66)">
        <path
          className="x p-drop"
          d="M0-8Q6 0 6 4a6 6 0 0 1-12 0Q-6 0 0-8z"
          fill="#4f8cf0"
        />
      </g>
    </>
  );
}
