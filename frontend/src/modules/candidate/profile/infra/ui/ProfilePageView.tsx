import {
  ChevronRightIcon,
  DownloadIcon,
  GlobeIcon,
  LanguagesIcon,
  LogOutIcon,
  MailIcon,
  PaletteIcon,
  PhoneIcon,
  Trash2Icon,
  type LucideIcon,
} from "lucide-react";
import { useMemo, useState, type ReactNode } from "react";
import { useNavigate } from "react-router-dom";

import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import {
  ListGroup,
  ListRow,
  ListRowBody,
  listRowClassName,
} from "@/components/ui/list-group";
import { THEME_OPTIONS } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { isSupportedTheme } from "@/lib/theme/config/theme-config";
import { useTheme } from "@/lib/theme/hooks/useTheme";
import { persistor } from "@/app/store/create-store";
import { useAppDispatch } from "@/app/store/hooks";
import { useGetMeQuery } from "@/modules/auth/infra/api/authApi";
import { AUTH_ROUTES } from "@/modules/auth/routes/authRoutes";
import { changeUiLanguageAsync } from "@/modules/auth/usecases/change-ui-language/ChangeUiLanguageAsync";
import { logOutAsync } from "@/modules/auth/usecases/log-out/LogOutAsync";
import { toUiLanguage } from "@/modules/auth/models/UiLanguage";

import { EmailSheet } from "./EmailSheet";
import { PhoneNumberSheet } from "./PhoneNumberSheet";

const chevron = (
  <ChevronRightIcon
    className="size-5 shrink-0 text-muted-foreground"
    aria-hidden="true"
  />
);

/** Ligne qui ouvre un choix (langue, thème) dans un menu. */
function ChoiceRow({
  icon,
  title,
  value,
  children,
}: {
  icon: LucideIcon;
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
            title={title}
            value={value}
            trailing={chevron}
          />
        </DropdownMenuTrigger>
        <DropdownMenuContent align="end">{children}</DropdownMenuContent>
      </DropdownMenu>
    </li>
  );
}

/**
 * Profil (PRD E20), en listes groupées comme les réglages d'un téléphone.
 * La langue suit le compte (UC-007a) ; le pays reste en lecture seule jusqu'à
 * UC-007b. L'e-mail s'ajoute et se confirme par lien (UC-008, UC-009) ; les
 * données viendront avec UC-010 et UC-011.
 */
