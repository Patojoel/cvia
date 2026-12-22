/** UC-032 : le texte à reformuler ; compris dans le prix du parcours. */
export interface RewriteTextCommand {
  text: string;
  kind: "summary" | "missions";
  language: "fr" | "en";
}
