import { Illustration, TextLines } from "./Illustration";

/** Créer son CV en répondant à des questions, une par écran. */
export function GuidedQuestionsIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="44"
        y="6"
        width="72"
        height="108"
        rx="12"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect x="54" y="18" width="52" height="4" rx="2" className="fill-muted" />
      <rect
        x="54"
        y="18"
        width="22"
        height="4"
        rx="2"
        className="fill-primary"
      />
      <rect
        x="52"
        y="32"
        width="48"
        height="24"
        rx="8"
        className="fill-primary/15"
      />
      <polygon points="56,56 56,64 64,56" className="fill-primary/15" />
      <TextLines x={58} y={39} widths={[34, 24]} />
      <rect
        x="60"
        y="70"
        width="48"
        height="24"
        rx="8"
        className="fill-primary"
      />
      <polygon points="104,94 104,102 96,94" className="fill-primary" />
      <rect
        x="66"
        y="77"
        width="30"
        height="4"
        rx="2"
        className="fill-primary-foreground/80"
      />
      <rect
        x="66"
        y="85"
        width="20"
        height="4"
        rx="2"
        className="fill-primary-foreground/80"
      />
    </Illustration>
  );
}
