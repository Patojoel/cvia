import { useCallback, useEffect, useRef, useState } from "react";

import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { PhotoBottomFade } from "./PhotoBottomFade";
import {
  FEATURE_SLIDES,
  unsplashSrcSet,
  unsplashUrl,
} from "../../../../models/featureSlides";

type Appearance = "panel" | "fullbleed" | "onboarding";

interface FeatureCarouselProps {
  appearance: Appearance;
  /** Défilement automatique (coupé si l'utilisateur réduit les animations ou touche le carrousel). */
  autoPlay?: boolean;
  /** Mode contrôlé, pour un bouton « Suivant » extérieur. */
  index?: number;
  onIndexChange?: (index: number) => void;
  className?: string;
  /** Hauteur de la photo pour les apparences « panel » et « onboarding ». */
  photoClassName?: string;
  /** Photo seule, sans texte ni indicateurs (mobile, quand le formulaire occupe l'écran). */
  bare?: boolean;
  /** Marge du texte et des indicateurs, quand la photo va jusqu'aux bords du parent. */
  contentClassName?: string;
}

const AUTOPLAY_MS = 6000;

function prefersReducedMotion() {
  return (
    typeof window !== "undefined" &&
    window.matchMedia("(prefers-reduced-motion: reduce)").matches
  );
}

/**
 * Carrousel des fonctionnalités : défilement natif par glissement
 * (scroll-snap), indicateurs cliquables de 44 px, lecture automatique douce.
 */
