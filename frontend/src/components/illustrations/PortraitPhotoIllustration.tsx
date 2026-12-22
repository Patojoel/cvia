import { Illustration } from "./Illustration";

/** Ajouter une photo de CV : un portrait cadré tête et épaules. */
export function PortraitPhotoIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="44"
        y="12"
        width="72"
        height="88"
        rx="10"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="52"
        y="20"
        width="56"
        height="64"
        rx="6"
        className="fill-muted"
      />
      <circle
        cx="80"
        cy="44"
        r="12"
        className="fill-primary/15 stroke-primary"
        strokeWidth="2"
      />
      <path
        d="M58 84c2-14 11-22 22-22s20 8 22 22"
        className="fill-primary/15 stroke-primary"
        strokeWidth="2"
      />
      <path
        d="M52 30v-10h10M108 30v-10h-10M52 74v10h10M108 74v10h-10"
        fill="none"
        strokeWidth="3"
        strokeLinecap="round"
        className="stroke-primary"
      />
      <circle cx="80" cy="108" r="6" className="fill-primary" />
    </Illustration>
  );
}
