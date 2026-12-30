/** La coche dont le trait se dessine ; immobile avec `prefers-reduced-motion`. */
export function DrawnCheck() {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="2.5"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      className="size-5 shrink-0"
    >
      <path
        d="M5 12.5l4.5 4.5L19 7.5"
        pathLength="1"
        className="[stroke-dasharray:1] motion-safe:animate-draw-check"
      />
    </svg>
  );
}
