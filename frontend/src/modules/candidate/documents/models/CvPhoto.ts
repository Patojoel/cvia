/** UC-040, UC-046 : l'état de la photo, sans l'image. */
export interface CvPhoto {
  /** Change à chaque nouvelle photo : sert à relire l'image affichée. */
  uploadedAt: string;
  hasRetouch: boolean;
  usesRetouched: boolean;
}

export type CvPhotoVariant = "current" | "original" | "retouched";

/** UC-040 R1 : la photo part déjà recadrée en carré et réduite. */
export const PHOTO_SIZE = 600;
export const PHOTO_QUALITY = 0.85;
/** UC-046 : le prix de la retouche, affiché sur le bouton avant le clic. */
export const RETOUCH_COST = 3;
export const MAX_ZOOM = 3;

/** Le cadrage : agrandissement (1 à 3) et décalage du centre (-1 à 1 sur chaque axe). */
export interface PhotoCrop {
  zoom: number;
  panX: number;
  panY: number;
}

export const INITIAL_CROP: PhotoCrop = { zoom: 1, panX: 0, panY: 0 };

export interface Size {
  width: number;
  height: number;
}

/** Le carré à découper dans l'image d'origine, en pixels de l'image. */
export interface CropRect {
  sx: number;
  sy: number;
  size: number;
}

const clamp = (value: number, min: number, max: number): number =>
  Math.min(max, Math.max(min, value));

/** Le carré qui correspond au cadrage : il ne sort jamais de l'image. */
export const cropRect = (image: Size, crop: PhotoCrop): CropRect => {
  const size =
    Math.min(image.width, image.height) / clamp(crop.zoom, 1, MAX_ZOOM);
  const slackX = (image.width - size) / 2;
  const slackY = (image.height - size) / 2;
  return {
    sx: slackX + clamp(crop.panX, -1, 1) * slackX,
    sy: slackY + clamp(crop.panY, -1, 1) * slackY,
    size,
  };
};

/** Glisser le doigt de (dx, dy) pixels dans un cadre de `frame` pixels déplace l'image avec lui. */
export const dragCrop = (
  image: Size,
  crop: PhotoCrop,
  dx: number,
  dy: number,
  frame: number,
): PhotoCrop => {
  const { size } = cropRect(image, crop);
  const perPixel = size / frame;
  const slackX = (image.width - size) / 2;
  const slackY = (image.height - size) / 2;
  return {
    ...crop,
    panX: slackX === 0 ? 0 : clamp(crop.panX - (dx * perPixel) / slackX, -1, 1),
    panY: slackY === 0 ? 0 : clamp(crop.panY - (dy * perPixel) / slackY, -1, 1),
  };
};

export const zoomCrop = (crop: PhotoCrop, zoom: number): PhotoCrop => ({
  ...crop,
  zoom: clamp(zoom, 1, MAX_ZOOM),
});

/** Le solde couvre-t-il la retouche ? Sinon l'écran propose de recharger. */
export const canAffordRetouch = (balance: number | undefined): boolean =>
  balance !== undefined && balance >= RETOUCH_COST;

/** Ce qui change l'image montrée : nouvelle photo, retouche reçue, choix de la retouche. */
export const photoVersion = (photo: CvPhoto): string =>
  `${photo.uploadedAt}|${photo.hasRetouch ? 1 : 0}|${photo.usesRetouched ? 1 : 0}`;