export function FeatureCarousel({
  appearance,
  autoPlay = false,
  index: controlledIndex,
  onIndexChange,
  className,
  photoClassName,
  bare = false,
  contentClassName,
}: FeatureCarouselProps) {
  const { formatMessage } = useI18n();
  const trackRef = useRef<HTMLDivElement>(null);
  const [internalIndex, setInternalIndex] = useState(0);
  const [paused, setPaused] = useState(false);
  const index = controlledIndex ?? internalIndex;
  const count = FEATURE_SLIDES.length;

  const scrollToIndex = useCallback((next: number) => {
    const track = trackRef.current;
    if (!track) return;
    track.scrollTo({
      left: next * track.clientWidth,
      behavior: prefersReducedMotion() ? "auto" : "smooth",
    });
  }, []);

  const select = (next: number) => {
    setInternalIndex(next);
    onIndexChange?.(next);
    scrollToIndex(next);
  };

  // Le mode contrôlé fait défiler la piste quand l'index change de l'extérieur.
  useEffect(() => {
    if (controlledIndex !== undefined) scrollToIndex(controlledIndex);
  }, [controlledIndex, scrollToIndex]);

  useEffect(() => {
    if (!autoPlay || paused || prefersReducedMotion()) return;
    const timer = window.setInterval(() => {
      const next = (index + 1) % count;
      setInternalIndex(next);
      onIndexChange?.(next);
      scrollToIndex(next);
    }, AUTOPLAY_MS);
    return () => window.clearInterval(timer);
  }, [autoPlay, paused, index, count, onIndexChange, scrollToIndex]);

  const onScroll = () => {
    const track = trackRef.current;
    if (!track || track.clientWidth === 0) return;
    const current = Math.round(track.scrollLeft / track.clientWidth);
    if (current !== index) {
      setInternalIndex(current);
      onIndexChange?.(current);
    }
  };

  const onDark = appearance !== "onboarding";

  return (
    <section
      aria-roledescription="carousel"
      aria-label={formatMessage({ id: "auth.carousel.label" })}
      className={cn(
        "relative flex flex-col",
        appearance === "fullbleed" && "h-full",
        className,
      )}
      onPointerDown={() => setPaused(true)}
      onFocusCapture={() => setPaused(true)}
      onMouseEnter={() => setPaused(true)}
      onMouseLeave={() => setPaused(false)}
    >
      <div
        ref={trackRef}
        onScroll={onScroll}
        className={cn(
          "flex snap-x snap-mandatory overflow-x-auto overscroll-x-contain [scrollbar-width:none] [&::-webkit-scrollbar]:hidden",
          appearance === "fullbleed" && "h-full",
        )}
      >
        {FEATURE_SLIDES.map((slide, i) => (
          <div
            key={slide.photoId}
            role="group"
            aria-roledescription="slide"
            aria-label={`${i + 1} / ${count}`}
            aria-hidden={i !== index}
            className={cn(
              "relative w-full shrink-0 snap-center",
              appearance === "fullbleed" && "h-full",
            )}
          >
            <div
              className={cn(
                "relative overflow-hidden",
                appearance === "fullbleed" ? "absolute inset-0" : "bg-muted",
              )}
            >
              <img
                src={unsplashUrl(slide.photoId, 800)}
                srcSet={unsplashSrcSet(slide.photoId)}
                sizes={
                  appearance === "fullbleed"
                    ? "100vw"
                    : "(min-width: 768px) 50vw, 100vw"
                }
                alt=""
                loading={i === 0 ? "eager" : "lazy"}
                decoding="async"
                style={{ objectPosition: slide.focus }}
                className={cn(
                  "w-full object-cover",
                  appearance === "fullbleed" && "h-full",
                  appearance === "panel" && (photoClassName ?? "h-56"),
                  appearance === "onboarding" && (photoClassName ?? "h-72"),
                )}
              />
              {!bare && (
                <PhotoBottomFade
                  tone={
                    appearance === "panel"
                      ? "primary"
                      : appearance === "onboarding"
                        ? "background"
                        : "dark"
                  }
                  className={appearance === "fullbleed" ? "h-3/5" : undefined}
                />
              )}
            </div>

            {bare ? (
              <div
                aria-hidden="true"
                className="absolute inset-0 bg-black/40"
              />
            ) : appearance === "fullbleed" ? (
              <>
                {/* Voile léger sur toute la photo ; le bas flouté porte le texte. */}
                <div
                  aria-hidden="true"
                  className="absolute inset-0 bg-black/25"
                />
                <div className="relative flex h-full flex-col justify-end px-6 pb-[calc(var(--auth-sheet-height,0px)+4.5rem)] text-white">
                  <h2 className="text-2xl font-semibold text-balance">
                    {formatMessage({ id: slide.titleId })}
                  </h2>
                  <p className="mt-2 max-w-md text-base text-white/85">
                    {formatMessage({ id: slide.bodyId })}
                  </p>
                </div>
              </>
            ) : (
              <div
                className={cn(
                  "pt-3",
                  appearance === "onboarding" && "text-center",
                  contentClassName,
                )}
              >
                <h2
                  className={cn(
                    "text-xl font-semibold text-balance",
                    onDark ? "text-primary-foreground" : "text-foreground",
                  )}
                >
                  {formatMessage({ id: slide.titleId })}
                </h2>
                <p
                  className={cn(
                    "mt-2 text-sm leading-relaxed",
                    onDark
                      ? "text-primary-foreground/80"
                      : "text-muted-foreground",
                  )}
                >
                  {formatMessage({ id: slide.bodyId })}
                </p>
              </div>
            )}
          </div>
        ))}
      </div>

      <div
        hidden={bare}
        className={cn(
          "flex",
          appearance === "fullbleed" &&
            "absolute inset-x-6 bottom-[calc(var(--auth-sheet-height,0px)+1rem)]",
          appearance === "onboarding" && "justify-center",
          appearance !== "fullbleed" && contentClassName,
        )}
      >
        {FEATURE_SLIDES.map((slide, i) => (
          <button
            key={slide.photoId}
            type="button"
            onClick={() => select(i)}
            aria-label={formatMessage({
              id: "auth.carousel.goTo",
              values: { index: i + 1 },
            })}
            aria-current={i === index}
            className="group flex h-11 w-11 items-center justify-center outline-none first:-ml-1.5"
          >
            <span
              className={cn(
                "h-1 rounded-full transition-all group-focus-visible:ring-2 group-focus-visible:ring-ring",
                i === index ? "w-8" : "w-4",
                onDark
                  ? i === index
                    ? "bg-white"
                    : "bg-white/45"
                  : i === index
                    ? "bg-primary"
                    : "bg-border",
              )}
            />
          </button>
        ))}
      </div>
    </section>
  );
}
