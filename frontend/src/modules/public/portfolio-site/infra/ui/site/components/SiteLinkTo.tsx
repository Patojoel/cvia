import type { AnchorHTMLAttributes, MouseEvent } from "react";

import type { SiteNavigation } from "../navigation";
import { scrollToSection } from "../scrollToSection";

type AnchorProps = Omit<
  AnchorHTMLAttributes<HTMLAnchorElement>,
  "href" | "onClick"
>;

/** Un clic avec une touche ou un autre bouton garde son effet habituel (nouvel onglet). */
const isPlainClick = (event: MouseEvent) =>
  !event.defaultPrevented &&
  event.button === 0 &&
  !event.metaKey &&
  !event.ctrlKey &&
  !event.shiftKey &&
  !event.altKey;

export function ProjectLink({
  slug,
  navigation,
  ...props
}: AnchorProps & { slug: string; navigation: SiteNavigation }) {
  return (
    <a
      {...props}
      href={navigation.projectHref(slug)}
      onClick={(event) => {
        if (!navigation.onOpenProject || !isPlainClick(event)) return;
        event.preventDefault();
        navigation.onOpenProject(slug);
      }}
    />
  );
}

export function HomeLink({
  navigation,
  ...props
}: AnchorProps & { navigation: SiteNavigation }) {
  return (
    <a
      {...props}
      href={navigation.homeHref}
      onClick={(event) => {
        if (!navigation.onOpenHome || !isPlainClick(event)) return;
        event.preventDefault();
        navigation.onOpenHome();
      }}
    />
  );
}

/** Descend à une rubrique sans changer d'adresse. */
export function SectionLink({
  section,
  ...props
}: AnchorProps & { section: string }) {
  return (
    <a
      {...props}
      href={`#${section}`}
      onClick={(event) => {
        if (!isPlainClick(event)) return;
        event.preventDefault();
        scrollToSection(event.currentTarget, section);
      }}
    />
  );
}
