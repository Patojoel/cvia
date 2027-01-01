/** Des réglages en « nom, valeur » ; la valeur vient d'un fichier, elle reste du texte. */
export function SourceFacts({
  facts,
}: {
  facts: readonly { label: string; value: string | null }[];
}) {
  return (
    <dl className="flex flex-col gap-2 text-sm">
      {facts.map(
        ({ label, value }) =>
          value && (
            <div key={label} className="flex flex-col">
              <dt className="text-xs text-muted-foreground">{label}</dt>
              <dd className="whitespace-pre-wrap wrap-anywhere">{value}</dd>
            </div>
          ),
      )}
    </dl>
  );
}
