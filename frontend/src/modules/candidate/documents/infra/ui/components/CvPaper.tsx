import { useCallback } from "react";

import type { CvPhotoVariant } from "../../../models/CvPhoto";
import { CvPhotoImage } from "./CvPhotoImage";
import { CvSheet, type CvSheetProps } from "./CvSheet";

export interface CvPaperProps extends Omit<CvSheetProps, "photo"> {
  /** La version de la photo (voir `photoVersion`), ou null sans photo. */
  photoVersion: string | null;
  /** La photo montrée : celle choisie (`current`), ou l'une des deux pour comparer. */
  photoVariant?: CvPhotoVariant;
}

/** La feuille du CV du candidat, avec sa photo lue par son compte. */
export function CvPaper({
  photoVersion,
  photoVariant = "current",
  ...sheet
}: CvPaperProps) {
  const photo = useCallback(
    (className: string) => (
      <CvPhotoImage
        variant={photoVariant}
        version={photoVersion!}
        alt=""
        className={className}
      />
    ),
    [photoVariant, photoVersion],
  );
  return <CvSheet {...sheet} photo={photoVersion ? photo : null} />;
}
