import type { LocalMessage } from "@/lib/i18n/lang/fr";

/** Diapositives des fonctionnalités (E01), photos Unsplash. */
export interface FeatureSlide {
  titleId: LocalMessage;
  bodyId: LocalMessage;
  photoId: string;
  /** Cadrage de la photo quand elle est rognée. */
  focus: string;
}

export const FEATURE_SLIDES: readonly FeatureSlide[] = [
  {
    titleId: "auth.slide1.title",
    bodyId: "auth.slide1.body",
    photoId: "1573164713988-8665fc963095",
    focus: "70% 40%",
  },
  {
    titleId: "auth.slide2.title",
    bodyId: "auth.slide2.body",
    photoId: "1531482615713-2afd69097998",
    focus: "60% 50%",
  },
  {
    titleId: "auth.slide3.title",
    bodyId: "auth.slide3.body",
    photoId: "1589156280159-27698a70f29e",
    focus: "50% 30%",
  },
];

/** Photo Unsplash servie par leur CDN, en WebP, à la largeur demandée. */
export function unsplashUrl(photoId: string, width: number): string {
  return `https://images.unsplash.com/photo-${photoId}?w=${width}&q=70&fm=webp&fit=crop&auto=format`;
}

export function unsplashSrcSet(photoId: string): string {
  return [480, 800, 1200]
    .map((w) => `${unsplashUrl(photoId, w)} ${w}w`)
    .join(", ");
}
