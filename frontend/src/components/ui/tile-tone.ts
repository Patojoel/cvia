/** Couleurs des icônes de tuiles : une par action, pour la reconnaître vite. */
export const tileToneClassName = {
  blue: "text-tile-blue",
  orange: "text-tile-orange",
  green: "text-tile-green",
  teal: "text-tile-teal",
  purple: "text-tile-purple",
  pink: "text-tile-pink",
  gold: "text-tile-gold",
  red: "text-tile-red",
} as const;

export type TileTone = keyof typeof tileToneClassName;
