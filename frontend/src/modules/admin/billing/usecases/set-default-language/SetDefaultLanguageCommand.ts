export interface SetDefaultLanguageCommand {
  countryCode: string;
  language: "fr" | "en";
  version: number;
}
