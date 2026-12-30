import {
  HistoryIcon,
  RotateCcwIcon,
  SaveIcon,
  Trash2Icon,
  XIcon,
} from "lucide-react";
import { useId } from "react";

import { ActionError } from "@/components/feedback/ActionError";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import type { TailoredCvPageBehavior } from "../useTailoredCvPage";
import { TailoredCvPaper } from "./TailoredCvPaper";

/** Les feuilles du CV adapté : l'agrandir, le renommer, le supprimer, ses versions. */
export function TailoredCvSheets({ page }: { page: TailoredCvPageBehavior }) {
  return (
    <>
      <RenameSheet page={page} />
      <DeleteSheet
        remove={page.remove}
        pending={page.pending === "delete"}
        errorMessage={page.errorMessage}
        onRetry={page.retryAction}
      />
      <VersionsSheet page={page} />
      <PreviewSheet page={page} />
    </>
  );
}

/** Le CV en grand, sur téléphone : la vignette ne se lit pas. */
function PreviewSheet({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <Sheet open={page.preview.isOpen} onOpenChange={page.preview.setOpen}>
      <SheetContent
        side="bottom"
        className="mx-auto max-h-[92dvh] max-w-2xl rounded-t-3xl"
      >
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.tailored.previewLabel" })}
          </SheetTitle>
          <SheetDescription>{page.cv?.title}</SheetDescription>
        </SheetHeader>
        <div className="overflow-y-auto px-3 pb-6">
          <TailoredCvPaper page={page} />
        </div>
      </SheetContent>
    </Sheet>
  );
}

function RenameSheet({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const { rename } = page;
  const pending = page.pending === "rename";
  const inputId = useId();
  return (
    <Sheet open={rename.isOpen} onOpenChange={rename.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.tailored.renameTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.tailored.renameText" })}
          </SheetDescription>
        </SheetHeader>
        <form
          className="flex flex-col gap-3 px-4 pb-6"
          onSubmit={(event) => {
            event.preventDefault();
            rename.confirm();
          }}
        >
          <Field>
            <FieldLabel htmlFor={inputId}>
              {formatMessage({ id: "cvs.tailored.titleLabel" })}
            </FieldLabel>
            <Input
              id={inputId}
              value={rename.title}
              maxLength={rename.max}
              onChange={(event) => rename.setTitle(event.target.value)}
              aria-invalid={!rename.isValid}
            />
            <FieldDescription>
              {formatMessage({
                id: "cvs.tailored.titleHint",
                values: { max: rename.max },
              })}
            </FieldDescription>
          </Field>
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
          <Button
            type="submit"
            size="lg"
            disabled={!rename.isValid}
            pendingLabel={pending && formatMessage({ id: "loading.rename" })}
          >
            <SaveIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.renameConfirm" })}
          </Button>
        </form>
      </SheetContent>
    </Sheet>
  );
}

function DeleteSheet({
  remove,
  pending,
  errorMessage,
  onRetry,
}: {
  remove: TailoredCvPageBehavior["remove"];
  pending: boolean;
  errorMessage: string | null;
  onRetry?: () => void;
}) {
  const { formatMessage } = useI18n();
  return (
    <Sheet open={remove.isOpen} onOpenChange={remove.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.tailored.deleteTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.tailored.deleteText" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex flex-col gap-3 px-4 pb-6">
          <ActionError message={errorMessage} onRetry={onRetry} />
          <Button
            type="button"
            size="lg"
            variant="destructive"
            pendingLabel={pending && formatMessage({ id: "loading.delete" })}
            onClick={remove.confirm}
          >
            <Trash2Icon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.deleteConfirm" })}
          </Button>
          <Button
            type="button"
            size="lg"
            variant="outline"
            onClick={() => remove.setOpen(false)}
          >
            <XIcon aria-hidden="true" />
            {formatMessage({ id: "cvs.tailored.deleteCancel" })}
          </Button>
        </div>
      </SheetContent>
    </Sheet>
  );
}

function VersionsSheet({ page }: { page: TailoredCvPageBehavior }) {
  const { formatMessage } = useI18n();
  const sheet = page.versions;
  return (
    <Sheet open={sheet.isOpen} onOpenChange={sheet.setOpen}>
      <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
        <SheetHeader>
          <SheetTitle>
            {formatMessage({ id: "cvs.versions.cvTitle" })}
          </SheetTitle>
          <SheetDescription>
            {formatMessage({ id: "cvs.versions.text" })}
          </SheetDescription>
        </SheetHeader>
        <div className="flex max-h-[60vh] flex-col gap-2 overflow-y-auto px-4 pb-6">
          {sheet.isLoading && (
            <BlockLoader label={formatMessage({ id: "loading.versions" })} />
          )}
          <ActionError message={page.errorMessage} onRetry={page.retryAction} />
          <ul className="flex flex-col divide-y rounded-xl border">
            {sheet.rows.map((row, index) => (
              <li
                key={row.id}
                className="flex min-h-14 items-center gap-3 px-3 py-2"
              >
                <HistoryIcon
                  className="size-5 shrink-0 text-muted-foreground"
                  aria-hidden="true"
                />
                <span className="flex flex-1 flex-col text-sm">
                  <span className="font-medium">
                    {formatMessage({ id: `cvs.versions.reason.${row.reason}` })}
                  </span>
                  <span className="text-muted-foreground">
                    {index === 0
                      ? formatMessage({
                          id: "cvs.versions.current",
                          values: { date: row.date },
                        })
                      : row.date}
                  </span>
                </span>
                {row.canRestore && (
                  <Button
                    variant="outline"
                    disabled={page.pending !== null}
                    pendingLabel={
                      sheet.restoringId === row.id &&
                      formatMessage({ id: "loading.restore" })
                    }
                    onClick={() => sheet.restore(row.id)}
                  >
                    <RotateCcwIcon aria-hidden="true" />
                    {formatMessage({ id: "cvs.versions.restore" })}
                  </Button>
                )}
              </li>
            ))}
          </ul>
        </div>
      </SheetContent>
    </Sheet>
  );
}
