import {
  DownloadIcon,
  GlobeIcon,
  LanguagesIcon,
  LogOutIcon,
  MailIcon,
  PaletteIcon,
  PhoneIcon,
  Trash2Icon,
} from "lucide-react";

import {
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
} from "@/components/ui/dropdown-menu";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { THEME_OPTIONS } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { EmailSheet } from "../email-sheet/EmailSheet";
import { PhoneNumberSheet } from "../phone-number-sheet/PhoneNumberSheet";
import { ChoiceRow, RowChevron } from "./components/ChoiceRow";
import { useProfilePage } from "./useProfilePage";

/**
 * Profil (PRD E20), en listes groupées comme les réglages d'un téléphone.
 * La langue suit le compte (UC-007a) ; le pays reste en lecture seule jusqu'à
 * UC-007b. L'e-mail s'ajoute et se confirme par lien (UC-008, UC-009) ; les
 * données viendront avec UC-010 et UC-011.
 */
export function ProfilePageView() {
  const { formatMessage } = useI18n();
  const page = useProfilePage();
  const { account } = page;
  const comingSoon = formatMessage({ id: "common.comingSoon" });
  const notSet = formatMessage({ id: "pages.profile.notSet" });

  return (
    <section className="mx-auto w-full max-w-2xl space-y-6">
      <h1 className="sr-only">{formatMessage({ id: "nav.profile" })}</h1>

      <ListGroup title={formatMessage({ id: "pages.profile.preferences" })}>
        <ChoiceRow
          icon={LanguagesIcon}
          title={formatMessage({ id: "pages.profile.language" })}
          value={page.languageLabel}
        >
          <DropdownMenuRadioGroup
            value={page.language}
            onValueChange={page.chooseLanguage}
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
          value={
            page.themeLabelId ? formatMessage({ id: page.themeLabelId }) : ""
          }
        >
          <DropdownMenuRadioGroup
            value={page.theme}
            onValueChange={page.chooseTheme}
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
          value={account.country}
          disabled
        />
        {/* UC-012 : un compte sans numéro (Google) l'ajoute ici ; changer de numéro est un autre cas d'usage. */}
        <ListRow
          icon={PhoneIcon}
          title={formatMessage({ id: "pages.profile.phone" })}
          value={
            account.phoneNumber ??
            (account.isLoaded
              ? formatMessage({ id: "pages.profile.phoneAdd" })
              : notSet)
          }
          trailing={account.canAddPhoneNumber ? <RowChevron /> : undefined}
          onClick={() => page.phoneSheet.setOpen(true)}
          disabled={!account.canAddPhoneNumber}
        />
        {/* UC-008 : ajouter un e-mail, ou renvoyer le lien tant qu'il n'est pas confirmé. */}
        <ListRow
          icon={MailIcon}
          title={formatMessage({ id: "pages.profile.email" })}
          description={
            account.isEmailPending
              ? formatMessage({ id: "pages.profile.emailPending" })
              : undefined
          }
          value={
            account.email ?? formatMessage({ id: "pages.profile.emailAdd" })
          }
          trailing={account.canChangeEmail ? <RowChevron /> : undefined}
          onClick={() => page.emailSheet.setOpen(true)}
          disabled={!account.canChangeEmail}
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
          onClick={page.logOut}
          disabled={page.loggingOut}
        />
      </ListGroup>

      {/* Remonté à chaque ouverture : le formulaire repart de l'adresse en attente. */}
      <EmailSheet
        key={page.emailSheet.open ? "open" : "closed"}
        open={page.emailSheet.open}
        onOpenChange={page.emailSheet.setOpen}
        pendingEmail={account.pendingEmail}
      />
      <PhoneNumberSheet
        key={page.phoneSheet.open ? "phone-open" : "phone-closed"}
        open={page.phoneSheet.open}
        onOpenChange={page.phoneSheet.setOpen}
      />
    </section>
  );
}
