import { Illustration, TextLines } from "./Illustration";

/** Envoyer sa candidature : le CV sort de l'enveloppe, l'avion part. */
export function SendApplicationIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="38"
        y="18"
        width="64"
        height="70"
        rx="6"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="48"
        y="28"
        width="28"
        height="6"
        rx="3"
        className="fill-primary"
      />
      <TextLines x={48} y={42} widths={[44, 38, 42]} />
      <path
        d="M22 58l48 28 48-28v44a8 8 0 0 1-8 8H30a8 8 0 0 1-8-8z"
        className="fill-primary"
      />
      <path
        d="M22 58l48 28 48-28"
        fill="none"
        strokeWidth="2.5"
        strokeLinejoin="round"
        className="stroke-primary-foreground/60"
      />
      <path d="M154 12l-40 18 14 8z" className="fill-highlight" />
      <path d="M154 12l-26 26 3 14z" className="fill-highlight/60" />
    </Illustration>
  );
}
