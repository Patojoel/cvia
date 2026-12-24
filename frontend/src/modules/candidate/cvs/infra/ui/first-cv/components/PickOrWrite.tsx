import { TextField } from "../../cv-editor/fields";
import { ChoiceChips } from "./ChoiceChips";

/** Toucher une réponse courante (métier, ville), ou écrire la sienne : le même champ. */
export function PickOrWrite({
  groupLabel,
  fieldLabel,
  placeholder,
  value,
  choices,
  limit,
  onChange,
}: {
  groupLabel: string;
  fieldLabel: string;
  placeholder: string;
  value: string;
  /** Déjà filtrées par ce qui est écrit. */
  choices: readonly string[];
  limit?: number;
  onChange: (value: string) => void;
}) {
  return (
    <>
      <ChoiceChips
        label={groupLabel}
        choices={choices}
        chosen={[value]}
        limit={limit}
        onToggle={(choice) => onChange(choice === value ? "" : choice)}
      />
      <TextField
        label={fieldLabel}
        placeholder={placeholder}
        value={value}
        onChange={onChange}
      />
    </>
  );
}
