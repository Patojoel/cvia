import {
  CheckIcon,
  CopyIcon,
  FileTextIcon,
  MessageCircleIcon,
  Trash2Icon,
} from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { MascotFace } from "@/components/mascot";
import {
  Accordion,
  AccordionContent,
  AccordionItem,
  AccordionTrigger,
} from "@/components/ui/accordion";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import {
  InputGroup,
  InputGroupAddon,
  InputGroupInput,
} from "@/components/ui/input-group";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { Switch } from "@/components/ui/switch";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { QrCard } from "@/modules/candidate/sharing/infra/ui/share-link/components/QrCard";

import type { SiteAddressBehavior } from "./useSiteAddress";

type Props = { address: SiteAddressBehavior };

/** La fenêtre « Adresse » ; une fois gardée, on revient à la page. */
export function AddressPanel({
  address,
  onSaved,
}: Props & { onSaved: () => void }) {
  const { formatMessage } = useI18n();

  return (
    <>
      <AddressField address={address} />
      <Settings address={address} />
      <ActionError
        message={!address.isAsking && address.errorMessage}
        onRetry={
          address.retry &&
          (() => void address.retry?.().then((close) => close && onSaved()))
        }
      />
      <Button
        type="button"
        size="lg"
        className="shrink-0"
        disabled={!address.canPublish}
        pendingLabel={
          address.phase === "sending" && formatMessage({ id: "loading.save" })
        }
        onClick={() =>
          void address.saveSettings().then((ok) => ok && onSaved())
        }
      >
        <CheckIcon aria-hidden="true" />
        {formatMessage({ id: "portfolio.address.save" })}
      </Button>
      {address.isOnline ? (
        <OnlineActions address={address} />
      ) : (
        <p className="text-center text-sm text-muted-foreground">
          {formatMessage({ id: "portfolio.address.offline" })}
        </p>
      )}
    </>
  );
}

function AddressField({ address }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  const { status } = address;
  const isRefused = status.kind === "taken";
  const suggestion = status.kind === "taken" ? status.suggestion : null;

  return (
    <div className="flex flex-col gap-1">
      <Field invalid={isRefused}>
        <FieldLabel htmlFor={id}>
          {formatMessage({ id: "portfolio.address.label" })}
        </FieldLabel>
        <InputGroup>
          <InputGroupAddon variant="muted">/portfolio/</InputGroupAddon>
          <InputGroupInput
            id={id}
            value={address.input}
            maxLength={address.maxLength}
            autoCapitalize="none"
            autoComplete="off"
            spellCheck={false}
            aria-invalid={isRefused}
            aria-describedby={`${id}-hint ${id}-status`}
            onChange={(event) => address.changeAddress(event.target.value)}
          />
        </InputGroup>
      </Field>
      <p id={`${id}-hint`} className="text-xs text-muted-foreground">
        {formatMessage({ id: "portfolio.address.hint" })}
      </p>
      <p className="text-sm wrap-anywhere select-all">{address.shownUrl}</p>
      <p
        id={`${id}-status`}
        role="status"
        className="flex min-h-6 items-center gap-1 text-sm font-medium"
      >
        {status.kind === "checking" ? (
          <>
            <MascotFace />
            {formatMessage({ id: "loading.addressCheck" })}
          </>
        ) : (
          formatMessage({ id: `portfolio.address.${status.kind}` })
        )}
      </p>
      {suggestion && (
        <Button
          type="button"
          variant="outline"
          className="h-auto min-h-11 break-all whitespace-normal"
          onClick={() => address.changeAddress(suggestion)}
        >
          <CheckIcon aria-hidden="true" />
          {formatMessage({
            id: "portfolio.address.use",
            values: { address: suggestion },
          })}
        </Button>
      )}
      {address.changesAddress && (
        <p className="text-sm">
          {formatMessage({ id: "portfolio.address.changeWarning" })}
        </p>
      )}
    </div>
  );
}

