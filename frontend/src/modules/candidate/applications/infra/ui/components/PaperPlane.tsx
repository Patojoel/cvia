import { cn } from "@/shared/lib/utils";

/** L'avion en papier : une candidature part. */
export function PaperPlane({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 170 150"
      aria-hidden="true"
      focusable="false"
      className={cn("h-28 w-auto shrink-0", className)}
    >
      <path d="M160 8L8 66l44 22z" className="fill-white" />
      <path d="M160 8L52 88l8 48 24-32z" className="fill-tile-blue/35" />
      <path d="M160 8L70 98l46 28z" className="fill-white" />
      <path d="M160 8L70 98l-10 38 24-32z" className="fill-header" />
    </svg>
  );
}
