import { BanIcon, RotateCcwIcon } from "lucide-react";

import { AppShellHeaderTitle } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { PageLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Modal } from "@/components/ui/modal";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { AccessCard } from "./components/AccessCard";
import { AccessForm } from "./components/AccessForm";
import { ReadingSwitch } from "./components/ReadingSwitch";
import { RobotsCard } from "./components/RobotsCard";
import { StateCard } from "./components/StateCard";
import { StepForm } from "./components/StepForm";
import { TermsCard } from "./components/TermsCard";
import { TermsForm } from "./components/TermsForm";
import { TrialCard } from "./components/TrialCard";
import { useSourcePage } from "./useSourcePage";

/** UC-119 R6 à R11 : les réponses du contrôle d'un site, son essai, puis sa lecture. */
export function SourceControlView() {
  const { formatMessage } = useI18n();
  const page = useSourcePage();
  const { source } = page;

  if (page.isMissing)
    return (
      <p role="alert" className="surface p-3 text-sm">
        {formatMessage({ id: "admin.errors.JOB_SOURCE_NOT_FOUND" })}
      </p>
    );
  if (page.isError)
    return <QueryError error={page.error} onRetry={page.retry} />;
  if (!source)
    return <PageLoader label={formatMessage({ id: "admin.loading.source" })} />;

  return (
    <section className="mx-auto w-full max-w-2xl flex-1">
      <AppShellHeaderTitle>{source.name}</AppShellHeaderTitle>
      <Busy busy={page.isRefetching} className="flex flex-col gap-3">
        <StateCard page={page} source={source} />
        <AccessCard page={page} source={source} />
        <RobotsCard page={page} source={source} />
        <TermsCard page={page} source={source} />
        {!page.isDiscarded && !page.isRefused && (
          <>
            <TrialCard source={source} />
            <ReadingSwitch page={page} source={source} />
          </>
        )}
        {!page.isRefused && (
          <Button
            size="lg"
            variant="outline"
            onClick={() => page.open(page.isDiscarded ? "reopen" : "discard")}
          >
            {page.isDiscarded ? (
              <RotateCcwIcon aria-hidden="true" />
            ) : (
              <BanIcon aria-hidden="true" />
            )}
            {formatMessage({
              id: page.isDiscarded
                ? "admin.source.reopen"
                : "admin.source.discard",
            })}
          </Button>
        )}
      </Busy>

      {page.form && (
        <Modal
          open
          onClose={page.close}
          title={formatMessage({ id: `admin.source.form.${page.form}` })}
        >
          {page.form === "access" ? (
            <AccessForm source={source} onSaved={page.close} />
          ) : page.form === "terms" ? (
            <TermsForm source={source} onSaved={page.close} />
          ) : (
            <StepForm
              sourceId={source.id}
              step={page.form}
              onSaved={page.close}
            />
          )}
        </Modal>
      )}
    </section>
  );
}
