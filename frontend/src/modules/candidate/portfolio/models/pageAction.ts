import { publishBlocker } from "./Portfolio";

/** L'action principale de « Mon portfolio », selon ce qu'il reste à faire. */
export const pageAction = ({
  hasCv,
  projectCount,
  isOnline,
}: {
  hasCv: boolean;
  projectCount: number;
  isOnline: boolean;
}): "cv" | "project" | "publish" | "share" =>
  isOnline ? "share" : (publishBlocker(hasCv, projectCount) ?? "publish");
