import { useEffect, useRef, useState, type CSSProperties } from "react";

import type { PortfolioSite as Site } from "@/modules/public/portfolio-site/models/PortfolioSite";
import { SiteProject } from "@/modules/public/portfolio-site/infra/ui/project/SiteProject";
import type { SiteNavigation } from "@/modules/public/portfolio-site/infra/ui/site/navigation";
import { PortfolioSite } from "@/modules/public/portfolio-site/infra/ui/site/PortfolioSite";
import { useSiteAutoScroll } from "@/modules/public/portfolio-site/infra/ui/site/useSiteAutoScroll";
import { cn } from "@/shared/lib/utils";

/** Largeurs de dessin : un téléphone, ou un ordinateur quand la place est large. */
const PHONE = 390;
const DESKTOP = 1100;
const WIDE_FRAME = 500;

function useElementSize() {
  const ref = useRef<HTMLDivElement>(null);
  const [size, setSize] = useState({ width: 0, height: 0 });
  useEffect(() => {
    const element = ref.current;
    if (!element) return;
    const observer = new ResizeObserver(([entry]) => {
      if (entry) setSize(entry.contentRect);
    });
    observer.observe(element);
    return () => observer.disconnect();
  }, []);
  return [ref, size] as const;
}

/**
 * Le portfolio en entier, réduit à la largeur de son cadre : il y défile et ses
 * réalisations s'ouvrent dedans, sans changer d'adresse. La hauteur vient de
 * `className`.
 */
export function LivePreview({
  site,
  label,
  device,
  autoScroll = false,
  isDecor = false,
  className,
}: {
  site: Site;
  label: string;
  device?: "phone" | "desk";
  autoScroll?: boolean;
  /** Une image à regarder : un bouton posé dessus l'ouvre. */
  isDecor?: boolean;
  className?: string;
}) {
  const [frame, { width, height }] = useElementSize();
  const scroller = useRef<HTMLDivElement>(null);
  const [slug, setSlug] = useState<string | null>(null);
  const isWide = device ? device === "desk" : width >= WIDE_FRAME;
  const base = isWide ? DESKTOP : PHONE;
  const scale = width / base;
  const visible = scale > 0 ? height / scale : 0;
  const isReady = width > 0 && height > 0;

  useSiteAutoScroll(scroller, autoScroll && isReady && slug === null);
  useEffect(() => {
    if (scroller.current) scroller.current.scrollTop = 0;
  }, [slug, site.template]);

  const navigation: SiteNavigation = {
    homeHref: "#",
    projectHref: () => "#",
    onOpenHome: () => setSlug(null),
    onOpenProject: setSlug,
  };

  return (
    <div
      ref={frame}
      role="region"
      aria-label={label}
      inert={isDecor}
      aria-hidden={isDecor || undefined}
      className={cn("relative w-full min-w-0 overflow-hidden", className)}
    >
      {isReady && (
        <div
          ref={scroller}
          data-site-scroller
          tabIndex={isDecor ? -1 : 0}
          className="absolute top-0 left-0 overflow-x-hidden overflow-y-auto overscroll-contain"
          style={
            {
              width: base,
              height: visible,
              transform: `scale(${scale})`,
              transformOrigin: "top left",
              "--ps-frame-height": `${visible}px`,
            } as CSSProperties
          }
        >
          {slug ? (
            <SiteProject site={site} slug={slug} navigation={navigation} />
          ) : (
            <PortfolioSite site={site} navigation={navigation} />
          )}
        </div>
      )}
    </div>
  );
}
