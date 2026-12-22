import { Illustration, TextLines } from "./Illustration";

/** Importer un ancien CV (PDF ou Word). */
export function ImportFileIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <path
        d="M42 14h40l16 16v62a6 6 0 0 1-6 6H42a6 6 0 0 1-6-6V20a6 6 0 0 1 6-6z"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <path
        d="M82 14v12a4 4 0 0 0 4 4h12"
        className="fill-muted stroke-border"
        strokeWidth="2"
      />
      <rect
        x="46"
        y="40"
        width="24"
        height="10"
        rx="3"
        className="fill-primary/15"
      />
      <TextLines x={46} y={58} widths={[40, 34, 40, 26]} />
      <circle cx="112" cy="80" r="20" className="fill-primary" />
      <path
        d="M112 90V71m-8 8 8-8 8 8"
        fill="none"
        strokeWidth="4"
        strokeLinecap="round"
        strokeLinejoin="round"
        className="stroke-primary-foreground"
      />
    </Illustration>
  );
}
