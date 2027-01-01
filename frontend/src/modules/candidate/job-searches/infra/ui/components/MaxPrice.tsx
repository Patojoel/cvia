import { Pill } from "@/components/ui/pill";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";

/** UC-121 R8 : le prix le plus haut possible ; ce qui n'est pas trouvé est rendu. */
export function MaxPrice({ cost }: { cost: number }) {
  const { formatMessage } = useI18n();
  const price = useCreditPrice()(cost);

  return (
    <Pill tone={price.kind === "bought" ? "neutral" : "highlight"}>
      {formatMessage({
        id: "jobSearches.price.max",
        values: { price: price.label },
      })}
    </Pill>
  );
}
