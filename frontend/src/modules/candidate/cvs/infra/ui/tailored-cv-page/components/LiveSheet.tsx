import { useEffect, useRef, type ReactNode } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import {
  groupOf,
  REVEAL_BEATS,
  type TailoringChange,
  type TailoringSection,
} from "../../../../models/Tailoring";
import type { LiveTailoringBehavior } from "../useLiveTailoring";

/** Pendant l'écriture, la partie du CV en cours de travail. */
const WRITING_BEATS = { profile: 0, experiences: 1, skills: 2, review: -1 };

/**
 * Le CV pendant l'adaptation : le texte d'origine, puis l'ancien barré et le
 * nouveau surligné, partie par partie. La feuille suit la partie en cours.
 */
export function LiveSheet({ live }: { live: LiveTailoringBehavior }) {
  const { formatMessage } = useI18n();
  const frame = useRef<HTMLDivElement>(null);
  const { beat, changes, original } = live;
  const focus =
    live.phase === "writing" ? WRITING_BEATS[live.stage] : Math.min(beat, 2);

  useEffect(() => {
    const box = frame.current;
    const part = box?.querySelector<HTMLElement>(`[data-beat="${focus}"]`);
    if (!box || !part) return;
    box.scrollTo?.({
      top: part.offsetTop - box.offsetTop - 16,
      behavior: "smooth",
    });
  }, [focus]);

  const cv = live.document ?? original;
  const changeOf = (section: TailoringSection) =>
    changes.find((change) => change.section === section);
  const isShown = (section: TailoringSection) =>
    beat >= REVEAL_BEATS[groupOf(section)];
  const mark = (section: TailoringSection) =>
    beat === REVEAL_BEATS[groupOf(section)] ? "now" : "past";

  const text = (
    section: TailoringSection,
    before: string,
    after: string,
  ): ReactNode => {
    const change = changeOf(section);
    if (!change || !isShown(section)) return before;
    return <Rewritten before={[before]} after={after} state={mark(section)} />;
  };

  return (
    <div
      ref={frame}
      role="img"
      aria-label={formatMessage({ id: "tailoring.live.sheet" })}
      className="relative h-[min(30rem,54dvh)] overflow-hidden rounded-2xl bg-card p-5 text-sm leading-relaxed text-card-foreground"
    >
      {!cv || !original ? (
        <BlankSheet />
      ) : (
        <div className="flex flex-col gap-3">
          <Part beat={0} focus={focus} isWriting={live.phase === "writing"}>
            <p className="text-xl leading-tight font-bold">
              {cv.identity.fullName}
            </p>
            <p className="font-semibold">
              {text(
                "headline",
                original.identity.headline,
                cv.identity.headline,
              )}
            </p>
            <span className="my-2.5 block h-0.5 bg-primary" />
            <p>{text("summary", original.summary, cv.summary)}</p>
          </Part>

          <Part beat={1} focus={focus} isWriting={live.phase === "writing"}>
            {cv.experiences.map((job, index) => (
              <div key={index} className="mb-2.5 last:mb-0">
                <p className="font-bold">
                  {[job.company, job.city].filter(Boolean).join(", ") ||
                    job.title}
                </p>
                {isShown("mission")
                  ? job.missions.map((mission) => {
                      const change = missionChange(changes, index, mission);
                      return (
                        <p key={mission}>
                          {change ? (
                            <Rewritten
                              before={change.before}
                              after={mission}
                              state={mark("mission")}
                            />
                          ) : (
                            mission
                          )}
                        </p>
                      );
                    })
                  : (original.experiences[index]?.missions ?? []).map(
                      (mission) => <p key={mission}>{mission}</p>,
                    )}
              </div>
            ))}
          </Part>

          <Part beat={2} focus={focus} isWriting={live.phase === "writing"}>
            <p className="font-bold">
              {formatMessage({ id: "tailoring.group.skills" })}
            </p>
            <p>
              {text("skills", original.skills.join(", "), cv.skills.join(", "))}
            </p>
          </Part>
        </div>
      )}
    </div>
  );
}

const missionChange = (
  changes: readonly TailoringChange[],
  job: number,
  mission: string,
) =>
  changes.find(
    (change) =>
      change.section === "mission" &&
      change.entry === job &&
      change.after.includes(mission),
  );

function Part({
  beat,
  focus,
  isWriting,
  children,
}: {
  beat: number;
  focus: number;
  isWriting: boolean;
  children: ReactNode;
}) {
  return (
    <div
      data-beat={beat}
      className={cn(
        "transition-opacity duration-500 motion-reduce:transition-none",
        isWriting && focus >= 0 && focus !== beat && "opacity-40",
        isWriting &&
          focus === beat &&
          "animate-pulse motion-reduce:animate-none",
      )}
    >
      {children}
    </div>
  );
}

/** L'ancien texte barré et le nouveau surligné ; ensuite, seulement le nouveau. */
function Rewritten({
  before,
  after,
  state,
}: {
  before: readonly string[];
  after: string;
  state: "now" | "past";
}) {
  return (
    <>
      {state === "now" &&
        before.filter(Boolean).map((text) => (
          <span key={text} className="mr-1 text-muted-foreground line-through">
            {text}
          </span>
        ))}
      <span
        className={cn(
          "rounded-sm box-decoration-clone px-1 transition-colors duration-500",
          state === "now"
            ? "animate-in bg-highlight text-highlight-foreground fade-in motion-reduce:animate-none"
            : "bg-highlight/25",
        )}
      >
        {after}
      </span>
    </>
  );
}

function BlankSheet() {
  return (
    <div className="flex animate-pulse flex-col gap-3 motion-reduce:animate-none">
      {[
        "w-1/2 h-5",
        "w-1/3",
        "w-full",
        "w-11/12",
        "w-2/3",
        "w-full",
        "w-4/5",
      ].map((width, index) => (
        <span
          key={index}
          className={cn("block h-3 rounded-full bg-muted", width)}
        />
      ))}
    </div>
  );
}
