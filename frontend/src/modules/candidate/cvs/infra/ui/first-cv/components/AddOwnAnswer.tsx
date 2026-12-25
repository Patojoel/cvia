import { PlusIcon } from "lucide-react";
import { useId, useState } from "react";

import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

/**
 * Ajouter une réponse qui n'est pas dans la liste. Quitter la case l'ajoute
 * aussi : ce qui est écrit n'est jamais perdu en touchant « Continuer ».
 */
export function AddOwnAnswer({
  label,
  placeholder,
  onAdd,
}: {
  /** Ce qu'il faut écrire (« Une autre tâche ? Écrivez-la ici »). */
  label: string;
  /** Un exemple. */
  placeholder: string;
  onAdd: (answer: string) => void;
}) {
  const { formatMessage } = useI18n();
  const id = useId();
  const [value, setValue] = useState("");

  const add = () => {
    const answer = value.trim();
    if (!answer) return;
    onAdd(answer);
    setValue("");
  };

  return (
    <form
      onSubmit={(event) => {
        event.preventDefault();
        add();
      }}
    >
      <Field>
        <FieldLabel htmlFor={id}>{label}</FieldLabel>
        <div className="flex gap-2">
          <Input
            id={id}
            value={value}
            maxLength={120}
            enterKeyHint="done"
            autoComplete="off"
            placeholder={placeholder}
            onChange={(event) => setValue(event.target.value)}
            onBlur={add}
          />
          <Button type="submit" variant="secondary" className="h-12">
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "firstCv.add" })}
          </Button>
        </div>
      </Field>
    </form>
  );
}
