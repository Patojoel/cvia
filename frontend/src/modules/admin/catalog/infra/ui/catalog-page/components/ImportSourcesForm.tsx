import { FileSpreadsheetIcon, GlobeIcon } from "lucide-react";
import { useRef } from "react";

import { Button } from "@/components/ui/button";
import { FieldHint } from "@/components/ui/field";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { ModalActions } from "@/components/ui/modal";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { SearchableList } from "@/modules/candidate/job-searches/infra/ui/components/SearchableList";

import { WriteError } from "../../../../../components/WriteError";
import { LIST_FILE_ACCEPT } from "../../../../models/SourceListFile";
import { useImportSources } from "./useImportSources";

/** UC-119 R2 : le pays d'abord, puis son fichier. */
export function ImportSourcesForm() {
  const { formatMessage } = useI18n();
  const form = useImportSources();
  const input = useRef<HTMLInputElement>(null);
  const fileLabel = formatMessage({ id: "admin.catalog.file.choose" });

  if (!form.countryCode)
    return (
      <SearchableList
        groups={form.countryGroups}
        value=""
        onPick={form.pickCountry}
        searchLabel={formatMessage({ id: "admin.catalog.searchCountry" })}
        emptyText={formatMessage({ id: "admin.catalog.noCountry" })}
      />
    );

  return (
    <>
      <ListGroup>
        <ListRow
          icon={GlobeIcon}
          iconTone="teal"
          title={form.countryName}
          value={formatMessage({ id: "admin.catalog.change" })}
          disabled={form.isSending}
          onClick={form.changeCountry}
        />
        <ListRow
          icon={FileSpreadsheetIcon}
          iconTone="green"
          title={form.fileName || fileLabel}
          value={
            form.fileName
              ? formatMessage({ id: "admin.catalog.change" })
              : undefined
          }
          disabled={form.isSending}
          onClick={() => input.current?.click()}
        />
      </ListGroup>
      <input
        ref={input}
        type="file"
        accept={LIST_FILE_ACCEPT}
        className="sr-only"
        tabIndex={-1}
        aria-label={fileLabel}
        onChange={(event) => {
          form.pickFile(event.target.files?.[0]);
          event.target.value = "";
        }}
      />
      {form.issue ? (
        <p role="alert" className="px-1 text-sm text-destructive">
          {formatMessage({ id: `admin.catalog.file.${form.issue}` })}
        </p>
      ) : (
        <FieldHint className="px-1">
          {formatMessage({ id: "admin.catalog.file.hint" })}
        </FieldHint>
      )}

      <ModalActions>
        {form.isCountryUnsaid && (
          <p role="alert" className="text-sm">
            {formatMessage({
              id: "admin.catalog.confirmCountry",
              values: { country: form.countryName },
            })}
          </p>
        )}
        <WriteError error={form.error} onRetry={form.send} />
        <Button
          size="lg"
          disabled={!form.canSend}
          pendingLabel={
            form.isSending && formatMessage({ id: "admin.loading.import" })
          }
          onClick={form.send}
        >
          {formatMessage({
            id: form.isCountryUnsaid
              ? "admin.catalog.confirmImport"
              : "admin.catalog.send",
          })}
        </Button>
      </ModalActions>
    </>
  );
}
