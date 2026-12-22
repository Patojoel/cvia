import { Illustration, TextLines } from "./Illustration";

/** Recharger ses crédits par Mobile Money ou par carte. */
export function TopUpIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <rect
        x="40"
        y="6"
        width="56"
        height="108"
        rx="12"
        className="fill-card stroke-border"
        strokeWidth="2"
      />
      <circle cx="68" cy="40" r="16" className="fill-primary" />
      <path
        d="M68 32v16M60 40h16"
        strokeWidth="4"
        strokeLinecap="round"
        className="stroke-primary-foreground"
      />
      <TextLines x={52} y={66} widths={[32, 22]} />
      <rect
        x="50"
        y="88"
        width="36"
        height="12"
        rx="6"
        className="fill-primary/15"
      />
      <g
        className="fill-highlight stroke-highlight-foreground/30"
        strokeWidth="1.5"
      >
        <ellipse cx="120" cy="96" rx="18" ry="6" />
        <ellipse cx="120" cy="88" rx="18" ry="6" />
        <ellipse cx="120" cy="80" rx="18" ry="6" />
      </g>
    </Illustration>
  );
}