export function ProfilePageView() {
  const { formatMessage, language, setLanguage } = useI18n();
  const { theme, setTheme } = useTheme();
  const comingSoon = formatMessage({ id: "common.comingSoon" });
  const notSet = formatMessage({ id: "pages.profile.notSet" });
  const { data: me } = useGetMeQuery();
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const [loggingOut, setLoggingOut] = useState(false);
  const [emailOpen, setEmailOpen] = useState(false);
  const [phoneOpen, setPhoneOpen] = useState(false);
  const countryName = useMemo(() => {
    const names = new Intl.DisplayNames([toUiLanguage(language)], {
      type: "region",
    });
    return me ? (names.of(me.countryCode) ?? me.countryCode) : "";
  }, [language, me]);

  /** UC-006 : seul ce téléphone est déconnecté ; ses données locales sont effacées, sauf la langue. */
  const logOut = async () => {
    setLoggingOut(true);
    await dispatch(logOutAsync());
    await persistor.purge();
    navigate(AUTH_ROUTES.base, { replace: true });
  };

  const languageLabel =
    LANGUAGE_OPTIONS.find(({ value }) => value === language)?.label ?? "";
  const themeOption = THEME_OPTIONS.find(({ value }) => value === theme);

  return (
    <section className="mx-auto w-full max-w-2xl space-y-6">
      <h1 className="sr-only">{formatMessage({ id: "nav.profile" })}</h1>

      <ListGroup title={formatMessage({ id: "pages.profile.preferences" })}>
        <ChoiceRow
          icon={LanguagesIcon}
          title={formatMessage({ id: "pages.profile.language" })}
          value={languageLabel}
        >
          <DropdownMenuRadioGroup
            value={language}
            onValueChange={(value: unknown) => {
              if (value !== "Fr" && value !== "En") return;
              // UC-007a : l'écran change tout de suite, le compte suit (R4 à R7).
              setLanguage(value);
              void dispatch(
                changeUiLanguageAsync({ uiLanguage: toUiLanguage(value) }),
              );
            }}
          >
            {LANGUAGE_OPTIONS.map(({ value, label, lang }) => (
              <DropdownMenuRadioItem
                key={value}
                value={value}
                lang={lang}
                closeOnClick
              >
                {label}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </ChoiceRow>

        <ChoiceRow
          icon={PaletteIcon}
          title={formatMessage({ id: "pages.profile.theme" })}
          value={themeOption ? formatMessage({ id: themeOption.labelId }) : ""}
        >
          <DropdownMenuRadioGroup
            value={theme}
            onValueChange={(value: unknown) => {
              if (isSupportedTheme(value)) setTheme(value);
            }}
          >
            {THEME_OPTIONS.map(({ value, labelId, icon: Icon }) => (
              <DropdownMenuRadioItem key={value} value={value} closeOnClick>
                <Icon aria-hidden="true" />
                {formatMessage({ id: labelId })}
              </DropdownMenuRadioItem>
            ))}
          </DropdownMenuRadioGroup>
        </ChoiceRow>
      </ListGroup>

      <ListGroup title={formatMessage({ id: "pages.profile.account" })}>
        <ListRow
          icon={GlobeIcon}
          title={formatMessage({ id: "pages.profile.country" })}
          value={countryName}
          disabled
        />
        {/* UC-012 : un compte sans numéro (Google) l'ajoute ici ; changer de numéro est un autre cas d'usage. */}
        <ListRow
          icon={PhoneIcon}
          title={formatMessage({ id: "pages.profile.phone" })}
          value={
            me?.phoneNumber ??
            (me ? formatMessage({ id: "pages.profile.phoneAdd" }) : notSet)
          }
          trailing={me && !me.phoneNumber ? chevron : undefined}
          onClick={() => setPhoneOpen(true)}
          disabled={!me || !!me.phoneNumber}
        />
        {/* UC-008 : ajouter un e-mail, ou renvoyer le lien tant qu'il n'est pas confirmé. */}
        <ListRow
          icon={MailIcon}
          title={formatMessage({ id: "pages.profile.email" })}
          description={
            me?.email && !me.emailVerified
              ? formatMessage({ id: "pages.profile.emailPending" })
              : undefined
          }
          value={
            me?.email ?? formatMessage({ id: "pages.profile.emailAdd" })
          }
          trailing={me && !me.emailVerified ? chevron : undefined}
          onClick={() => setEmailOpen(true)}
          disabled={!me || me.emailVerified}
        />
      </ListGroup>

      <ListGroup title={formatMessage({ id: "pages.profile.data" })}>
        <ListRow
          icon={DownloadIcon}
          title={formatMessage({ id: "pages.profile.export" })}
          description={comingSoon}
          disabled
        />
        <ListRow
          icon={Trash2Icon}
          tone="destructive"
          title={formatMessage({ id: "pages.profile.delete" })}
          description={formatMessage({ id: "pages.profile.deleteHint" })}
          disabled
        />
      </ListGroup>

      <ListGroup>
        <ListRow
          icon={LogOutIcon}
          tone="destructive"
          title={formatMessage({ id: "pages.profile.logOut" })}
          description={formatMessage({ id: "pages.profile.logOutHint" })}
          onClick={() => void logOut()}
          disabled={loggingOut}
        />
      </ListGroup>

      {/* Remonté à chaque ouverture : le formulaire repart de l'adresse en attente. */}
      <EmailSheet
        key={emailOpen ? "open" : "closed"}
        open={emailOpen}
        onOpenChange={setEmailOpen}
        pendingEmail={me?.emailVerified ? null : (me?.email ?? null)}
      />
      <PhoneNumberSheet
        key={phoneOpen ? "phone-open" : "phone-closed"}
        open={phoneOpen}
        onOpenChange={setPhoneOpen}
      />
    </section>
  );
}
