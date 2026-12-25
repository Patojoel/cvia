import { Illustration, TextLines } from "./Illustration";

/** Recevoir des offres chaque jour : une annonce et la cloche qui prévient. */
export function DailyAlertIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <rect
        x="24"
        y="24"
        width="76"
        height="86"
        rx="10"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <rect
        x="34"
        y="36"
        width="36"
        height="8"
        rx="4"
        className="fill-primary"
      />
      <TextLines x={34} y={56} widths={[54, 46, 52, 30]} gap={12} />
      <path
        d="M112 34c-15 0-24 11-24 26v16l-8 11h64l-8-11V60c0-15-9-26-24-26z"
        className="fill-highlight"
      />
      <circle cx="112" cy="31" r="6" className="fill-highlight" />
      <path d="M103 92a9 9 0 0 0 18 0z" className="fill-foreground/70" />
    </Illustration>
  );
}