function Settings({ address }: Props) {
  const { formatMessage } = useI18n();
  const id = useId();
  const rows = [
    {
      key: "phone",
      title: formatMessage({ id: "portfolio.address.whatsappButton" }),
      hint: formatMessage({
        id: address.hasPhone
          ? "portfolio.address.whatsappHint"
          : "portfolio.address.noPhone",
      }),
      checked: address.showsPhone && address.hasPhone,
      disabled: !address.hasPhone,
      change: address.changePhone,
    },
    {
      key: "google",
      title: formatMessage({ id: "portfolio.address.google" }),
      hint: formatMessage({ id: "portfolio.address.googleHint" }),
      checked: address.isListed,
      disabled: false,
      change: address.changeListed,
    },
  ];

  return (
    <>
      <div className="surface flex shrink-0 flex-col px-3">
        {rows.map((row) => (
          <label
            key={row.key}
            className="flex min-h-16 items-center justify-between gap-3 py-2 not-last:border-b"
          >
            <span className="flex min-w-0 flex-col">
              <span id={`${id}-${row.key}`} className="font-medium">
                {row.title}
              </span>
              <span
                id={`${id}-${row.key}-hint`}
                className="text-xs text-muted-foreground"
              >
                {row.hint}
              </span>
            </span>
            <Switch
              aria-labelledby={`${id}-${row.key}`}
              aria-describedby={`${id}-${row.key}-hint`}
              checked={row.checked}
              disabled={row.disabled}
              onCheckedChange={row.change}
            />
          </label>
        ))}
      </div>
      <Accordion className="shrink-0">
        <AccordionItem value="exposure">
          <AccordionTrigger>
            {formatMessage({ id: "portfolio.address.exposure" })}
          </AccordionTrigger>
          <AccordionContent className="flex flex-col gap-2">
            <p>{formatMessage({ id: "portfolio.address.always" })}</p>
            <p>{formatMessage({ id: "portfolio.address.never" })}</p>
          </AccordionContent>
        </AccordionItem>
      </Accordion>
    </>
  );
}

/** Ce qui n'a de sens que pour un portfolio en ligne. */
function OnlineActions({ address }: Props) {
  const { formatMessage } = useI18n();

  return (
    <>
      <ListGroup className="shrink-0">
        <ListRow
          icon={CopyIcon}
          title={formatMessage({ id: "portfolio.address.copy" })}
          onClick={address.copy}
        />
        <ListRow
          icon={MessageCircleIcon}
          title={formatMessage({ id: "portfolio.address.share" })}
          onClick={address.share}
        />
        {address.canAddToCv && (
          <ListRow
            icon={FileTextIcon}
            title={formatMessage({ id: "portfolio.address.addToCv" })}
            pendingLabel={
              address.isAdding && formatMessage({ id: "loading.save" })
            }
            onClick={address.addToCv}
          />
        )}
      </ListGroup>
      <QrCard url={address.url} />
      {address.isAsking ? (
        <div className="surface flex flex-col gap-2 p-3">
          <h3 className="font-semibold">
            {formatMessage({ id: "portfolio.address.removeTitle" })}
          </h3>
          <p className="text-sm">
            {formatMessage({ id: "portfolio.address.removeText" })}
          </p>
          <ActionError
            message={address.errorMessage}
            onRetry={address.retry && (() => void address.retry?.())}
          />
          <Button
            type="button"
            size="lg"
            variant="destructive"
            pendingLabel={
              address.isRemoving && formatMessage({ id: "loading.delete" })
            }
            onClick={address.remove}
          >
            {formatMessage({ id: "portfolio.address.removeConfirm" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            autoFocus
            onClick={address.keepOnline}
          >
            {formatMessage({ id: "portfolio.address.keep" })}
          </Button>
        </div>
      ) : (
        <Button
          type="button"
          variant="ghost"
          className="shrink-0 text-destructive"
          onClick={address.askRemove}
        >
          <Trash2Icon aria-hidden="true" />
          {formatMessage({ id: "portfolio.address.remove" })}
        </Button>
      )}
    </>
  );
}
