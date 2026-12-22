import { Illustration, TextLines } from "./Illustration";

/** Prendre en photo un CV papier. */
export function PaperCvPhotoIllustration({
  className,
}: {
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <rect
        x="48"
        y="4"
        width="64"
        height="112"
        rx="12"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <g transform="rotate(-6 80 52)">
        <rect
          x="62"
          y="24"
          width="36"
          height="50"
          rx="3"
          className="fill-muted"
        />
        <TextLines x={67} y={32} widths={[18, 26, 22, 26]} gap={9} />
      </g>
      <path
        d="M58 26v-8h8M102 26v-8h-8M58 76v8h8M102 76v8h-8"
        fill="none"
        strokeWidth="3"
        strokeLinecap="round"
        className="stroke-primary"
      />
      <circle cx="80" cy="100" r="8" className="fill-primary" />
    </Illustration>
  );
}
