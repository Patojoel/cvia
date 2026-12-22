import { FileTextIcon } from "lucide-react";
import { describe, expect, it } from "vitest";

import { findActiveEntry, getMobileTabs, isPathActive } from "./navigation";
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
});
