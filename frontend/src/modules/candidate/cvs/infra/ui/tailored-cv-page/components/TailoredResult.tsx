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
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Tile, TileGrid } from "@/components/ui/tile-grid";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { ChangeCount } from "../../../../models/Tailoring";
import type { TailoredCvPageBehavior } from "../useTailoredCvPage";
import { TailoredCvPaper } from "./TailoredCvPaper";

/** Mobile : le score en grand et la feuille, sur le bleu de l'en-tête. */
export function ResultHero({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <AppShellHero className="relative h-72 overflow-hidden pb-4 md:hidden">
      <div className="flex w-[46%] flex-1 flex-col justify-between">
        <h2 className="text-2xl leading-[1.12]">
          {formatMessage({
            id: page.isGoodFit
              ? "tailoring.result.good"
              : "tailoring.result.fair",
          })}
        </h2>
        <Score page={page} />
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
  const { formatMessage } = useI18n();
  return (
    <section className="flex flex-col gap-5 rounded-3xl bg-header p-5 text-header-foreground max-md:hidden">
      <h2 className="text-xl leading-tight">
        {formatMessage({
          id: page.isGoodFit
            ? "tailoring.result.good"
            : "tailoring.result.fair",
        })}
      </h2>
      <Score page={page} />
    </section>
  );
}

function Score({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <div className="flex flex-col gap-3">
      <p className="text-[6rem] leading-[0.78] font-extrabold tracking-tighter text-highlight tabular-nums">
        {page.scoreAfter ?? 0}
      </p>
      <p className="text-[0.9375rem] font-medium">
        {page.gain > 0
          ? formatMessage({
              id: "tailoring.result.score",
              values: { before: page.scoreBefore ?? 0 },
            })
          : formatMessage({ id: "tailoring.result.scoreSame" })}
      </p>
    </div>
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

/** Ce que l'offre demande et que le CV ne dit pas. */
export function MissingCard({ missing }: { missing: readonly string[] }) {
  const { formatMessage, locale } = useI18n();
  if (missing.length === 0) return null;
  const list = new Intl.ListFormat(locale, { type: "conjunction" }).format(
    missing,
  );
  return (
    <section className="surface p-3.5 text-sm leading-normal">
      <h2 className="text-[0.9375rem] leading-snug">
        {formatMessage({ id: "tailoring.missing.title", values: { list } })}
      </h2>
      <p>{formatMessage({ id: "tailoring.missing.text" })}</p>
    </section>
  );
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
      <Tile
        icon={MailIcon}
        tone="orange"
        label={formatMessage({ id: "cvs.tailored.letter" })}
        render={<Link to={page.letterHref} />}
      />
      <Tile
        icon={SquarePenIcon}
        tone="green"
        label={formatMessage({ id: "cvs.tailored.edit" })}
        render={<Link to={page.editHref} />}
      />
      <Tile
        icon={HistoryIcon}
        tone="purple"
        label={formatMessage({ id: "cvs.tailored.versions" })}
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
