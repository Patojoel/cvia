/** URL relatives à `VITE_API_BASE_URL`. */
export const sharingApiRoutes = {
  mine: "me/public-links",
  one: (linkId: string) => `me/public-links/${encodeURIComponent(linkId)}`,
} as const;
