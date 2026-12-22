import { Illustration } from "./Illustration";

/** Adapter son CV à une offre : les éléments du CV qui répondent à l'offre ressortent. */
export function TailorCvIllustration({ className }: { className?: string }) {
  const line = "fill-muted-foreground/25";

  return (
    <Illustration className={className}>
      <rect
        x="10"
        y="16"
        width="56"
        height="80"
        rx="6"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="18"
        y="26"
        width="28"
        height="6"
        rx="3"
        className="fill-muted-foreground/40"
      />
      <rect
        x="18"
        y="42"
        width="40"
        height="5"
        rx="2.5"
        className="fill-primary"
      />
      <rect x="18" y="54" width="34" height="4" rx="2" className={line} />
      <rect
        x="18"
        y="64"
        width="40"
        height="5"
        rx="2.5"
        className="fill-primary"
      />
      <rect x="18" y="76" width="30" height="4" rx="2" className={line} />

      <rect
        x="94"
        y="16"
        width="56"
        height="80"
        rx="6"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <circle cx="108" cy="30" r="6" className="fill-primary/15" />
      <rect
        x="118"
        y="27"
        width="24"
        height="5"
        rx="2.5"
        className="fill-muted-foreground/40"
      />
      <rect
        x="102"
        y="42"
        width="40"
        height="5"
        rx="2.5"
        className="fill-primary"
      />
      <rect x="102" y="54" width="32" height="4" rx="2" className={line} />
      <rect
        x="102"
        y="64"
        width="40"
        height="5"
        rx="2.5"
        className="fill-primary"
      />
      <rect x="102" y="76" width="36" height="4" rx="2" className={line} />

      <g
        fill="none"
        strokeWidth="2"
        strokeDasharray="3 3"
        className="stroke-primary"
      >
        <path d="M60 44.5h40" />
        <path d="M60 66.5h40" />
      </g>
    </Illustration>
  );
}
