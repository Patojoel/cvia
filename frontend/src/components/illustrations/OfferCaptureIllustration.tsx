import { Illustration, TextLines } from "./Illustration";

/** Envoyer une capture ou une photo de l'offre. */
export function OfferCaptureIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="34"
        y="18"
        width="92"
        height="76"
        rx="6"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="44"
        y="28"
        width="40"
        height="6"
        rx="3"
        className="fill-primary/40"
      />
      <TextLines x={44} y={42} widths={[70, 58, 66, 48]} />
      <path
        d="M26 30V12h18M134 30V12h-18M26 82v18h18M134 82v18h-18"
        fill="none"
        strokeWidth="4"
        strokeLinecap="round"
        className="stroke-primary"
      />
    </Illustration>
  );
}
