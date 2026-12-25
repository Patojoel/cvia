import { useId } from "react";

import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { ChoiceChips } from "@/modules/candidate/cvs/infra/ui/first-cv/components/ChoiceChips";

/** Des puces tirées du CV, et toujours un champ libre dessous. */
export function ChoiceCard({
  title,
  choices,
  chosen,
  onPick,
  label,
  placeholder,
  value,
  onChange,
  maxLength,
}: {
  title: string;
  choices: readonly string[];
  chosen: readonly string[];
  onPick: (choice: string) => void;
  label: string;
  placeholder: string;
  value: string;
  onChange: (value: string) => void;
  maxLength: number;
}) {
  const id = useId();

  return (
    <div className="surface flex flex-col gap-3 p-3 md:p-4">
      <h2 className="text-base font-semibold">{title}</h2>
      <ChoiceChips
        label={title}
        choices={choices}
        chosen={chosen}
        onToggle={onPick}
      />
      <Field>
        <FieldLabel htmlFor={id}>{label}</FieldLabel>
        <Input
          id={id}
          value={value}
          placeholder={placeholder}
          maxLength={maxLength}
          autoComplete="off"
          onChange={(event) => onChange(event.target.value)}
        />
      </Field>
    </div>
  );
}
