import { Illustration, TextLines } from "./Illustration";

/** Coller le texte de l'offre. */
export function OfferTextIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <rect
        x="46"
        y="10"
        width="68"
        height="100"
        rx="8"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="64"
        y="4"
        width="32"
        height="14"
        rx="5"
        className="fill-primary"
      />
      <TextLines x={56} y={30} widths={[48, 40, 48, 44, 48, 30]} gap={11} />
      <rect
        x="89"
        y="81"
        width="3"
        height="12"
        rx="1.5"
        className="fill-primary"
      />
    </Illustration>
  );
}
