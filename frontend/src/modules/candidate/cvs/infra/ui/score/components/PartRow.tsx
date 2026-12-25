/** Une partie du score : son nom, sa barre, ses points. */
export function PartRow({
  label,
  points,
  max,
}: {
  label: string;
  points: number;
  max: number;
}) {
  return (
    <li className="flex items-center gap-2.5 py-2">
      <span className="w-[42%] shrink-0 text-sm leading-tight">{label}</span>
      <span
        aria-hidden="true"
        className="h-2 flex-1 overflow-hidden rounded-full bg-muted"
      >
        <span
          className="block h-full rounded-full bg-primary"
          style={{ width: `${max > 0 ? (100 * points) / max : 0}%` }}
        />
      </span>
      <span className="w-14 shrink-0 text-right text-sm whitespace-nowrap tabular-nums">
        <strong>{points}</strong> / {max}
      </span>
    </li>
  );
}
