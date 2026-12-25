import { Illustration } from "./Illustration";

/** Parrainer : deux personnes et les crédits qu'elles reçoivent chacune. */
export function ReferralIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <circle cx="38" cy="50" r="17" className="fill-primary" />
      <path d="M10 108a28 28 0 0 1 56 0z" className="fill-primary" />
      <circle cx="122" cy="50" r="17" className="fill-primary/60" />
      <path d="M94 108a28 28 0 0 1 56 0z" className="fill-primary/60" />
      <circle cx="68" cy="24" r="13" className="fill-highlight" />
      <circle cx="92" cy="24" r="13" className="fill-highlight/70" />
      <path
        d="M68 18v12M92 18v12"
        fill="none"
        strokeWidth="3"
        strokeLinecap="round"
        className="stroke-card"
      />
    </Illustration>
  );
}
