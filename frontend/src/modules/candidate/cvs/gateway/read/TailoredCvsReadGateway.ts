import type { CoverLetter } from "../../models/CoverLetter";
import type { CvVersion } from "../../models/CvVersion";
import type { OfferComparison } from "../../models/OfferComparison";
import type { TailoredCvScore } from "../../models/scores";
import type { TailoredCv, TailoredCvCard } from "../../models/TailoredCv";

/** Port de lecture des CV adaptés, de leurs versions et de leur lettre : `HttpTailoredCvsReadGateway`, ou un fake en test. */
export interface TailoredCvsReadGateway {
  getMyTailoredCv(
    tailoredCvId: string,
    signal?: AbortSignal,
  ): Promise<TailoredCv>;
  /** UC-061 R1 : les plus récents en haut. */
  listMyTailoredCvs(signal?: AbortSignal): Promise<TailoredCvCard[]>;
  /** UC-062 : 404 `COVER_LETTER_NOT_FOUND` tant qu'aucune lettre n'a été demandée. */
  getMyCoverLetter(
    tailoredCvId: string,
    signal?: AbortSignal,
  ): Promise<CoverLetter>;
  /** UC-065 (CV) et UC-062 R8 (lettre) : 20 au plus, les plus récentes en haut. */
  listMyVersions(
    tailoredCvId: string,
    letter: boolean,
    signal?: AbortSignal,
  ): Promise<CvVersion[]>;
  /** UC-067 R1 : les CV adaptés que le CV global changerait. */
  listMyTailoredCvUpdates(signal?: AbortSignal): Promise<TailoredCvCard[]>;
  /** UC-094 : le score avant et après, et où en est son calcul. */
  getMyTailoredCvScore(
    tailoredCvId: string,
    signal?: AbortSignal,
  ): Promise<TailoredCvScore>;
  /** UC-068 : 404 `GLOBAL_CV_NOT_FOUND` sans CV global. */
  getMyOfferComparison(
    offerId: string,
    signal?: AbortSignal,
  ): Promise<OfferComparison>;
}
