import { Illustration, TextLines } from "./Illustration";

/** Coller le lien d'une offre d'emploi. */
export function OfferLinkIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <rect
        x="16"
        y="16"
        width="120"
        height="82"
        rx="8"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <path
        d="M16 24a8 8 0 0 1 8-8h104a8 8 0 0 1 8 8v8H16z"
        className="fill-muted"
      />
      <rect x="40" y="20" width="88" height="8" rx="4" className="fill-card" />
      <rect
        x="26"
        y="42"
        width="44"
        height="6"
        rx="3"
        className="fill-primary/40"
      />
      <TextLines x={26} y={56} widths={[80, 66, 74]} />
      <circle cx="128" cy="90" r="20" className="fill-primary" />
      <g
        fill="none"
        strokeWidth="3.5"
        strokeLinecap="round"
        className="stroke-primary-foreground"
      >
        <path d="M125 93l-4 4a5 5 0 0 1-7-7l4-4" />
        <path d="M131 87l4-4a5 5 0 0 0-7-7l-4 4" />
        <path d="M124 94l8-8" />
      </g>
    </Illustration>
  );
}
