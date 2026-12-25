import { ArrowLeftRightIcon, HouseIcon } from "lucide-react";

import { APP_ROUTES } from "@/app/router/appRoutes";
import type { AppShellConfig } from "@/components/app-shell";

import { adminPaths } from "../routes/adminRoutes";
import { ADMIN_SECTIONS } from "./adminSections";

export const adminNavigation: AppShellConfig = {
  brandId: "admin.brand",
  homeHref: adminPaths.home,
  navigation: [
    {
      links: [
        {
          titleId: "nav.home",
          href: adminPaths.home,
          icon: HouseIcon,
          tab: true,
        },
        ...ADMIN_SECTIONS.map(({ titleId, href, icon, tab }) => ({
          titleId,
          href,
          icon,
          tab,
        })),
      ],
    },
    {
      links: [
        {
          titleId: "admin.nav.candidate",
          href: APP_ROUTES.candidate,
          icon: ArrowLeftRightIcon,
        },
      ],
    },
  ],
};
