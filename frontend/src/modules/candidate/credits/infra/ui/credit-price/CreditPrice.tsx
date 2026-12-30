import { Pill } from "@/components/ui/pill";

import { useCreditPrice } from "./useCreditPrice";

/** Le prix en étiquette : dorée quand des crédits offerts paient, grise sinon. */
export function CreditPrice({ cost }: { cost: number }) {
  const price = useCreditPrice()(cost);

  return (
    <Pill tone={price.kind === "bought" ? "neutral" : "highlight"}>
      {price.label}
    </Pill>
  );
}
