import { Illustration } from "./Illustration";

/** La lettre de motivation : une feuille de texte qui sort d'une enveloppe, à côté du CV adapté. */
export function CoverLetterIllustration({ className }: { className?: string }) {
  const line = "fill-muted-foreground/25";

  return (
    <Illustration className={className}>
      <rect
        x="14"
        y="20"
        width="44"
        height="62"
        rx="5"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="21"
        y="29"
        width="22"
        height="5"
        rx="2.5"
        className="fill-muted-foreground/40"
      />
      <rect x="21" y="41" width="30" height="4" rx="2" className={line} />
      <rect x="21" y="51" width="26" height="4" rx="2" className={line} />
      <rect x="21" y="61" width="30" height="4" rx="2" className={line} />

      <rect
        x="70"
        y="54"
        width="76"
        height="48"
        rx="5"
        className="fill-primary/15 stroke-primary"
        strokeWidth="2"
      />
      <rect
        x="80"
        y="12"
        width="56"
        height="64"
        rx="5"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="88"
        y="22"
        width="28"
        height="5"
        rx="2.5"
        className="fill-muted-foreground/40"
      />
      <rect x="88" y="34" width="40" height="4" rx="2" className={line} />
      <rect
        x="88"
        y="44"
        width="40"
        height="5"
        rx="2.5"
        className="fill-primary"
      />
      <rect x="88" y="56" width="34" height="4" rx="2" className={line} />
      <path
        d="M70 59l38 24 38-24v38a5 5 0 0 1-5 5H75a5 5 0 0 1-5-5z"
        className="fill-primary/25 stroke-primary"
        strokeWidth="2"
        strokeLinejoin="round"
      />
    </Illustration>
  );
}
