/** Routes de l'API des offres (relatives à `VITE_API_BASE_URL`). */
export const offersApiRoutes = {
  texts: "me/job-offers",
  images: "me/job-offers/images",
  links: "me/job-offers/links",
  myOffer: (offerId: string) => `me/job-offers/${encodeURIComponent(offerId)}`,
  myMatch: (offerId: string) =>
    `me/job-offers/${encodeURIComponent(offerId)}/match`,
  mySheet: (offerId: string) =>
    `me/job-offers/${encodeURIComponent(offerId)}/sheet`,
} as const;
