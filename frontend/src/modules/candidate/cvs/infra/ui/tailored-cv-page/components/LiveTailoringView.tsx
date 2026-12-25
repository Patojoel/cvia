import { Link } from "react-router-dom";

import { Mascot, type MascotMood } from "@/components/mascot";
import { AppShellActionBar, AppShellHeaderTitle } from "@/components/app-shell";
import { Button, buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { TAILORING_STAGES } from "../../../../models/Tailoring";
import type { LiveTailoringBehavior } from "../useLiveTailoring";
import { LiveSheet } from "./LiveSheet";

const REVEAL_TITLES = [
  "tailoring.live.reveal.0",
  "tailoring.live.reveal.1",
  "tailoring.live.reveal.2",
] as const;

/** Elle écrit, relit, puis se réjouit : son attitude suit la vraie étape. */
const moodOf = (live: LiveTailoringBehavior): MascotMood =>
  live.phase === "done"
    ? "yes"
    : live.phase === "writing" && live.stage === "review"
      ? "read"
      : "write";

/** UC-069 R9 : l'écran bleu où le CV s'écrit, qu'on peut quitter à tout moment. */
export function LiveTailoringView({
  live,
  title,
  leaveHref,
}: {
  live: LiveTailoringBehavior;
  title: string;
  leaveHref: string;
}) {
  const { formatMessage } = useI18n();
  const headline =
    live.phase === "writing"
      ? formatMessage({ id: `tailoring.live.stage.${live.stage}` })
      : live.phase === "done"
        ? formatMessage({ id: "tailoring.live.done" })
        : formatMessage({
            id: REVEAL_TITLES[live.beat] ?? REVEAL_TITLES[0],
          });

  return (
    <section className="-mx-3 -mt-9 flex flex-1 flex-col gap-4 bg-header px-4 pt-11 text-header-foreground md:mx-auto md:my-0 md:w-full md:max-w-2xl md:flex-none md:rounded-3xl md:p-6">
      <AppShellHeaderTitle>{title}</AppShellHeaderTitle>
      <div className="flex items-end gap-2">
        <h2
          aria-live="polite"
          className="flex min-h-[2.2em] min-w-0 flex-1 items-end text-[1.75rem] leading-[1.1] font-extrabold text-balance"
        >
          {headline}
        </h2>
        <Mascot mood={moodOf(live)} className="-mb-4 w-24" />
      </div>
      <LiveSheet live={live} />

      <ol
        aria-label={formatMessage({ id: "tailoring.live.steps" })}
        className="grid auto-cols-fr grid-flow-col gap-1.5"
      >
        {TAILORING_STAGES.map((stage, index) => {
          const isCurrent = index === live.doneSteps;
          return (
            <li
              key={stage}
              aria-current={isCurrent ? "step" : undefined}
              className={cn(
                "flex flex-col gap-1.5 text-[0.8125rem]",
                isCurrent && "font-bold",
              )}
            >
              <span
                className={cn(
                  "h-2 rounded-full transition-colors duration-300",
                  index < live.doneSteps
                    ? "bg-header-foreground"
                    : isCurrent
                      ? "bg-highlight"
                      : "bg-header-muted",
                )}
              />
              {formatMessage({ id: `tailoring.live.step.${stage}` })}
            </li>
          );
        })}
      </ol>
      <p className="text-sm">
        {live.phase === "writing"
          ? formatMessage({ id: "tailoring.live.hint" })
          : formatMessage({
              id: "tailoring.live.count",
              values: { count: live.changes.length },
            })}
      </p>

      <AppShellActionBar className="-mx-4 border-0 bg-header px-4 md:static md:mx-0 md:mb-0 md:block md:p-0">
        <div className="flex gap-2.5">
          {live.phase === "writing" ? (
            <Link
              to={leaveHref}
              className={buttonVariants({
                variant: "ghost",
                size: "lg",
                className:
                  "flex-1 border-2 border-header-foreground hover:bg-header-muted hover:text-header-foreground",
              })}
            >
              {formatMessage({ id: "tailoring.live.leave" })}
            </Link>
          ) : (
            <>
              {live.phase === "done" && (
                <Button
                  variant="ghost"
                  size="lg"
                  className="flex-1 border-2 border-header-foreground hover:bg-header-muted hover:text-header-foreground"
                  onClick={live.replay}
                >
                  {formatMessage({ id: "tailoring.live.replay" })}
                </Button>
              )}
              <Button
                size="lg"
                className="flex-1 bg-highlight text-highlight-foreground hover:bg-highlight/85"
                onClick={live.close}
              >
                {formatMessage({ id: "tailoring.live.see" })}
              </Button>
            </>
          )}
        </div>
      </AppShellActionBar>
    </section>
  );
}
