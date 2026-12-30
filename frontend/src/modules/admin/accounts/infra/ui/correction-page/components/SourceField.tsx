import {
  Field,
  FieldDescription,
  FieldError,
  FieldLabel,
} from "@/components/ui/field";
import { SelectOptions } from "@/components/ui/select";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { useSupportLabels } from "../../components/useSupportLabels";
import type { CorrectionPageBehavior } from "../useCorrectionPage";

type SourceFieldProps = {
  sources: NonNullable<CorrectionPageBehavior["sources"]>;
  value: string;
  invalid: boolean;
  onChange: (sourceId: string) => void;
};

/** Le paiement ou la tâche corrigée, choisi dans la fiche de support. */
export function SourceField({
  sources,
  value,
  invalid,
  onChange,
}: SourceFieldProps) {
  const { formatMessage } = useI18n();
  const labels = useSupportLabels();

  const options =
    sources.kind === "payment"
      ? sources.items.map((payment) => ({
          id: payment.id,
          text: [
            labels.payment(payment),
            labels.when(payment.requestedAt),
            formatMessage({ id: `admin.sheet.payment.${payment.status}` }),
          ],
        }))
      : sources.items.map((job) => ({
          id: job.id,
          text: [
            labels.job(job),
            labels.when(job.requestedAt),
            formatMessage({ id: `admin.sheet.job.${job.status}` }),
          ],
        }));
  const choices = options.flatMap(({ id, text }) =>
    id ? [{ id, text: text.join(" · ") }] : [],
  );

  return (
    <Field invalid={invalid}>
      <FieldLabel htmlFor="correction-source">
        {formatMessage({ id: `admin.correction.source.${sources.kind}` })}
      </FieldLabel>
      <SelectOptions
        id="correction-source"
        value={value}
        disabled={choices.length === 0}
        onChange={onChange}
        aria-invalid={invalid || undefined}
        aria-describedby="correction-source-help"
        options={[
          {
            value: "",
            label: formatMessage({
              id: `admin.correction.source.${sources.kind}.choose`,
            }),
          },
          ...choices.map((choice) => ({
            value: choice.id,
            label: choice.text,
          })),
        ]}
      />
      <FieldDescription id="correction-source-help">
        {formatMessage({
          id:
            choices.length === 0
              ? `admin.correction.source.${sources.kind}.none`
              : "admin.correction.source.help",
        })}
      </FieldDescription>
      <FieldError>
        {invalid &&
          formatMessage({
            id: `admin.correction.source.${sources.kind}.required`,
          })}
      </FieldError>
    </Field>
  );
}
