import { Illustration } from "./Illustration";

/** Page introuvable : une page vide qu'on cherche. */
export function NotFoundIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <rect
        x="40"
        y="14"
        width="60"
        height="82"
        rx="6"
        fill="none"
        strokeWidth="2"
        strokeDasharray="6 5"
        className="stroke-muted-foreground/50"
      />
      <circle
        cx="102"
        cy="74"
        r="16"
        strokeWidth="5"
        className="fill-card stroke-primary"
      />
      <path
        d="M113 86l14 14"
        strokeWidth="6"
        strokeLinecap="round"
        className="stroke-primary"
      />
    </Illustration>
  );
}
