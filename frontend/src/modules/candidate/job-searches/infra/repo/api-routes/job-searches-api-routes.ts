/** Routes de l'API des recherches d'offres (relatives à `VITE_API_BASE_URL`). */
export const jobSearchesApiRoutes = {
  searches: "me/job-searches",
  count: "me/job-searches/count",
  /** Fichier statique du site, à la racine (et non sous l'API). */
  cities: (countryCode: string) =>
    `/cities/${encodeURIComponent(countryCode)}.json`,
  options: (query: string) => `me/job-searches/options?${query}`,
  search: (searchId: string) =>
    `me/job-searches/${encodeURIComponent(searchId)}`,
  elsewhere: (searchId: string) =>
    `me/job-searches/${encodeURIComponent(searchId)}/elsewhere`,
  ranking: (searchId: string) =>
    `me/job-searches/${encodeURIComponent(searchId)}/ranking`,
  openOffer: (searchId: string, resultId: string) =>
    `me/job-searches/${encodeURIComponent(searchId)}/results/${encodeURIComponent(resultId)}/offer`,
} as const;
