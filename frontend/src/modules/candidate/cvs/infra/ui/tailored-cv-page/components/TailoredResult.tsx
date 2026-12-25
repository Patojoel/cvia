import {
  CopyIcon,
  EllipsisIcon,
  FileTextIcon,
  FileTypeIcon,
  HistoryIcon,
  MailIcon,
  PencilLineIcon,
  SquarePenIcon,
  Trash2Icon,
} from "lucide-react";
import { Link } from "react-router-dom";

import { AppShellHero } from "@/components/app-shell";
import { buttonVariants } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ChangeCount } from "../../../../models/Tailoring";
import { ScoreNotice } from "../../score/components/ScoreNotice";
import { ScoreRows } from "../../score/components/ScoreRows";
import type { TailoredCvPageBehavior } from "../useTailoredCvPage";
import { TailoredCvPaper } from "./TailoredCvPaper";

/** Mobile : le score en grand et la feuille, sur le bleu de l'en-tête. */
export function ResultHero({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const headline = useHeadline(page);
  return (
    <AppShellHero className="relative h-72 overflow-hidden pb-4 md:hidden">
      <div className="flex w-[46%] flex-1 flex-col justify-between">
        <h2 className="text-2xl leading-[1.12]">{headline}</h2>
        {page.hasOffer && <Score page={page} />}
      </div>
      <button
        type="button"
        aria-label={formatMessage({ id: "cvs.tailored.enlarge" })}
        onClick={() => page.preview.setOpen(true)}
        className="absolute top-9 left-[53%] w-52 rotate-[5deg] overflow-hidden rounded-xl outline-none focus-visible:ring-4 focus-visible:ring-highlight"
      >
        <TailoredCvPaper page={page} />
      </button>
    </AppShellHero>
  );
}

/** Ordinateur : la même chose, dans la colonne de droite. */
export function ResultCard({ page }: { page: TailoredCvPageBehavior }) {
  const headline = useHeadline(page);
  return (
    <section className="flex flex-col gap-5 rounded-3xl bg-header p-5 text-header-foreground max-md:hidden">
      <h2 className="text-xl leading-tight">{headline}</h2>
      {page.hasOffer && <Score page={page} />}
    </section>
  );
}

/** La comparaison à l'offre ; sans offre, la langue de la traduction. */
function useHeadline(page: TailoredCvPageBehavior) {
  const { formatMessage } = useI18n();
  if (!page.hasOffer)
    return formatMessage({ id: `cvs.translation.ready.${page.language}` });
  return formatMessage({
    id: page.isGoodFit ? "tailoring.result.good" : "tailoring.result.fair",
  });
}

function Score({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const { value, phase } = page.score;
  if (value === null)
    return (
      <p className="text-3xl leading-tight font-extrabold">
        {formatMessage({
          id: phase === "computing" ? "score.computingShort" : "score.soon",
        })}
      </p>
    );
  return (
    <div aria-live="polite" className="flex flex-col gap-3">
      <p className="text-[6rem] leading-[0.78] font-extrabold tracking-tighter text-highlight tabular-nums">
        {value}
      </p>
      <p className="text-[0.9375rem] font-medium">
        {page.hasGained
          ? formatMessage({
              id: "tailoring.result.score",
              values: { before: page.scoreBefore ?? 0 },
            })
          : formatMessage({ id: "tailoring.result.scoreSame" })}
      </p>
    </div>
  );
}

/** UC-094 : le calcul en cours ou en échec, ce qui a monté, ce qui bloque encore. */
export function ScoreCards({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const { score, gains, blockers, questionsHref } = page;
  if (!page.hasOffer) return null;
  return (
    <>
      <ScoreNotice
        phase={score.phase}
        value={score.value}
        subject="cv"
        retry={score.retry}
        isRetrying={score.isRetrying}
      />
      {gains.length > 0 && (
        <section className="surface px-3 pt-3 pb-1">
          <h2 className="text-base">{formatMessage({ id: "score.gains" })}</h2>
          <ScoreRows rows={gains} />
        </section>
      )}
      {blockers.length > 0 && (
        <section className="surface flex flex-col gap-2 p-3">
          <h2 className="text-base">
            {formatMessage({ id: "score.blockers" })}
          </h2>
          <ScoreRows rows={blockers} isBlocker />
          <p className="text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "score.blockersPromise" })}
          </p>
          {questionsHref && (
            <Link
              to={questionsHref}
              className={buttonVariants({
                variant: "outline",
                className: "min-h-11",
              })}
            >
              <PencilLineIcon aria-hidden="true" />
              {formatMessage({ id: "score.alreadyDid" })}
            </Link>
          )}
        </section>
      )}
    </>
  );
}

/** UC-069 R10 : les changements par partie, chacun mène à son avant et après. */
export function ChangeList({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const { counts, total, hrefOf } = page.changes;
  if (total === 0) return null;
  return (
    <section className="flex flex-col gap-2">
      <h2 className="px-0.5 text-lg">
        {formatMessage({
          id: "tailoring.result.changes",
          values: { count: total },
        })}
      </h2>
      <ul className="surface divide-y px-3.5">
        {counts.map((count) => (
          <li key={count.group}>
            <Link
              to={hrefOf(count.group)}
              className="flex min-h-14 items-center gap-3 rounded-lg py-2 outline-none focus-visible:ring-3 focus-visible:ring-ring"
            >
              <span className="flex min-w-0 flex-1 flex-col text-sm text-muted-foreground">
                <span className="text-base leading-tight font-semibold text-foreground">
                  {formatMessage({ id: `tailoring.group.${count.group}` })}
                </span>
                <CountHint count={count} />
              </span>
              <span className="text-xl font-bold text-primary tabular-nums">
                {count.total}
              </span>
            </Link>
          </li>
        ))}
      </ul>
    </section>
  );
}

function CountHint({ count }: { count: ChangeCount }) {
  const { formatMessage } = useI18n();
  if (count.group !== "experience")
    return formatMessage({ id: `tailoring.group.${count.group}Hint` });
  const values = { count: count.total - count.added, added: count.added };
  return formatMessage({
    id:
      count.added > 0
        ? "tailoring.group.rewrittenAdded"
        : "tailoring.group.rewritten",
    values,
  });
}

export function ResultActions({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const busy = page.pending !== null;
  return (
    <TileGrid>
      <Tile
        pendingLabel={
          page.pending === "pdf" && formatMessage({ id: "loading.pdf" })
        }
        icon={FileTextIcon}
        tone="red"
        label={formatMessage({ id: "tailoring.result.pdf" })}
        detail={formatMessage({ id: "tailoring.result.pdfHint" })}
        onClick={page.downloadPdf}
        disabled={busy}
      />
      <Tile
        pendingLabel={
          page.pending === "docx" && formatMessage({ id: "loading.word" })
        }
        icon={FileTypeIcon}
        tone="blue"
        label={formatMessage({ id: "tailoring.result.word" })}
        detail={formatMessage({ id: "tailoring.result.wordHint" })}
        onClick={page.downloadWord}
        disabled={busy}
      />
      {page.hasOffer && (
        <Tile
          icon={MailIcon}
          tone="orange"
          label={formatMessage({ id: "cvs.tailored.letter" })}
          detail={formatMessage({ id: "tailoring.result.letterHint" })}
          render={<Link to={page.letterHref} />}
        />
      )}
      <Tile
        icon={SquarePenIcon}
        tone="green"
        label={formatMessage({ id: "cvs.tailored.edit" })}
        detail={formatMessage({ id: "common.free" })}
        render={<Link to={page.editHref} />}
      />
      <Tile
        icon={HistoryIcon}
        tone="purple"
        label={formatMessage({ id: "cvs.tailored.versions" })}
        detail={formatMessage({ id: "tailoring.result.versionsHint" })}
        onClick={page.versions.open}
        disabled={busy}
      />
      <DropdownMenu>
        <DropdownMenuTrigger
          disabled={busy}
          render={
            <Tile
              pendingLabel={
                page.pending === "duplicate" &&
                formatMessage({ id: "loading.duplicate" })
              }
              icon={EllipsisIcon}
              tone="teal"
              label={formatMessage({ id: "tailoring.result.more" })}
              detail={formatMessage({ id: "tailoring.result.moreHint" })}
            />
          }
        />
        <DropdownMenuContent side="top" sideOffset={8}>
          <DropdownMenuItem onClick={page.rename.open}>
            <PencilLineIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.rename" })}
          </DropdownMenuItem>
          <DropdownMenuItem onClick={page.duplicate}>
            <CopyIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.duplicate" })}
          </DropdownMenuItem>
          <DropdownMenuItem onClick={page.remove.open}>
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.delete" })}
          </DropdownMenuItem>
        </DropdownMenuContent>
      </DropdownMenu>
    </TileGrid>
  );
}
