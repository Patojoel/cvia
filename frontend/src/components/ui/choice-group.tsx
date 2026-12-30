import { Toggle } from "@base-ui/react/toggle";
import { ToggleGroup } from "@base-ui/react/toggle-group";

/**
 * Un choix parmi plusieurs boutons (`Toggle` et `ToggleGroup` de Base UI) :
 * une tabulation pour entrer, les flèches pour passer d'un bouton à l'autre.
 * Retoucher le choix fait ne l'enlève pas. Le style est à l'écran : le bouton
 * choisi porte `data-pressed`.
 */
function ChoiceGroup<T extends string>({
  value,
  onChange,
  ...props
}: Omit<
  ToggleGroup.Props<T>,
  "value" | "defaultValue" | "onValueChange" | "onChange" | "multiple"
> & {
  /** Vide : rien n'est encore choisi. */
  value: T | null | undefined;
  onChange: (value: T) => void;
}) {
  return (
    <ToggleGroup<T>
      data-slot="choice-group"
      value={value == null ? [] : [value]}
      onValueChange={([picked]) => picked !== undefined && onChange(picked)}
      {...props}
    />
  );
}

/** Plusieurs choix à la fois ; `onToggle` reçoit celui qu'on vient de toucher. */
function MultiChoiceGroup({
  value,
  onToggle,
  ...props
}: Omit<
  ToggleGroup.Props<string>,
  | "value"
  | "defaultValue"
  | "onValueChange"
  | "onChange"
  | "onToggle"
  | "multiple"
> & {
  value: readonly string[];
  onToggle: (value: string) => void;
}) {
  return (
    <ToggleGroup<string>
      data-slot="choice-group"
      multiple
      value={value}
      onValueChange={(next) => {
        const touched =
          next.find((choice) => !value.includes(choice)) ??
          value.find((choice) => !next.includes(choice));
        if (touched !== undefined) onToggle(touched);
      }}
      {...props}
    />
  );
}

/** Un bouton du groupe ; seul, un interrupteur à deux états (`pressed`). */
function Choice<T extends string>(props: Toggle.Props<T>) {
  return <Toggle<T> data-slot="choice" type="button" {...props} />;
}

export { Choice, ChoiceGroup, MultiChoiceGroup };
