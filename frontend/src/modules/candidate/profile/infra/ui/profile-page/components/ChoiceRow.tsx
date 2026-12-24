import { ChevronRightIcon, type LucideIcon } from "lucide-react";
import type { ReactNode } from "react";

import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { ListRowBody, listRowClassName } from "@/components/ui/list-group";
import type { TileTone } from "@/components/ui/tile-tone";

/** Chevron de fin de ligne : la ligne ouvre quelque chose. */
export function RowChevron() {
  return (
    <ChevronRightIcon
      className="size-5 shrink-0 text-muted-foreground"
      aria-hidden="true"
    />
  );
}

/** Ligne qui ouvre un choix (langue, thème) dans un menu. */
export function ChoiceRow({
  icon,
  iconTone,
  title,
  value,
  children,
}: {
  icon: LucideIcon;
  iconTone: TileTone;
  title: string;
  value: string;
  children: ReactNode;
}) {
  return (
    <li className="not-last:border-b">
      <DropdownMenu>
        <DropdownMenuTrigger
          render={<button type="button" className={listRowClassName} />}
        >
          <ListRowBody
            icon={icon}
            iconTone={iconTone}
            title={title}
            value={value}
            trailing={<RowChevron />}
          />
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">{children}</DropdownMenuContent>
      </DropdownMenu>
    </li>
  );
}
