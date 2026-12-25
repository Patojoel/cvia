import { ScrollTextIcon } from "lucide-react";

import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { ListGroup } from "@/components/ui/list-group";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { AUDIT_ACTIONS } from "../../../models/AuditEntry";
import { AuditRow } from "../components/AuditRow";
import { useJournalPage } from "./useJournalPage";

/** A10 : le journal des actions d'administration, en lecture seule. */
export function JournalView() {
  const { formatMessage, formatDate } = useI18n();
  const page = useJournalPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      <Field>
        <FieldLabel htmlFor="journal-action">
          {formatMessage({ id: "admin.journal.filter" })}
        </FieldLabel>
        <NativeSelect
          id="journal-action"
          value={page.action ?? ""}
          onChange={(event) => page.filter(event.target.value)}
        >
          <NativeSelectOption value="">
            {formatMessage({ id: "admin.journal.all" })}
          </NativeSelectOption>
          {AUDIT_ACTIONS.map((action) => (
            <NativeSelectOption key={action} value={action}>
              {formatMessage({ id: `admin.action.${action}` })}
            </NativeSelectOption>
          ))}
        </NativeSelect>
      </Field>

      {page.isInitialLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.journal" })} />
      ) : page.isError ? (
        <QueryError error={page.error} onRetry={page.retry} />
      ) : page.isEmpty ? (
        <div className="flex flex-col items-center gap-2 p-4 text-center">
          <ScrollTextIcon
            aria-hidden="true"
            className="size-10 text-muted-foreground"
          />
          <p>
            {formatMessage({
              id: page.action
                ? "admin.journal.emptyFiltered"
                : "admin.journal.empty",
            })}
          </p>
          {page.action && (
            <Button variant="outline" onClick={() => page.filter("")}>
              {formatMessage({ id: "admin.journal.showAll" })}
            </Button>
          )}
        </div>
      ) : (
        <Busy busy={page.isRefetching} className="flex flex-col gap-3">
          {page.days.map((day) => (
            <ListGroup
              key={day.day}
              title={formatDate(day.day, { dateStyle: "long" })}
            >
              {day.entries.map((entry) => (
                <AuditRow key={entry.id} entry={entry} myId={page.myId} />
              ))}
            </ListGroup>
          ))}
          {page.hasMore && (
            <Button
              variant="outline"
              pendingLabel={
                page.isLoadingMore &&
                formatMessage({ id: "admin.loading.journal" })
              }
              onClick={page.loadMore}
            >
              {formatMessage({ id: "admin.journal.more" })}
            </Button>
          )}
          <p className="px-1 text-[0.8125rem] text-muted-foreground">
            {formatMessage({ id: "admin.journal.rule" })}
          </p>
        </Busy>
      )}
    </section>
  );
}
