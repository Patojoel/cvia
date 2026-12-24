import { Illustration, TextLines } from "./Illustration";

/** Valider un paiement Mobile Money sur son téléphone (code secret). */
export function PhoneApprovalIllustration({
  className,
  refused = false,
}: {
  className?: string;
  /** Paiement refusé ou sans réponse : une croix à la place de la coche. */
  refused?: boolean;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="48"
        y="6"
        width="56"
        height="108"
        rx="12"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="56"
        y="22"
        width="40"
        height="26"
        rx="6"
        className="fill-primary/15"
      />
      <TextLines x={62} y={30} widths={[28, 18]} />
      <g className="fill-muted-foreground/30">
        <circle cx="62" cy="62" r="5" />
        <circle cx="76" cy="62" r="5" />
        <circle cx="90" cy="62" r="5" />
        <circle cx="62" cy="76" r="5" />
        <circle cx="76" cy="76" r="5" />
        <circle cx="90" cy="76" r="5" />
      </g>
      <rect
        x="58"
        y="92"
        width="36"
        height="12"
        rx="6"
        className="fill-primary"
      />
      <circle cx="122" cy="34" r="14" className="fill-highlight" />
      <path
        d={refused ? "M117 29l10 10M127 29l-10 10" : "M115 34l5 5 9-10"}
        strokeWidth="3"
        strokeLinecap="round"
        strokeLinejoin="round"
        fill="none"
        className="stroke-highlight-foreground"
      />
    </Illustration>
  );
}
