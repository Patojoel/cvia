import { UserRoundIcon } from "lucide-react";

import { Skeleton } from "@/components/ui/skeleton";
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
  const image = useGetMyCvPhotoImageQuery({ variant, version });
  if (image.isLoading)
    return <Skeleton className={cn("aspect-square", className)} />;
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
