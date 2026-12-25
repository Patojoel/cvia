import type { PublicPagesReadGateway } from "../../gateway/read/PublicPagesReadGateway";
import type { PublicPage } from "../../models/PublicPage";

export class FakePublicPagesReadGateway implements PublicPagesReadGateway {
  failure: Error | null = null;
  tokens: string[] = [];

  async getPublicPage(token: string): Promise<PublicPage> {
    this.tokens.push(token);
    if (this.failure) throw this.failure;
    return {
      kind: "portfolio",
      language: "en",
      photoUrl: null,
      template: "developer",
      identity: {
        fullName: "Awa",
        headline: "Developer",
        city: "Douala",
        email: "awa@example.com",
        phone: "",
      },
      intro: "",
      skills: [],
      projects: [],
    };
  }
}
