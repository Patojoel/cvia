import { UserRoundIcon } from "lucide-react";

import { MascotFace } from "@/components/mascot";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import type { CvPhotoVariant } from "../../../models/CvPhoto";
import { useGetMyCvPhotoImageQuery } from "../../api/documentsApi";

/**
 * Une image de la photo du CV. `version` (l'heure d'envoi, plus l'état de la
 * retouche) fait relire l'image quand la photo change.
 */
export function CvPhotoImage({
  variant,
  version,
  alt,
  className,
}: {
  variant: CvPhotoVariant;
  version: string;
  alt: string;
  className?: string;
}) {
  const { formatMessage } = useI18n();
  const image = useGetMyCvPhotoImageQuery({ variant, version });
  if (image.isLoading)
    return (
      <span
        role="status"
        className={cn(
          "flex aspect-square items-center justify-center bg-muted",
          className,
        )}
      >
        <MascotFace className="size-3/5 max-w-20" />
        <span className="sr-only">
          {formatMessage({ id: "loading.photo" })}
        </span>
      </span>
    );
  if (!image.data)
    return (
      <span
        className={cn(
          "flex aspect-square items-center justify-center bg-muted text-muted-foreground",
          className,
        )}
      >
        <UserRoundIcon className="size-6" aria-hidden="true" />
      </span>
    );
  return (
    <img
      src={image.data}
      alt={alt}
      className={cn("aspect-square object-cover", className)}
    />
  );
}
