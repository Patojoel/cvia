import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** Le score en grand, sur le bleu de l'en-tête ; sans nombre, « Score à venir ». */
export function ScoreNumber({
  value,
  caption,
}: {
  value: number | null;
  caption: string;
}) {
  const { formatMessage } = useI18n();
  if (value === null)
    return (
      <p className="py-2 text-3xl leading-tight font-extrabold">
        {formatMessage({ id: "score.soon" })}
      </p>
    );
  return (
    <div aria-live="polite" className="flex items-end gap-3 px-1 pt-2 pb-1.5">
      <p className="text-[5.5rem] leading-[0.78] font-extrabold tracking-tighter text-highlight tabular-nums md:text-primary">
        {value}
      </p>
      <p className="max-w-40 text-base leading-tight font-semibold">
        {caption}
      </p>
    </div>
  );
}
