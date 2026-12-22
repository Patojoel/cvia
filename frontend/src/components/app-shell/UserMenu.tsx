import { ChevronsUpDownIcon, LogOutIcon, UserIcon } from "lucide-react";
import { useNavigate } from "react-router-dom";

import { Avatar, AvatarFallback } from "@/components/ui/avatar";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import {
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  useSidebar,
} from "@/components/ui/sidebar";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { AppShellUser } from "./types";

interface UserMenuProps {
  user: AppShellUser;
  accountHref?: string;
  onLogout?: () => void;
}

/** Utilisateur connecté, en pied de barre latérale : compte et déconnexion. */
export function UserMenu({ user, accountHref, onLogout }: UserMenuProps) {
  const { formatMessage } = useI18n();
  const { setOpenMobile } = useSidebar();
  const navigate = useNavigate();

  return (
    <SidebarMenu>
      <SidebarMenuItem>
        <DropdownMenu>
          <DropdownMenuTrigger
            render={<SidebarMenuButton size="lg" tooltip={user.name} />}
          >
            <Avatar size="sm" className="group-data-[collapsible=icon]:mx-auto">
              <AvatarFallback>{user.initials}</AvatarFallback>
            </Avatar>
            <span className="flex min-w-0 flex-1 flex-col group-data-[collapsible=icon]:hidden">
              <span className="truncate font-medium">{user.name}</span>
              {user.contact ? (
                <span className="truncate text-xs text-muted-foreground">
                  {user.contact}
                </span>
              ) : null}
            </span>
            <ChevronsUpDownIcon
              aria-hidden="true"
              className="ml-auto text-muted-foreground group-data-[collapsible=icon]:hidden"
            />
          </DropdownMenuTrigger>

          <DropdownMenuContent side="top" align="start" className="w-56">
            {accountHref ? (
              <DropdownMenuItem
                onClick={() => {
                  setOpenMobile(false);
                  navigate(accountHref);
                }}
              >
                <UserIcon aria-hidden="true" />
                {formatMessage({ id: "appShell.account" })}
              </DropdownMenuItem>
            ) : null}
            {accountHref && onLogout ? <DropdownMenuSeparator /> : null}
            {onLogout ? (
              <DropdownMenuItem
                onClick={() => {
                  setOpenMobile(false);
                  onLogout();
                }}
              >
                <LogOutIcon aria-hidden="true" />
                {formatMessage({ id: "appShell.logout" })}
              </DropdownMenuItem>
            ) : null}
          </DropdownMenuContent>
        </DropdownMenu>
      </SidebarMenuItem>
    </SidebarMenu>
  );
}
