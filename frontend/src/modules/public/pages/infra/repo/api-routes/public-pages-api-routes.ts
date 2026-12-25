const page = (token: string) => `public/${encodeURIComponent(token)}`;

/** URL relatives à `VITE_API_BASE_URL`, sans compte. */
export const publicPagesApiRoutes = {
  page,
  photo: (token: string) => `${page(token)}/photo`,
  image: (token: string, imageId: string) =>
    `${page(token)}/images/${encodeURIComponent(imageId)}`,
  document: (token: string) => `${page(token)}/document.pdf`,
} as const;
