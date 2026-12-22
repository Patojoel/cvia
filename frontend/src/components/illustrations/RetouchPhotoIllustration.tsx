import { Illustration } from "./Illustration";

/** Retoucher la photo : avant (fond chargé), après (fond uni, tenue). */
export function RetouchPhotoIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="14"
        y="22"
        width="56"
        height="70"
        rx="8"
        className="fill-muted stroke-border"
        strokeWidth="2"
      />
      <path
        d="M14 70l16-14 12 10 10-8 18 14v12a8 8 0 0 1-8 8H22a8 8 0 0 1-8-8z"
        className="fill-muted-foreground/25"
      />
      <circle
        cx="42"
        cy="44"
        r="10"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="90"
        y="22"
        width="56"
        height="70"
        rx="8"
        className="fill-primary/15 stroke-primary"
        strokeWidth="2"
      />
      <circle
        cx="118"
        cy="44"
        r="10"
        className="fill-card stroke-primary"
        strokeWidth="2"
      />
      <path d="M98 92c2-14 9-20 20-20s18 6 20 20" className="fill-primary" />
      <path d="M118 72v20" className="stroke-card" strokeWidth="2" />
      <path
        d="M74 57h12m-4-4 4 4-4 4"
        fill="none"
        strokeWidth="2.5"
        strokeLinecap="round"
        strokeLinejoin="round"
        className="stroke-muted-foreground"
      />
    </Illustration>
  );
}
