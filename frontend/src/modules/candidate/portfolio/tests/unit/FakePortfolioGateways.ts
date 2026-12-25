import type { PortfolioReadGateway } from "../../gateway/read/PortfolioReadGateway";
import type { PortfolioWriteGateway } from "../../gateway/write/PortfolioWriteGateway";
import type { Portfolio } from "../../models/Portfolio";
import type { ProjectDescription } from "../../models/ProjectDescription";

export const aPortfolio = (overrides: Partial<Portfolio> = {}): Portfolio => ({
  template: "general",
  intro: "",
  projects: [],
  isSaved: false,
  ...overrides,
});

export class FakePortfolioReadGateway implements PortfolioReadGateway {
  portfolio = aPortfolio();
  description: ProjectDescription = {
    id: "d1",
    status: "ready",
    errorCode: null,
    text: "Texte proposé",
  };
  portfolioCalls = 0;

  async getMyPortfolio() {
    this.portfolioCalls += 1;
    return this.portfolio;
  }

  async getMyProjectDescription() {
    return this.description;
  }
}

export class FakePortfolioWriteGateway implements PortfolioWriteGateway {
  calls: unknown[] = [];
  failure: Error | null = null;

  private record(call: unknown) {
    if (this.failure) throw this.failure;
    this.calls.push(call);
  }

  async savePortfolio(command: unknown) {
    this.record(command);
  }
  async saveProject(command: unknown) {
    this.record(command);
  }
  async deleteProject(command: unknown) {
    this.record(command);
  }
  async addImage(command: unknown) {
    this.record(command);
  }
  async deleteImage(command: unknown) {
    this.record(command);
  }
  async requestDescription(command: { descriptionId: string }) {
    this.record(command);
    return { descriptionId: command.descriptionId, jobId: "j1", credits: 1 };
  }
}
