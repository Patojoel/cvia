import type { PortfolioSiteImage } from "./PortfolioSite";

/** Ce qu'une coupe peut retirer d'une photo avant de la montrer entière. */
const MAX_LOSS = 0.3;
/** Les côtés d'une capture d'écran portent du texte : on y touche à peine. */
const MAX_SIDE_LOSS = 0.125;

/**
 * UC-118 R4 : une photo remplit son cadre tant que la coupe en retire 30 % au
 * plus en hauteur, 12,5 % en largeur ; au-delà (photo en hauteur, capture de
 * téléphone ou d'ordinateur), elle est montrée entière sur un fond.
 */
export const framing = (
  { width, height }: Pick<PortfolioSiteImage, "width" | "height">,
  frameRatio: number,
): "fill" | "whole" => {
  if (!(width > 0) || !(height > 0)) return "whole";
  const ratio = width / height;
  const isWider = ratio > frameRatio;
  const kept = isWider ? frameRatio / ratio : ratio / frameRatio;
  return 1 - kept > (isWider ? MAX_SIDE_LOSS : MAX_LOSS) ? "whole" : "fill";
};
