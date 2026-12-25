import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";

/** Un filtre court, en onglets : la valeur choisie change ce que montre l'écran. */
export function SegmentedChoice<Value extends string>({
  label,
  value,
  options,
  onChange,
}: {
  label: string;
  value: Value;
  options: readonly { value: Value; label: string }[];
  onChange: (value: Value) => void;
}) {
  return (
    <Tabs value={value} onValueChange={(next) => onChange(next as Value)}>
      <TabsList aria-label={label}>
        {options.map((option) => (
          <TabsTrigger key={option.value} value={option.value}>
            {option.label}
          </TabsTrigger>
        ))}
      </TabsList>
    </Tabs>
  );
}
