/** Le QR code en cases : `true` est noir ; la marge blanche est comprise. */
export interface QrMatrix {
  size: number;
  data: boolean[][];
}

/** Un carré d'une case par case noire, pour un `<path>` SVG. */
export const qrPath = ({ data }: QrMatrix): string =>
  data
    .flatMap((row, y) =>
      row.map((dark, x) => (dark ? `M${x} ${y}h1v1h-1z` : "")),
    )
    .join("");

/** Le côté d'une case, en pixels entiers, pour une image d'au moins `minSide` px. */
export const qrPixelScale = (size: number, minSide = 1024): number =>
  Math.ceil(minSide / size);
