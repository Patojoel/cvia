import { Illustration } from "./Illustration";

/** Les piles de pièces de chaque taille : abscisse, nombre de pièces. */
const PILES = {
  small: [[80, 3]],
  medium: [
    [54, 3],
    [104, 6],
  ],
  large: [
    [40, 4],
    [120, 6],
    [80, 9],
  ],
} as const;

/** Un pack de crédits : plus il en contient, plus il y a de pièces. */
export function CreditCoinsIllustration({
  size = "medium",
  className,
}: {
  size?: keyof typeof PILES;
  className?: string;
}) {
  return (
    <Illustration className={className}>
      <g
        className="fill-highlight stroke-highlight-foreground/50"
        strokeWidth="2.5"
      >
        {PILES[size].flatMap(([x, count]) =>
          Array.from({ length: count }, (_, index) => (
            <ellipse
              key={`${x}-${index}`}
              cx={x}
              cy={104 - index * 11}
              rx="24"
              ry="9"
            />
          )),
        )}
      </g>
    </Illustration>
  );
}
