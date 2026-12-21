import type { StatusReadGateway } from "../../gateway/read/StatusReadGateway";
import { StatusFactory } from "../../infra/repo/factory/StatusFactory";
import type { GetApiStatusResponse } from "../../usecases/get/GetApiStatusResponse";

const NOW = new Date("2026-12-20T10:00:00.000Z");

/** Fake écrit à la main (pas de mock de module, CLAUDE.md). */
export class FakeStatusReadGateway implements StatusReadGateway {
  calls = 0;

  constructor(
    private readonly answer: () => Promise<string> = async () => "Healthy",
  ) {}

  async getStatus(): Promise<GetApiStatusResponse> {
    this.calls += 1;
    return StatusFactory.fromHealth(await this.answer(), NOW);
  }
}
