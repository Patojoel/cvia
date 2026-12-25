export interface ActivatePromptVersionCommand {
  prompt: string;
  /** Une version livrée, ex. `cv-assistant/v8`. */
  activeVersion: string;
  /** Le choix lu par l'admin : refusé s'il a changé entre-temps (RC5). */
  version: number;
}
