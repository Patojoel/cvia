import { CircleStopIcon, Volume2Icon } from "lucide-react";
import { useEffect, useRef, type ReactNode } from "react";

import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useReadAloud } from "@/shared/hooks/useReadAloud";
import { cn } from "@/shared/lib/utils";

/**
 * Une question : son titre, une aide courte et un bouton qui la lit à voix
 * haute. À chaque nouvelle question (`key`), elle glisse dans le sens de la
 * marche et le titre prend le focus.
 */
export function QuestionFrame({
  title,
  hint,
  isBack = false,
  isFirst,
  before,
  children,
}: {
  title: string;
  hint: string;
  /** On revient en arrière : la question arrive par la gauche. */
  isBack?: boolean;
  /** À l'ouverture de la page, le focus reste où il est. */
  isFirst: boolean;
  /** Au-dessus du titre (ex. la coche dessinée). */
  before?: ReactNode;
  children: ReactNode;
}) {
  const { formatMessage, locale } = useI18n();
  const voice = useReadAloud(locale);
  const heading = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    if (isFirst) return;
    window.scrollTo({ top: 0 });
    heading.current?.focus({ preventScroll: true });
  }, [isFirst]);

  return (
    <div
      className={cn(
        "flex flex-col gap-3 pb-3",
        !isFirst &&
          "animate-in duration-300 fade-in motion-reduce:animate-none",
        !isFirst &&
          (isBack ? "slide-in-from-left-10" : "slide-in-from-right-10"),
      )}
    >
      {before}
      <div className="flex items-start gap-2">
        <div className="flex min-w-0 flex-1 flex-col gap-1">
          <h2
            ref={heading}
            tabIndex={-1}
            className="text-[1.375rem] leading-tight text-balance outline-none"
          >
            {title}
          </h2>
          <p className="text-[0.9375rem] text-muted-foreground">{hint}</p>
        </div>
        {voice.isSupported && (
          <Button
            type="button"
            size="icon"
            variant="secondary"
            aria-label={formatMessage({
              id: voice.isReading ? "firstCv.stopReading" : "firstCv.readAloud",
            })}
            onClick={() =>
              voice.isReading ? voice.stop() : voice.read(`${title} ${hint}`)
            }
          >
            {voice.isReading ? (
              <CircleStopIcon aria-hidden="true" />
            ) : (
              <Volume2Icon aria-hidden="true" />
            )}
          </Button>
        )}
      </div>
      {children}
    </div>
  );
}
