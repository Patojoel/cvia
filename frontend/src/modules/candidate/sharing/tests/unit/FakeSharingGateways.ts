import type { SharingReadGateway } from "../../gateway/read/SharingReadGateway";
import type { SharingWriteGateway } from "../../gateway/write/SharingWriteGateway";
import type { PublicLink } from "../../models/PublicLink";

export class FakeSharingReadGateway implements SharingReadGateway {
  links: PublicLink[] = [];
  calls = 0;

  async listMyPublicLinks() {
    this.calls += 1;
    return this.links;
  }
}

export class FakeSharingWriteGateway implements SharingWriteGateway {
  calls: unknown[] = [];

  async savePublicLink(command: { linkId: string; showsPhone: boolean }) {
    this.calls.push(command);
    return {
      id: command.linkId,
      token: "t".repeat(22),
      showsPhone: command.showsPhone,
    };
  }

  async closePublicLink(command: unknown) {
    this.calls.push(command);
  }
}
