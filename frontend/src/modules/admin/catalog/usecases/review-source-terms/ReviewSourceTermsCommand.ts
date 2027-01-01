import type { SourceTerms } from "../../models/SourceControl";

export interface ReviewSourceTermsCommand {
  sourceId: string;
  version: number;
  terms: SourceTerms;
}
