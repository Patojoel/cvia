/** UC-110 : mettre le site en ligne, ou changer ses réglages. */
export interface PublishSiteCommand {
  address: string;
  showsPhone: boolean;
  isListed: boolean;
  /**
   * Mise en ligne, ou réglages d'un portfolio déjà en ligne ; pour l'annonce.
   * `journey` : la fin du parcours guidé, dont l'écran dit déjà « en ligne ».
   */
  intent: "publish" | "settings" | "journey";
}
