import { CheckIcon, RotateCcwIcon } from "lucide-react";

import { Alert, AlertDescription } from "@/components/ui/alert";
import { Button } from "@/components/ui/button";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { useStylePanel, type StylePanelBehavior } from "./useStylePanel";

/** UC-048 : couleurs, police, taille, espacement et forme de la photo. */
export function StylePanelView() {
  const { formatMessage } = useI18n();
  const panel = useStylePanel();

  return (
    <div className="flex flex-col gap-4">
      {panel.colors.map((color) => (
        <ColorRow key={color.role} panel={panel} {...color} />
      ))}

      {panel.refusal && (
        <Alert variant="destructive">
          <AlertDescription className="flex flex-col gap-3">
            {formatMessage({
              id: `documents.style.unreadable.${panel.refusal.role}`,
            })}
            <Button
              type="button"
              variant="outline"
              className="h-11 self-start"
              onClick={panel.refusal.accept}
            >
              <span
                className="size-5 rounded-full border"
                style={{ background: panel.refusal.suggestion }}
                aria-hidden="true"
              />
              {formatMessage({
                id: "documents.style.useSuggestion",
                values: { color: panel.refusal.suggestion },
              })}
            </Button>
          </AlertDescription>
        </Alert>
      )}
      {panel.printNote && (
        <p className="text-xs text-muted-foreground">
          {formatMessage({ id: "documents.style.printNote" })}
        </p>
      )}

      <section className="flex flex-col gap-2">
        <h2 className="text-sm font-medium">
          {formatMessage({ id: "documents.style.font" })}
        </h2>
        <RadioGroup
          value={panel.style.font}
          onValueChange={(value) => panel.chooseFont(String(value))}
          aria-label={formatMessage({ id: "documents.style.font" })}
          className="gap-0 overflow-hidden rounded-xl border bg-card"
        >
          {panel.fonts.map((font) => (
            <label
              key={font.font}
              className="flex min-h-13 cursor-pointer items-center gap-3 px-3 py-2 not-last:border-b"
            >
              <RadioGroupItem value={font.font} />
              <span className="text-base" style={{ fontFamily: font.css }}>
                {font.label}
              </span>
            </label>
          ))}
        </RadioGroup>
      </section>

      <Segmented
        label={formatMessage({ id: "documents.style.size" })}
        value={panel.style.textSize}
        values={panel.sizes}
        prefix="documents.style.sizes"
        onChange={panel.chooseSize}
      />
      <Segmented
        label={formatMessage({ id: "documents.style.spacing" })}
        value={panel.style.spacing}
        values={panel.spacings}
        prefix="documents.style.spacings"
        onChange={panel.chooseSpacing}
      />
      <Segmented
        label={formatMessage({ id: "documents.style.photoShape" })}
        value={panel.style.photoShape}
        values={panel.shapes}
        prefix="documents.style.shapes"
        onChange={panel.chooseShape}
      />

      {panel.errorMessage && (
        <Alert variant="destructive">
          <AlertDescription>{panel.errorMessage}</AlertDescription>
        </Alert>
      )}

      <Button
        type="button"
        variant="outline"
        className="h-11"
        disabled={panel.isDefault}
        onClick={panel.reset}
      >
        <RotateCcwIcon aria-hidden="true" />
        {formatMessage({ id: "documents.style.reset" })}
      </Button>
      <p className="text-xs text-muted-foreground">
        {formatMessage({ id: "documents.style.free" })}
      </p>
    </div>
  );
}

function ColorRow({
  panel,
  role,
  value,
  palette,
  isCustom: custom,
}: StylePanelBehavior["colors"][number] & { panel: StylePanelBehavior }) {
  const { formatMessage } = useI18n();
  const label = formatMessage({ id: `documents.style.colors.${role}` });
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-sm font-medium">{label}</h2>
      <div className="flex flex-wrap gap-1.5" role="group" aria-label={label}>
        <button
          type="button"
          aria-pressed={value === null}
          className={cn(
            "h-11 rounded-full border bg-card px-3 text-xs",
            value === null && "border-primary ring-2 ring-primary/30",
          )}
          onClick={() => panel.chooseColor(role, null)}
        >
          {formatMessage({ id: "documents.style.templateColor" })}
        </button>
        {palette.map((color) => (
          <Swatch
            key={color}
            color={color}
            selected={value === color}
            onClick={() => panel.chooseColor(role, color)}
          />
        ))}
        <label
          className={cn(
            "relative flex size-11 cursor-pointer items-center justify-center rounded-full border text-xs",
            custom && "border-primary ring-2 ring-primary/30",
          )}
          style={custom && value ? { background: value } : undefined}
        >
          <span className={cn(custom && "sr-only")}>
            {formatMessage({ id: "documents.style.custom" })}
          </span>
          <input
            type="color"
            className="absolute inset-0 size-full cursor-pointer opacity-0"
            value={value ?? "#000000"}
            aria-label={formatMessage({
              id: "documents.style.customLabel",
              values: { role: label },
            })}
            onChange={(event) => panel.typeColor(role, event.target.value)}
          />
        </label>
      </div>
    </section>
  );
}

function Swatch({
  color,
  selected,
  onClick,
}: {
  color: string;
  selected: boolean;
  onClick: () => void;
}) {
  return (
    <button
      type="button"
      aria-pressed={selected}
      aria-label={color}
      className={cn(
        "flex size-11 items-center justify-center rounded-full border",
        selected && "ring-2 ring-primary ring-offset-2",
      )}
      style={{ background: color }}
      onClick={onClick}
    >
      {selected && (
        <CheckIcon
          className="size-5 mix-blend-difference"
          style={{ color: "#FFFFFF" }}
          aria-hidden="true"
        />
      )}
    </button>
  );
}

function Segmented<T extends string>({
  label,
  value,
  values,
  prefix,
  onChange,
}: {
  label: string;
  value: T;
  values: readonly T[];
  prefix:
    | "documents.style.sizes"
    | "documents.style.spacings"
    | "documents.style.shapes";
  onChange: (value: string) => void;
}) {
  const { formatMessage } = useI18n();
  return (
    <section className="flex flex-col gap-2">
      <h2 className="text-sm font-medium">{label}</h2>
      <Tabs value={value} onValueChange={(next) => onChange(String(next))}>
        <TabsList className="w-full" aria-label={label}>
          {values.map((option) => (
            <TabsTrigger key={option} value={option}>
              {formatMessage({ id: `${prefix}.${option}` as never })}
            </TabsTrigger>
          ))}
        </TabsList>
      </Tabs>
    </section>
  );
}
