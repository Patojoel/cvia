import { CheckIcon } from "lucide-react";
import { useRef } from "react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import {
  ImportFileIllustration,
  PaperCvPhotoIllustration,
} from "@/components/illustrations";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { buttonVariants } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { GiftCard } from "@/modules/candidate/credits/infra/ui/components/GiftCard";
import { TopUpAction } from "@/modules/candidate/credits/infra/ui/top-up/TopUpAction";
import { WaitingCreditsCard } from "@/modules/candidate/credits/infra/ui/waiting-credits/WaitingCreditsView";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { IMPORT_STAGES } from "../../../models/firstCvFlow";
import { FirstCvScreen } from "../first-cv/components/FirstCvScreen";
import { OptionCard } from "../first-cv/components/OptionCard";
import { StepActions } from "../first-cv/components/StepActions";
import { useImportPage, type ImportPageBehavior } from "./useImportPage";

/** UC-034 : montrer son ancien CV, en photo ou en fichier ; 3 crédits rendus si la lecture échoue. */
export function ImportPageView() {
  const { formatMessage } = useI18n();
  const page = useImportPage();
  const camera = useRef<HTMLInputElement>(null);
  const files = useRef<HTMLInputElement>(null);
  // La photo d'abord : beaucoup de CV n'existent que sur papier.
  const sources = [
    {
      key: "photo",
      input: camera,
      accept: page.photoAccept,
      capture: "environment",
      Illustration: PaperCvPhotoIllustration,
      title: formatMessage({ id: "cvs.import.takePhoto" }),
      hint: formatMessage({ id: "cvs.import.photoHint" }),
    },
    {
      key: "file",
      input: files,
      accept: page.fileAccept,
      capture: undefined,
      Illustration: ImportFileIllustration,
      title: formatMessage({ id: "cvs.import.choose" }),
      hint: formatMessage({ id: "cvs.import.fileHint" }),
    },
  ] as const;

  return (
    <FirstCvScreen
      title={formatMessage({ id: "firstCv.importTitle" })}
      rail={{ stages: IMPORT_STAGES, current: 0 }}
      actions={
        <StepActions
          label={formatMessage({ id: "cvs.import.start" })}
          cost={page.cost}
          missing={
            page.file ? null : formatMessage({ id: "cvs.import.missing" })
          }
          isBlocked={!page.canStart}
          pending={page.pending}
          pendingLabel={formatMessage({ id: "loading.importCv" })}
          onContinue={page.start}
        />
      }
    >
      <div className="flex flex-col gap-1">
        <h2 className="text-[1.375rem] leading-tight">
          {formatMessage({ id: "cvs.import.title" })}
        </h2>
        <p className="text-[0.9375rem] text-muted-foreground">
          {formatMessage({ id: "cvs.import.body" })}
        </p>
      </div>

      <div className="grid gap-3 md:grid-cols-2">
        {sources.map(({ key, input, accept, capture, ...card }) => (
          <div key={key}>
            <input
              ref={input}
              type="file"
              className="sr-only"
              tabIndex={-1}
              accept={accept}
              capture={capture}
              aria-label={card.title}
              onChange={(event) => {
                page.choose(event.target.files?.[0] ?? null);
                event.target.value = "";
              }}
            />
            <OptionCard {...card} onClick={() => input.current?.click()} />
          </div>
        ))}
      </div>

      {page.file && (
        <div className="surface flex items-center gap-3 p-3" role="status">
          {!page.problem && (
            <CheckIcon
              className="size-6 shrink-0 text-success"
              aria-hidden="true"
            />
          )}
          <div className="min-w-0">
            <p className="truncate text-sm font-medium">{page.file.name}</p>
            <p
              className={
                page.problem
                  ? "text-sm text-destructive"
                  : "text-sm text-muted-foreground"
              }
            >
              {page.problem
                ? formatMessage({ id: `cvs.import.problems.${page.problem}` })
                : formatMessage({
                    id: "cvs.import.ready",
                    values: { size: page.fileSize },
                  })}
            </p>
          </div>
        </div>
      )}

      {page.isGift ? (
        <GiftCard
          title={formatMessage({ id: "cvs.import.gift.title" })}
          body={formatMessage({
            id: "cvs.import.gift.body",
            values: { cost: page.cost, left: page.offeredAfter ?? 0 },
          })}
        />
      ) : (
        <p className="px-1 text-sm text-muted-foreground">
          {page.price}. {formatMessage({ id: "cvs.import.refund" })}
          {page.balance !== undefined && (
            <>
              {" "}
              {formatMessage({
                id: "cvs.balance",
                values: { count: page.balance },
              })}
              .
            </>
          )}
        </p>
      )}
      <Shortage page={page} />
      <ActionError message={page.errorMessage} onRetry={page.retryAction} />
    </FirstCvScreen>
  );
}

/** Le solde ne paie pas la lecture : recevoir ses crédits offerts, recharger, ou créer son CV gratuitement. */
function Shortage({ page }: { page: ImportPageBehavior }) {
  const { formatMessage } = useI18n();
  if (page.canAfford || page.balance === undefined) return null;

  const guided = (
    <Link
      to={candidatePaths.cvGuided}
      className={buttonVariants({ variant: "secondary" })}
    >
      {formatMessage({ id: "cvs.tailor.guidedCta" })}
    </Link>
  );
  if (page.isWaitingForNumber)
    return (
      <>
        <WaitingCreditsCard
          waiting={page.waiting}
          note={formatMessage({ id: "firstCv.freeNote" })}
        />
        {guided}
      </>
    );

  return (
    <>
      <WaitingCreditsCard waiting={page.waiting} />
      <Alert>
        <AlertDescription className="flex flex-col gap-3">
          {formatMessage({
            id: "cvs.import.notEnough",
            values: { cost: page.cost, balance: page.balance },
          })}
          <TopUpAction variant="outline" size="default" />
          {guided}
        </AlertDescription>
      </Alert>
    </>
  );
}
