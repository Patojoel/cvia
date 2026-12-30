const site = (address: string) =>
  `public/portfolios/${encodeURIComponent(address)}`;

/** URL relatives à `VITE_API_BASE_URL`, sans compte. */
export const portfolioSiteApiRoutes = {
  site,
  photo: (address: string) => `${site(address)}/photo`,
  image: (address: string, imageId: string) =>
    `${site(address)}/images/${encodeURIComponent(imageId)}`,
} as const;
