import { emptyCvDocument } from "@/modules/candidate/cvs/models/CvDocument";
import { DEFAULT_CV_STYLE } from "@/modules/candidate/documents/models/CvStyle";

import type { PublicPagesReadGateway } from "../../gateway/read/PublicPagesReadGateway";
import type { PublicPage } from "../../models/PublicPage";

export class FakePublicPagesReadGateway implements PublicPagesReadGateway {
  failure: Error | null = null;
  tokens: string[] = [];

  async getPublicPage(token: string): Promise<PublicPage> {
    this.tokens.push(token);
    if (this.failure) throw this.failure;
    return {
      language: "en",
      photoUrl: null,
      document: emptyCvDocument(),
      template: "classic",
      format: "africa_fr",
      style: DEFAULT_CV_STYLE,
      pdfUrl: "/document.pdf",
    };
  }
}
