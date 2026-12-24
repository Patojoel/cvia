import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

/** Une date en bloc, comme une page de calendrier : le jour en grand, le mois dessous. */
export function DateBlock({
  date,
  className,
}: {
  date: Date;
  className?: string;
}) {
  const { formatDate } = useI18n();
  return (
    <time
      dateTime={date.toISOString()}
      className={cn(
        "flex h-17 w-16 shrink-0 flex-col items-center justify-center rounded-2xl text-[0.8125rem] leading-tight font-semibold",
        className,
      )}
    >
      <span className="text-[1.75rem] leading-none font-extrabold tabular-nums">
        {formatDate(date, { day: "numeric" })}
      </span>
      {formatDate(date, { month: "short" })}
    </time>
  );
}
