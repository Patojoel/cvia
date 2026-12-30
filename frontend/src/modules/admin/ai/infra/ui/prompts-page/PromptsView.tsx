import { FileCodeIcon, PlayIcon } from "lucide-react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Pill } from "@/components/ui/pill";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { WriteError } from "../../../../components/WriteError";
import { isPrompt, type PromptFamily } from "../../../models/PromptFamily";
import { usePromptsPage, type PromptsPageBehavior } from "./usePromptsPage";

/** A08 : la version utilisée de chaque consigne ; aucun texte ne s'écrit ici (R2). */
export function PromptsView() {
  const { formatMessage } = useI18n();
  const page = usePromptsPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <p className="px-1 text-sm text-muted-foreground">
        {formatMessage({ id: "admin.prompts.intro" })}
      </p>
      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.prompts" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : page.isEmpty ? (
        <div className="flex flex-col items-center gap-2 p-4 text-center">
          <FileCodeIcon
            aria-hidden="true"
            className="size-10 text-muted-foreground"
          />
          <p>{formatMessage({ id: "admin.prompts.empty" })}</p>
        </div>
      ) : (
        <>
          {page.families.map((family) => (
            <Family key={family.prompt} family={family} page={page} />
          ))}
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.prompts.rule" })}
          </p>
        </>
      )}
    </section>
  );
}

function Family({
  family,
  page,
}: {
  family: PromptFamily;
  page: PromptsPageBehavior;
}) {
  const { formatMessage } = useI18n();
  const { prompt, versions, activeVersion } = family;
  const name = page.text.prompt(prompt);

  return (
    <section className="flex flex-col gap-2">
      <div className="px-1">
        <h2 className="text-base font-semibold">{name}</h2>
        {isPrompt(prompt) && (
          <p className="text-xs text-muted-foreground">
            {formatMessage({ id: `admin.prompt.${prompt}.help` })}
          </p>
        )}
      </div>
      <ul className="surface">
        {versions.map((version) => {
          const label = page.text.versionNumber(version.name);
          return (
            <li
              key={version.name}
              className="flex min-h-16 items-center gap-3 px-3 py-2 not-last:border-b"
            >
              <span className="flex min-w-0 flex-1 flex-col gap-0.5">
                <span className="text-sm font-medium">{label}</span>
                <span className="text-xs text-muted-foreground">
                  {version.calls === 0
                    ? formatMessage({ id: "admin.prompts.unused" })
                    : page.text.usage(version)}
                </span>
              </span>
              {version.name === activeVersion ? (
                <Pill tone="success">
                  {formatMessage({ id: "admin.prompts.active" })}
                </Pill>
              ) : (
                <Button
                  variant="outline"
                  disabled={page.isLocked}
                  aria-label={formatMessage({
                    id: "admin.prompts.activateNamed",
                    values: { prompt: name, version: label },
                  })}
                  pendingLabel={
                    page.pendingVersion === version.name &&
                    formatMessage({ id: "admin.loading.save" })
                  }
                  onClick={() => page.activate(family, version.name)}
                >
                  <PlayIcon aria-hidden="true" />
                  {formatMessage({ id: "admin.prompts.activate" })}
                </Button>
              )}
            </li>
          );
        })}
      </ul>
      {versions.length === 1 && (
        <p className="px-1 text-xs text-muted-foreground">
          {formatMessage({ id: "admin.prompts.single" })}
        </p>
      )}
      <WriteError error={page.errorOf(family)} onRetry={page.retryOf(family)} />
    </section>
  );
}
