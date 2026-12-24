import { Illustration } from "./Illustration";

/** Avoir déjà travaillé : une sacoche. */
export function WorkBagIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <path
        d="M60 38V28a10 10 0 0 1 10-10h20a10 10 0 0 1 10 10v10"
        className="fill-none stroke-foreground/70"
        strokeWidth="7"
      />
      <rect
        x="24"
        y="36"
        width="112"
        height="70"
        rx="12"
        className="fill-primary"
      />
      <path d="M24 60h112v10H24z" className="fill-foreground/25" />
      <rect
        x="70"
        y="55"
        width="20"
        height="21"
        rx="5"
        className="fill-highlight"
      />
    </Illustration>
  );
}
