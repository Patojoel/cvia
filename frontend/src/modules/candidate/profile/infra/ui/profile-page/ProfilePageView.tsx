import {
  CoinsIcon,
  DownloadIcon,
  GlobeIcon,
  KeyRoundIcon,
  LanguagesIcon,
  LogOutIcon,
  MailIcon,
  PaletteIcon,
  PhoneIcon,
  ShieldIcon,
  Trash2Icon,
} from "lucide-react";
import { Link } from "react-router-dom";

import { APP_ROUTES } from "@/app/router/appRoutes";
import {
  DropdownMenuRadioGroup,
  DropdownMenuRadioItem,
} from "@/components/ui/dropdown-menu";
import { ActionError } from "@/components/feedback/ActionError";
import { Alert, AlertDescription } from "@/components/ui/alert";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import {
  ListGroup,
  ListRow,
  ListRowBody,
  listRowClassName,
} from "@/components/ui/list-group";
import { THEME_OPTIONS } from "@/components/ui/theme-toggle";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { authErrorMessage } from "@/modules/auth/infra/ui/authErrorMessage";
import { AlertsRow } from "@/modules/candidate/alerts/infra/ui/alert-entry/AlertsRow";
import { ReferralRow } from "@/modules/candidate/referral/infra/ui/referral-entry/ReferralRow";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { DeleteAccountSheet } from "../delete-account-sheet/DeleteAccountSheet";
import { EmailSheet } from "../email-sheet/EmailSheet";
import { PhoneNumberSheet } from "../phone-number-sheet/PhoneNumberSheet";
import { ChoiceRow, RowChevron } from "./components/ChoiceRow";
import { useProfilePage } from "./useProfilePage";

/**
 * Profil (PRD E20), en listes groupées comme les réglages d'un téléphone.
 * La langue suit le compte (UC-007a), le pays se change parmi les pays
 * ouverts (UC-007b). L'e-mail s'ajoute et se confirme par lien (UC-008,
 * UC-009), Google se lie (UC-013) et le compte se supprime (UC-010).
 */
