import type { CSSProperties } from "react";

import { cn } from "@/shared/lib/utils";

import { initials } from "../../../../models/displayName";
import { framing } from "../../../../models/framing";
import type { PortfolioSiteImage } from "../../../../models/PortfolioSite";
import type { SiteView, SiteViewProject } from "../../../../models/siteView";
import { useSiteText } from "../useSiteText";

/**
 * Une photo à sa place, réservée avant qu'elle arrive. `ratio` : la forme du
 * cadre, qui décide si la photo le remplit ou reste entière (UC-118 R4). Sans
 * `ratio`, le cadre prend la forme de la photo.
 */
export function SitePicture({
  image,
  alt,
  ratio,
  eager = false,
  className,
}: {
  image: PortfolioSiteImage;
  alt: string;
  ratio?: number;
  eager?: boolean;
  className?: string;
}) {
  const isWhole = !!ratio && framing(image, ratio) === "whole";
  return (
    <span
      className={cn("ps-pic", isWhole && "ps-pic--whole", className)}
      style={
        {
          "--ratio": ratio ?? `${image.width} / ${image.height}`,
          "--wide": (image.width / image.height).toFixed(3),
        } as CSSProperties
      }
    >
      <img
        src={image.url}
        alt={alt}
        width={image.width}
        height={image.height}
        loading={eager ? "eager" : "lazy"}
        fetchPriority={eager ? "high" : "auto"}
        decoding="async"
        draggable={false}
      />
    </span>
  );
}

/** La première photo d'un projet ; sans photo, la première lettre de son nom. */
export function ProjectPicture({
  project,
  ratio,
  className,
}: {
  project: SiteViewProject;
  ratio?: number;
  className?: string;
}) {
  const { text, titleOf } = useSiteText();
  const [image] = project.images;
  const title = titleOf(project);
  if (!image)
    return (
      <span
        aria-hidden="true"
        className={cn("ps-pic ps-pic--none", className)}
        style={{ "--ratio": ratio ?? 1, "--wide": 1 } as CSSProperties}
      >
        {title.charAt(0).toUpperCase()}
      </span>
    );
  return (
    <SitePicture
      image={image}
      ratio={ratio}
      className={className}
      alt={text("portfolioSite.image", { number: 1, title })}
    />
  );
}

/** Le portrait du CV ; sans photo, ses initiales. */
export function Portrait({
  view,
  className,
}: {
  view: SiteView;
  className?: string;
}) {
  const { text } = useSiteText();
  const { photoUrl, identity } = view.site;
  if (!photoUrl)
    return (
      <span
        aria-hidden="true"
        className={cn("ps-face ps-face--none", className)}
      >
        {initials(identity.fullName)}
      </span>
    );
  return (
    <span className={cn("ps-face", className)}>
      <img
        src={photoUrl}
        alt={text("portfolioSite.photo", { name: identity.fullName })}
        fetchPriority="high"
        decoding="async"
        draggable={false}
      />
    </span>
  );
}
