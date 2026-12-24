import { cn } from "@/shared/lib/utils";

/** Une coche qui se dessine : une partie est finie. */
export function DrawnTick({ className }: { className?: string }) {
  return (
    <svg
      viewBox="0 0 74 74"
      aria-hidden="true"
      className={cn("mx-auto size-18 shrink-0", className)}
    >
      <circle
        cx="37"
        cy="37"
        r="35"
        className="origin-center animate-in fill-success duration-300 zoom-in-50 motion-reduce:animate-none"
      />
      <path
        d="m22 38 10 10 20-21"
        pathLength={1}
        className="fill-none stroke-success-foreground transition-[stroke-dashoffset] delay-200 duration-500 ease-out starting:[stroke-dashoffset:1] motion-reduce:transition-none"
        style={{ strokeDasharray: 1 }}
        strokeWidth="6"
        strokeLinecap="round"
        strokeLinejoin="round"
      />
    </svg>
  );
}
