const page = (token: string) => `public/${encodeURIComponent(token)}`;

/** URL relatives à `VITE_API_BASE_URL`, sans compte. */
export const publicPagesApiRoutes = {
  page,
  photo: (token: string) => `${page(token)}/photo`,
  document: (token: string) => `${page(token)}/document.pdf`,
} as const;
