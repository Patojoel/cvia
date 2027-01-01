import {
  BanIcon,
  CircleCheckIcon,
  CirclePauseIcon,
  ClockIcon,
  TriangleAlertIcon,
  type LucideIcon,
} from "lucide-react";

import type { PillTone } from "@/components/ui/pill";

import type { SourceStep } from "../../../models/JobCatalog";

/** L'icône et la couleur de chaque étape, les mêmes dans la liste et sur la fiche. */
export const SOURCE_STEP_LOOKS: Record<
  SourceStep,
  { icon: LucideIcon; tone: PillTone; className: string }
> = {
  to_check: { icon: ClockIcon, tone: "warning", className: "text-warning" },
  active: { icon: CircleCheckIcon, tone: "success", className: "text-success" },
  stopped: {
    icon: CirclePauseIcon,
    tone: "neutral",
    className: "text-muted-foreground",
  },
  broken: {
    icon: TriangleAlertIcon,
    tone: "danger",
    className: "text-destructive",
  },
  discarded: {
    icon: BanIcon,
    tone: "neutral",
    className: "text-muted-foreground",
  },
};
