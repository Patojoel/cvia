import { CalendarX2Icon, ExternalLinkIcon, PencilIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button, buttonVariants } from "@/components/ui/button";
import { PillList } from "@/components/ui/pill";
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
    <section className="surface px-3 pb-3 md:px-4">
      <div className="flex min-h-13 items-center justify-between gap-3">
        <h2 className="text-base font-semibold">
          {formatMessage({ id: "offers.sheet.title" })}
        </h2>
        <Button
          variant="ghost"
          className="-mr-3 text-primary"
          onClick={form.open}
        >
          <PencilIcon aria-hidden="true" />
          {formatMessage({ id: "offers.sheet.edit" })}
        </Button>
      </div>

      {deadlinePassed && (
        <Alert className="mb-3">
          <CalendarX2Icon aria-hidden="true" />
          <AlertDescription>
            {formatMessage({ id: "offers.sheet.deadlinePassed" })}
          </AlertDescription>
        </Alert>
      )}

      <dl>
        {filledSheetRows(sheet).map((row) => (
          <SheetRow
            key={row.field}
            label={formatMessage({ id: `offers.sheet.fields.${row.field}` })}
            value={value(row.field, row.value)}
          />
        ))}
        <SheetRow
          label={formatMessage({ id: "offers.sheet.fields.language" })}
          value={formatMessage({
            id: `offers.sheet.language.${sheet.language}`,
          })}
        />
      </dl>

      {sheet.skills.length > 0 && (
        <div className="flex flex-col gap-1.5 border-t pt-3">
          <h3 className="text-[0.8125rem] font-semibold">
            {formatMessage({ id: "offers.sheet.fields.skills" })}
          </h3>
          <PillList items={sheet.skills} />
        </div>
      )}
      {sheet.missions.length > 0 && (
        <div className="flex flex-col gap-1 pt-3">
          <h3 className="text-[0.8125rem] font-semibold">
            {formatMessage({ id: "offers.sheet.fields.missions" })}
          </h3>
          <ul className="list-disc space-y-1 pl-5 text-sm">
            {sheet.missions.map((mission) => (
              <li key={mission}>{mission}</li>
            ))}
          </ul>
        </div>
      )}

      {offer.adUrl && (
        <a
          href={offer.adUrl}
          target="_blank"
          rel="noopener noreferrer"
          className={buttonVariants({
            variant: "outline",
            className: "mt-3 w-full",
          })}
        >
          <ExternalLinkIcon aria-hidden="true" />
          {formatMessage({ id: "jobSearches.seeAd" })}
        </a>
      )}

      <OfferSheetFormView form={form} />
    </section>
  );
}

function SheetRow({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex min-h-11 items-center justify-between gap-4 border-t py-2 text-sm">
      <dt className="shrink-0 text-muted-foreground">{label}</dt>
      <dd className="min-w-0 text-right font-medium break-words">{value}</dd>
    </div>
  );
}
