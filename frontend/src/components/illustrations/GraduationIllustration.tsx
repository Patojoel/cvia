import { Illustration } from "./Illustration";

/** Ne pas avoir encore travaillé : une toque de diplômé. */
export function GraduationIllustration({ className }: { className?: string }) {
  return (
    <Illustration className={className}>
      <path d="M42 58v26c14 16 62 16 76 0V58z" className="fill-primary/45" />
      <path d="M80 18 14 46l66 28 66-28z" className="fill-primary" />
      <path
        d="M130 53v30"
        className="stroke-highlight"
        strokeWidth="6"
        strokeLinecap="round"
      />
      <circle cx="130" cy="90" r="8" className="fill-highlight" />
    </Illustration>
  );
}
