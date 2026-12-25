/** UC-101 R5 : une image déjà réduite ; le même id renvoyé ne l'ajoute qu'une fois. */
export interface AddPortfolioImageCommand {
  projectId: string;
  imageId: string;
  image: Blob;
}