export function ProfilePageView() {
  const { formatMessage } = useI18n();
  const page = useProfilePage();
  const { account } = page;
  const notSet = formatMessage({ id: "pages.profile.notSet" });

  return (
    <section className="mx-auto w-full max-w-2xl space-y-3">
      <ActionError
        message={
          page.notice?.tone === "error" &&
          authErrorMessage(page.notice.error, formatMessage)
        }
        onRetry={page.retry}
      />
      {page.notice?.tone === "success" && (
        <Alert role="status">
          <AlertDescription>
            {formatMessage({ id: page.notice.id })}
          </AlertDescription>
        </Alert>
      )}

      {/* Sur mobile, les crédits n'ont pas d'onglet : ils s'ouvrent d'ici et depuis l'accueil. */}
      <ListGroup>
        <li className="border-b">
          <Link to={candidatePaths.credits} className={listRowClassName}>
            <ListRowBody
              icon={CoinsIcon}
              iconTone="gold"
              title={formatMessage({ id: "nav.credits" })}
              description={formatMessage({ id: "pages.profile.creditsHint" })}
              value={page.balance}
              trailing={<RowChevron />}
            />
          </Link>
        </li>
        <ReferralRow />
        <AlertsRow />
        {account.isAdmin ? (
          <li className="border-t">
            <Link to={APP_ROUTES.admin} className={listRowClassName}>
              <ListRowBody
                icon={ShieldIcon}
                iconTone="blue"
                title={formatMessage({ id: "nav.admin" })}
                trailing={<RowChevron />}
              />
            </Link>
          </li>
        ) : null}
      </ListGroup>

      <ListGroup title={formatMessage({ id: "pages.profile.preferences" })}>
        <ChoiceRow
          icon={LanguagesIcon}
          iconTone="blue"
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
          iconTone="orange"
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
        {/* UC-007b : un choix seulement s'il existe un autre pays ouvert. */}
        {account.canChangeCountry ? (
          <ChoiceRow
            icon={GlobeIcon}
            iconTone="teal"
            title={formatMessage({ id: "pages.profile.country" })}
            value={account.country}
          >
            <DropdownMenuRadioGroup
              value={account.countryCode}
              onValueChange={page.chooseCountry}
            >
              {account.countryOptions.map(({ code, label }) => (
                <DropdownMenuRadioItem key={code} value={code} closeOnClick>
                  {label}
                </DropdownMenuRadioItem>
              ))}
            </DropdownMenuRadioGroup>
          </ChoiceRow>
        ) : (
          <ListRow
            icon={GlobeIcon}
            iconTone="teal"
            title={formatMessage({ id: "pages.profile.country" })}
            value={account.country}
            disabled
          />
        )}
        {/* UC-012 : un compte sans numéro (Google) l'ajoute ici ; changer de numéro est un autre cas d'usage. */}
        <ListRow
          icon={PhoneIcon}
          iconTone="green"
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
          iconTone="purple"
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
        {/* UC-013 : lier un compte Google pour s'y connecter aussi. */}
        <ListRow
          icon={KeyRoundIcon}
          iconTone="gold"
          title={formatMessage({ id: "pages.profile.google" })}
          value={
            account.isLoaded
              ? formatMessage({
                  id: account.hasGoogle
                    ? "pages.profile.googleLinked"
                    : "pages.profile.googleLink",
                })
              : notSet
          }
          trailing={account.canLinkGoogle ? <RowChevron /> : undefined}
          onClick={page.linkGoogle}
          disabled={!account.canLinkGoogle}
        />
      </ListGroup>

      <ListGroup title={formatMessage({ id: "pages.profile.data" })}>
        <ListRow
          icon={DownloadIcon}
          iconTone="blue"
          title={formatMessage({ id: "pages.profile.export" })}
          description={formatMessage({ id: "pages.profile.exportHint" })}
          pendingLabel={
            page.exporting && formatMessage({ id: "loading.export" })
          }
          onClick={page.exportData}
          disabled={!account.isLoaded}
        />
        <ListRow
          icon={Trash2Icon}
          tone="destructive"
          title={formatMessage({ id: "pages.profile.delete" })}
          description={formatMessage({ id: "pages.profile.deleteHint" })}
          onClick={() => page.deleteSheet.setOpen(true)}
          disabled={!account.isLoaded}
        />
        <ListRow
          icon={LogOutIcon}
          tone="destructive"
          title={formatMessage({
            id: page.loggingOut ? "loading.logOut" : "pages.profile.logOut",
          })}
          description={formatMessage({ id: "pages.profile.logOutHint" })}
          onClick={page.logOut}
          disabled={page.loggingOut}
        />
      </ListGroup>

      {/* Condition de réutilisation d'ESCO, d'où vient notre liste de métiers (UC-121 R2). */}
      <p className="px-1 text-xs text-muted-foreground">
        {formatMessage({ id: "pages.profile.esco" })}
      </p>

      {/* Remonté à chaque ouverture : le formulaire repart de l'adresse en attente. */}
      <EmailSheet
        key={page.emailSheet.open ? "open" : "closed"}
        open={page.emailSheet.open}
        onOpenChange={page.emailSheet.setOpen}
        pendingEmail={account.pendingEmail}
      />
      <DeleteAccountSheet
        key={page.deleteSheet.open ? "delete-open" : "delete-closed"}
        open={page.deleteSheet.open}
        onOpenChange={page.deleteSheet.setOpen}
        me={page.me}
      />
      <PhoneNumberSheet
        key={page.phoneSheet.open ? "phone-open" : "phone-closed"}
        open={page.phoneSheet.open}
        onOpenChange={page.phoneSheet.setOpen}
      />
    </section>
  );
}
