import { FileTextIcon } from "lucide-react";
import { describe, expect, it } from "vitest";

import {
  findActiveEntry,
  getMobileTabs,
  headerBack,
  isPathActive,
  splitFeatured,
} from "./navigation";
import type { AppShellConfig, AppShellLink } from "./types";

const link = (
  href: string,
  tab = true,
  items?: AppShellLink["items"],
): AppShellLink => ({
  titleId: "nav.cvs",
  href,
  icon: FileTextIcon,
  tab,
  items,
});

const config = (links: AppShellLink[]): AppShellConfig => ({
  brandId: "app.name",
  homeHref: "/app",
  navigation: [{ links }],
});

describe("Navigation de l'AppShell", () => {
  it("active un lien sur ses sous-pages, mais pas l'accueil", () => {
    expect(isPathActive("/app/cvs", "/app/cvs/123", "/app")).toBe(true);
    expect(isPathActive("/app/cvs", "/app/cvs-archive", "/app")).toBe(false);
    expect(isPathActive("/app", "/app/cvs", "/app")).toBe(false);
    expect(isPathActive("/app", "/app/", "/app")).toBe(true);
  });

  it("retient l'entrée la plus précise, sous-lien compris", () => {
    const settings = link("/app/settings", true, [
      { titleId: "nav.profile", href: "/app/settings/security" },
    ]);
    const shell = config([link("/app"), settings]);

    expect(findActiveEntry(shell, "/app/settings/security/2fa")?.href).toBe(
      "/app/settings/security",
    );
    expect(findActiveEntry(shell, "/app/settings")?.href).toBe("/app/settings");
    expect(findActiveEntry(shell, "/ailleurs")).toBeUndefined();
  });

  it("montre 5 onglets quand tous les liens en sont", () => {
    const shell = config(
      ["/a", "/b", "/c", "/d", "/e"].map((href) => link(href)),
    );

    expect(getMobileTabs(shell)).toMatchObject({ hasMore: false });
    expect(getMobileTabs(shell).tabs).toHaveLength(5);
  });

  it("garde une place pour « Menu » quand des liens restent hors onglets", () => {
    const shell = config([
      ...["/a", "/b", "/c", "/d", "/e"].map((href) => link(href)),
      link("/f", false),
    ]);

    const { tabs, hasMore } = getMobileTabs(shell);

    expect(hasMore).toBe(true);
    expect(tabs.map(({ href }) => href)).toEqual(["/a", "/b", "/c", "/d"]);
  });

  it("n'ajoute pas « Menu » quand l'espace s'en passe sur mobile", () => {
    const shell = {
      ...config([
        ...["/a", "/b", "/c", "/d", "/e"].map((href) => link(href)),
        link("/f", false),
      ]),
      mobileMenu: false,
    };

    const { tabs, hasMore } = getMobileTabs(shell);

    expect(hasMore).toBe(false);
    expect(tabs).toHaveLength(5);
  });

  it("sort l'action principale des groupes de la barre latérale", () => {
    const shell = config([
      link("/a"),
      { ...link("/new"), featured: true },
      link("/b"),
    ]);

    const { featured, groups } = splitFeatured(shell);

    expect(featured?.href).toBe("/new");
    expect(
      groups.flatMap(({ links }) => links.map(({ href }) => href)),
    ).toEqual(["/a", "/b"]);
  });

  describe("bouton Retour de l'en-tête", () => {
    const shell = config([
      link("/app"),
      link("/app/cvs"),
      link("/app/cv", false),
      { ...link("/app/offers/new"), featured: true },
    ]);

    it("mène au parent du fil d'Ariane, sur tous les écrans", () => {
      const trail = [
        { titleId: "nav.home", href: "/app/cv" },
        { titleId: "nav.home", href: "/app/cv/layout" },
        { titleId: "nav.home" },
      ] as const;

      expect(headerBack(shell, "/app/cv/photo", trail)).toEqual({
        href: "/app/cv/layout",
        onMobile: true,
      });
    });

    it("mène à l'accueil depuis un écran qui n'est pas un onglet ordinaire", () => {
      for (const path of ["/app/cv", "/app/offers/new", "/app/inconnue"])
        expect(headerBack(shell, path, [])).toEqual({
          href: "/app",
          onMobile: true,
        });
    });

    it("sur un onglet, ne mène à l'accueil que sur ordinateur", () => {
      expect(headerBack(shell, "/app/cvs", [])).toEqual({
        href: "/app",
        onMobile: false,
      });
    });

    it("n'existe pas sur l'accueil", () => {
      expect(headerBack(shell, "/app", [])).toBeUndefined();
      expect(headerBack(shell, "/app/", [])).toBeUndefined();
    });

    it("n'existe pas sur une page d'entrée, comme la bienvenue", () => {
      const withEntry = { ...shell, entryHrefs: ["/app/welcome"] };
      expect(headerBack(withEntry, "/app/welcome", [])).toBeUndefined();
      expect(headerBack(withEntry, "/app/cv", [])?.href).toBe("/app");
    });
  });
});
