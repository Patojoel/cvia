import { describe, expect, it } from "vitest";

import { getMobileTabs } from "@/components/app-shell/navigation";
import { adminEnLang } from "@/lib/i18n/lang/admin/admin-en";
import { adminFrLang } from "@/lib/i18n/lang/admin/admin-fr";
import {
  candidateNavigation,
  withAdminLink,
} from "@/modules/candidate/navigation/navigation.config";

import { adminAccess } from "../../models/adminAccess";
import { adminNavigation } from "../adminNavigation.config";

const hrefs = (config: typeof adminNavigation) =>
  config.navigation.flatMap(({ links }) => links.map((link) => link.href));

describe("Espace admin (UC-072)", () => {
  it("R2 : un compte sans rôle n'entre pas ; sans réponse, on ne conclut pas", () => {
    expect(adminAccess({ isAdmin: true }, false)).toBe("granted");
    expect(adminAccess({ isAdmin: false }, false)).toBe("denied");
    expect(adminAccess(undefined, false)).toBe("loading");
    expect(adminAccess(undefined, true)).toBe("error");
  });

  it("R1 : « Administration » seulement pour un admin côté candidat", () => {
    expect(hrefs(withAdminLink(candidateNavigation, true))).toContain("/admin");
    expect(hrefs(withAdminLink(candidateNavigation, false))).not.toContain(
      "/admin",
    );
  });

  it("onglets sur téléphone : Accueil, Comptes, Coûts IA, Journal, puis Menu", () => {
    const { tabs, hasMore } = getMobileTabs(adminNavigation);
    expect(tabs.map((tab) => tab.href)).toEqual([
      "/admin",
      "/admin/accounts",
      "/admin/ai-costs",
      "/admin/journal",
    ]);
    expect(hasMore).toBe(true);
  });

  it("textes simples dans les deux langues : ni flèche, ni tiret long", () => {
    expect(Object.keys(adminEnLang).sort()).toEqual(
      Object.keys(adminFrLang).sort(),
    );
    for (const text of [
      ...Object.values(adminFrLang),
      ...Object.values(adminEnLang),
    ])
      expect(text).not.toMatch(/[—–→←]/);
  });
});
