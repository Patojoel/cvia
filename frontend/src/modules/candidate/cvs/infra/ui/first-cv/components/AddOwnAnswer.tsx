import { PlusIcon } from "lucide-react";
import { useId, useState } from "react";

import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

/** « Autre chose ? » : ajouter une réponse avec ses propres mots. */
export function AddOwnAnswer({
  label,
  onAdd,
}: {
  label?: string;
  onAdd: (answer: string) => void;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  const [value, setValue] = useState("");

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        const answer = value.trim();
        if (!answer) return;
        onAdd(answer);
        setValue("");
      }}
    >
      <Field>
        <FieldLabel htmlFor={id}>
          {label ?? formatMessage({ id: "firstCv.other" })}
        </FieldLabel>
        <div className="flex gap-2">
          <Input
            id={id}
            value={value}
            maxLength={120}
            enterKeyHint="done"
            autoComplete="off"
            placeholder={formatMessage({ id: "firstCv.otherPlaceholder" })}
            onChange={(event) => setValue(event.target.value)}
          />
          <Button
            type="submit"
            variant="secondary"
            size="icon"
            className="size-12"
            aria-label={formatMessage({ id: "firstCv.add" })}
          >
            <PlusIcon aria-hidden="true" />
          </Button>
        </div>
      </Field>
    </form>
  );
}
