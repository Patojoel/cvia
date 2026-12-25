import { useState } from "react";

import { TextField } from "../../cv-editor/fields";
import { ChoiceChips } from "./ChoiceChips";

/**
 * Toucher une réponse courante (métier, ville), ou écrire la sienne si elle n'y
 * est pas. Le libellé de la case dit quoi écrire ; toucher une réponse la vide.
 */
export function PickOrWrite({
  groupLabel,
  fieldLabel,
  placeholder,
  value,
  choices,
  limit,
  isTitled = false,
  onChange,
}: {
  groupLabel: string;
  /** Ex. « Votre métier n'est pas là ? Écrivez-le ici ». */
  fieldLabel: string;
  placeholder: string;
  value: string;
  /** Déjà filtrées par ce qui est écrit. */
  choices: readonly string[];
  limit?: number;
  /** Montre `groupLabel` au-dessus des réponses, quand la question en pose plusieurs. */
  isTitled?: boolean;
  onChange: (value: string) => void;
}) {
  const [written, setWritten] = useState(() =>
    choices.includes(value) ? "" : value,
  );
  return (
    <>
      {isTitled && <h3 className="text-[0.9375rem]">{groupLabel}</h3>}
      <ChoiceChips
        label={groupLabel}
        choices={choices}
        chosen={[value]}
        limit={limit}
        onToggle={(choice) => {
          setWritten("");
          onChange(choice === value ? "" : choice);
        }}
      />
      <TextField
        label={fieldLabel}
        placeholder={placeholder}
        value={written}
        onChange={(text) => {
          setWritten(text);
          onChange(text);
        }}
      />
    </>
  );
}
