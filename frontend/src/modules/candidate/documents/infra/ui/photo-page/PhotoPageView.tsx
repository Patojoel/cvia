import { BrushIcon, CheckIcon, Trash2Icon, XIcon } from "lucide-react";
import { ActionError } from "@/components/feedback/ActionError";
import { PageLoader } from "@/components/feedback/Loaders";
import { AppShellActionBar } from "@/components/app-shell";
import { PortraitPhotoIllustration } from "@/components/illustrations";
import { Button } from "@/components/ui/button";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { QueryError } from "@/components/ui/query-error";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { useCreditPrice } from "@/modules/candidate/credits/infra/ui/credit-price/useCreditPrice";

import { CvPhotoImage } from "../components/CvPhotoImage";
import { PhotoCropper } from "./components/PhotoCropper";
import { PhotoPickers } from "./components/PhotoPickers";
import { usePhotoPage } from "./usePhotoPage";

/** UC-040 : la photo du CV, recadrée sur le téléphone ; la retouche (UC-046) part d'ici. */
export function PhotoPageView() {
  const { formatMessage } = useI18n();
  const creditPrice = useCreditPrice();
  const page = usePhotoPage();

  if (page.isError) {
    return (
      <QueryError
        error={page.queryError}
        onRetry={page.retry}
        isRetrying={page.isRetrying}
      />
    );
  }

  const pickers = <PhotoPickers onPick={page.pick} />;

  const error = (
    <ActionError message={page.errorMessage} onRetry={page.retryAction} />
  );

  if (page.cropper) {
    return (
      <section className="flex flex-1 flex-col gap-4">
        <div className="flex flex-col gap-2">
          <h2 className="text-xl">
            {formatMessage({ id: "documents.photo.heading" })}
          </h2>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "documents.photo.intro" })}
          </p>
        </div>
        <PhotoCropper
          source={page.cropper.source}
          crop={page.cropper.crop}
          onDrag={page.cropper.drag}
          onZoom={page.cropper.zoom}
        />
        {pickers}
        {error}
        <AppShellActionBar>
          <div className="flex w-full flex-col gap-2 md:w-auto md:flex-row">
            <Button
              type="button"
              size="lg"
              className="w-full md:w-auto md:px-8"
              pendingLabel={
                page.pending && formatMessage({ id: "loading.photoSave" })
              }
              onClick={page.save}
            >
              <CheckIcon aria-hidden="true" />
              {formatMessage({ id: "documents.photo.save" })}
            </Button>
            <Button
              type="button"
              size="lg"
              variant="ghost"
              className="w-full md:w-auto"
              disabled={page.pending}
              onClick={page.cropper.cancel}
            >
              <XIcon aria-hidden="true" />
              {formatMessage({ id: "documents.photo.cancel" })}
            </Button>
          </div>
        </AppShellActionBar>
      </section>
    );
  }

  return (
    <section className="flex flex-1 flex-col gap-4">
      {page.isLoading ? (
        <PageLoader label={formatMessage({ id: "loading.photo" })} />
      ) : page.photo && page.photoVersion ? (
        <>
          <CvPhotoImage
            variant="current"
            version={page.photoVersion}
            alt={formatMessage({ id: "documents.photo.current" })}
            className="mx-auto w-full max-w-xs rounded-2xl border"
          />
          {pickers}
          <ListGroup>
            <ListRow
              icon={BrushIcon}
              title={formatMessage({ id: "documents.photo.retouch" })}
              description={formatMessage({
                id: "documents.photo.retouchHint",
                values: { price: creditPrice(page.retouchCost).label },
              })}
              onClick={page.retouch}
            />
            <ListRow
              icon={Trash2Icon}
              tone="destructive"
              title={formatMessage({ id: "documents.photo.remove" })}
              pendingLabel={
                page.pending && formatMessage({ id: "loading.photoRemove" })
              }
              onClick={page.remove}
            />
          </ListGroup>
        </>
      ) : (
        <div className="flex flex-col items-center gap-3 surface px-4 py-4 text-center">
          <PortraitPhotoIllustration />
          <h2 className="text-lg font-medium">
            {formatMessage({ id: "documents.photo.emptyTitle" })}
          </h2>
          <p className="text-sm text-muted-foreground">
            {formatMessage({ id: "documents.photo.intro" })}
          </p>
          <div className="w-full">{pickers}</div>
        </div>
      )}

      <p className="text-center text-xs text-muted-foreground">
        {formatMessage({ id: "documents.photo.formats" })}
      </p>
      {error}
    </section>
  );
}
