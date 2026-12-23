/** UC-050 à UC-052 : l'offre donnée par son texte, sa capture ou son lien ; l'id vient du front (UUID v7). */
export type SubmitJobOfferCommand = { offerId: string } & (
  | { source: "text"; text: string }
  | { source: "image"; image: Blob; fileName: string }
  | { source: "link"; url: string }
);
