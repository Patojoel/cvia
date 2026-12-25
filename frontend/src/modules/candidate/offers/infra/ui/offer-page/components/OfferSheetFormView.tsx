import { SaveIcon } from "lucide-react";
import { useId } from "react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import {
  Field,
  FieldDescription,
  FieldGroup,
  FieldLabel,
} from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  NativeSelect,
  NativeSelectOption,
} from "@/components/ui/native-select";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetFooter,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Textarea } from "@/components/ui/textarea";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { OfferSheetFormBehavior } from "./useOfferSheetForm";

const TEXT_FIELDS = ["title", "company", "location"] as const;
const LONG_FIELDS = ["education", "experience"] as const;
const LIST_FIELDS = ["missions", "skills"] as const;

/** UC-053 : la feuille du bas pour corriger chaque champ de la fiche. */
export function OfferSheetFormView({ form }: { form: OfferSheetFormBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();

  return (
    <Sheet
      open={form.isOpen}
      onOpenChange={(open) => (open ? undefined : form.close())}
    >
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[90dvh] max-w-2xl overflow-y-auto rounded-t-2xl"
      >
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "offers.sheet.editTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "offers.sheet.editBody" })}
          </SheetDescription>
        </SheetHeader>

        <FieldGroup className="px-4">
          {TEXT_FIELDS.map((key) => (
            <Field key={key}>
              <FieldLabel htmlFor={`${id}-${key}`}>
                {formatMessage({ id: `offers.sheet.fields.${key}` })}
              </FieldLabel>
              <Input
                id={`${id}-${key}`}
                maxLength={120}
                value={form.values[key]}
                onChange={(event) => form.set(key, event.target.value)}
              />
            </Field>
          ))}
          <Field>
            <FieldLabel htmlFor={`${id}-contract`}>
              {formatMessage({ id: "offers.sheet.fields.contractType" })}
            </FieldLabel>
            <NativeSelect
              id={`${id}-contract`}
              value={form.values.contractType}
              onChange={(event) =>
                form.set(
                  "contractType",
                  event.target.value as typeof form.values.contractType,
                )
              }
            >
              <NativeSelectOption value="">
                {formatMessage({ id: "offers.sheet.contract.none" })}
              </NativeSelectOption>
              {form.contractTypes.map((type) => (
                <NativeSelectOption key={type} value={type}>
                  {formatMessage({ id: `offers.sheet.contract.${type}` })}
                </NativeSelectOption>
              ))}
            </NativeSelect>
          </Field>
          {LIST_FIELDS.map((key) => (
            <Field key={key}>
              <FieldLabel htmlFor={`${id}-${key}`}>
                {formatMessage({ id: `offers.sheet.fields.${key}` })}
              </FieldLabel>
              <Textarea
                id={`${id}-${key}`}
                rows={4}
                value={form.values[key]}
                onChange={(event) => form.set(key, event.target.value)}
                aria-describedby={`${id}-${key}-hint`}
              />
              <FieldDescription id={`${id}-${key}-hint`}>
                {formatMessage({ id: "offers.sheet.onePerLine" })}
              </FieldDescription>
            </Field>
          ))}
          {LONG_FIELDS.map((key) => (
            <Field key={key}>
              <FieldLabel htmlFor={`${id}-${key}`}>
                {formatMessage({ id: `offers.sheet.fields.${key}` })}
              </FieldLabel>
              <Textarea
                id={`${id}-${key}`}
                rows={2}
                maxLength={600}
                value={form.values[key]}
                onChange={(event) => form.set(key, event.target.value)}
              />
            </Field>
          ))}
          <Field>
            <FieldLabel htmlFor={`${id}-language`}>
              {formatMessage({ id: "offers.sheet.fields.language" })}
            </FieldLabel>
            <NativeSelect
              id={`${id}-language`}
              value={form.values.language}
              onChange={(event) =>
                form.set("language", event.target.value === "en" ? "en" : "fr")
              }
            >
              <NativeSelectOption value="fr">
                {formatMessage({ id: "offers.sheet.language.fr" })}
              </NativeSelectOption>
              <NativeSelectOption value="en">
                {formatMessage({ id: "offers.sheet.language.en" })}
              </NativeSelectOption>
            </NativeSelect>
          </Field>
          <Field>
            <FieldLabel htmlFor={`${id}-deadline`}>
              {formatMessage({ id: "offers.sheet.fields.deadline" })}
            </FieldLabel>
            <Input
              id={`${id}-deadline`}
              type="date"
              value={form.values.deadline}
              onChange={(event) => form.set("deadline", event.target.value)}
            />
          </Field>
        </FieldGroup>

        {form.errorMessage && (
          <Alert variant="destructive" className="mx-4 w-auto">
            <AlertDescription>{form.errorMessage}</AlertDescription>
          </Alert>
        )}

        <SheetFooter>
          <Button
            pendingLabel={form.pending && formatMessage({ id: "loading.save" })}
            size="lg"
            disabled={!form.canSave}
            onClick={form.save}
          >
            <SaveIcon aria-hidden="true" />
            {formatMessage({ id: "offers.sheet.save" })}
          </Button>
        </SheetFooter>
      </SheetContent>
    </Sheet>
  );
}
