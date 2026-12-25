/** UC-101 : une image est réduite sur le téléphone avant de partir (réseau lent). */
export const IMAGE_MAX_BYTES = 2 * 1024 * 1024;

export interface ImageAttempt {
  maxSide: number;
  type: "image/webp" | "image/jpeg";
  quality: number;
}

/** Du meilleur au plus léger ; JPEG pour les téléphones qui n'écrivent pas le WebP. */
export const IMAGE_ATTEMPTS: readonly ImageAttempt[] = [
  1600, 1200, 900,
].flatMap((maxSide) => [
  { maxSide, type: "image/webp" as const, quality: 0.82 },
  { maxSide, type: "image/jpeg" as const, quality: 0.82 },
]);

/** La taille qui tient dans `maxSide`, aux mêmes proportions, sans jamais agrandir. */
export const fitWithin = (width: number, height: number, maxSide: number) => {
  const scale = Math.min(1, maxSide / Math.max(width, height));
  return {
    width: Math.max(1, Math.round(width * scale)),
    height: Math.max(1, Math.round(height * scale)),
  };
};

/**
 * La première écriture dans le format demandé et sous la limite. Un navigateur
 * qui ne connaît pas un format rend du PNG : l'essai est écarté.
 */
export const encodeWithin = async (
  encode: (attempt: ImageAttempt) => Promise<Blob>,
  attempts: readonly ImageAttempt[] = IMAGE_ATTEMPTS,
  maxBytes: number = IMAGE_MAX_BYTES,
): Promise<Blob | null> => {
  for (const attempt of attempts) {
    const blob = await encode(attempt);
    if (blob.type === attempt.type && blob.size <= maxBytes) return blob;
  }
  return null;
};
