import { CalendarX2Icon, PencilIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import type { LocalMessage } from "@/lib/i18n/lang/fr";

import {
  filledSheetRows,
  type JobOffer,
  type JobOfferSheet,
} from "../../../../models/JobOffer";
import { OfferSheetFormView } from "./OfferSheetFormView";
import { useOfferSheetForm } from "./useOfferSheetForm";

/** UC-053 : la fiche lue (seulement les champs trouvés) et sa correction. */
export function OfferSheetView({
  offer,
  sheet,
  deadlinePassed,
}: {
  offer: JobOffer;
  sheet: JobOfferSheet;
  deadlinePassed: boolean;
}) {
  const { formatMessage, formatDate } = useI18n();
  const form = useOfferSheetForm(offer, sheet);
  const value = (field: string, raw: string) =>
    field === "contractType"
      ? formatMessage({ id: `offers.sheet.contract.${raw}` as LocalMessage })
      : field === "deadline"
        ? formatDate(raw, { dateStyle: "long" })
        : raw;

  return (
    <div className="flex flex-col gap-3 rounded-xl border bg-card px-4 py-4">
      <div className="flex items-start justify-between gap-3">
        <h2 className="text-base font-medium">
          {formatMessage({ id: "offers.sheet.title" })}
        </h2>
        <Button variant="outline" onClick={form.open}>
          <PencilIcon aria-hidden="true" />
          {formatMessage({ id: "offers.sheet.edit" })}
        </Button>
      </div>

      {deadlinePassed && (
        <Alert>
          <CalendarX2Icon aria-hidden="true" />
          <AlertDescription>
            {formatMessage({ id: "offers.sheet.deadlinePassed" })}
          </AlertDescription>
        </Alert>
      )}

      <dl className="grid grid-cols-[auto_1fr] gap-x-4 gap-y-2 text-sm">
        {filledSheetRows(sheet).map((row) => (
          <div key={row.field} className="contents">
            <dt className="text-muted-foreground">
              {formatMessage({ id: `offers.sheet.fields.${row.field}` })}
            </dt>
            <dd>{value(row.field, row.value)}</dd>
          </div>
        ))}
        <dt className="text-muted-foreground">
          {formatMessage({ id: "offers.sheet.fields.language" })}
        </dt>
        <dd>
          {formatMessage({ id: `offers.sheet.language.${sheet.language}` })}
        </dd>
      </dl>

      {sheet.skills.length > 0 && (
        <div className="flex flex-col gap-1">
          <h3 className="text-sm font-medium">
            {formatMessage({ id: "offers.sheet.fields.skills" })}
          </h3>
          <ul className="flex flex-wrap gap-2">
            {sheet.skills.map((skill) => (
              <li key={skill} className="rounded-full border px-3 py-1 text-sm">
                {skill}
              </li>
            ))}
          </ul>
        </div>
      )}
      {sheet.missions.length > 0 && (
        <div className="flex flex-col gap-1">
          <h3 className="text-sm font-medium">
            {formatMessage({ id: "offers.sheet.fields.missions" })}
          </h3>
          <ul className="list-disc space-y-1 pl-5 text-sm">
            {sheet.missions.map((mission) => (
              <li key={mission}>{mission}</li>
            ))}
          </ul>
        </div>
      )}

      <OfferSheetFormView form={form} />
    </div>
  );
}
