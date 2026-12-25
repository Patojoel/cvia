import type { BillingReadGateway } from "../../gateway/read/BillingReadGateway";
import type { BillingWriteGateway } from "../../gateway/write/BillingWriteGateway";
import type { CountryPacks } from "../../models/AdminCreditPack";
import type {
  CountryPaymentMethods,
  CountrySettings,
} from "../../models/CountrySettings";

export const CAMEROON: CountrySettings = {
  code: "CM",
  isActive: true,
  defaultLanguage: "fr",
  languageVersion: 0,
  currency: "XAF",
  welcomeBonusCredits: 5,
  billingVersion: 3,
  minorPerUsd: 600,
  rateVersion: 0,
};

export class FakeBillingReadGateway implements BillingReadGateway {
  countries: CountrySettings[] = [CAMEROON];
  packs: CountryPacks = {
    currency: "XAF",
    version: 3,
    featuredPackId: null,
    packs: [],
  };
  methods: CountryPaymentMethods = { version: 3, methods: [] };
  calls = { countries: 0, packs: 0, methods: 0 };

  async listCountrySettings() {
    this.calls.countries += 1;
    return this.countries;
  }

  async getCountryPacks() {
    this.calls.packs += 1;
    return this.packs;
  }

  async getCountryPaymentMethods() {
    this.calls.methods += 1;
    return this.methods;
  }
}

export class FakeBillingWriteGateway implements BillingWriteGateway {
  /** Chaque écriture reçue : son nom et sa commande. */
  writes: { name: string; command: object }[] = [];
  failure: Error | null = null;

  addPack = (command: object) => this.write("addPack", command);
  revisePack = (command: object) => this.write("revisePack", command);
  featurePack = (command: object) => this.write("featurePack", command);
  setPackSale = (command: object) => this.write("setPackSale", command);
  setPaymentMethodOpen = (command: object) =>
    this.write("setPaymentMethodOpen", command);
  setWelcomeBonus = (command: object) => this.write("setWelcomeBonus", command);
  setDefaultLanguage = (command: object) =>
    this.write("setDefaultLanguage", command);
  setUsdRate = (command: object) => this.write("setUsdRate", command);

  private async write(name: string, command: object) {
    this.writes.push({ name, command });
    if (this.failure) throw this.failure;
  }
}
