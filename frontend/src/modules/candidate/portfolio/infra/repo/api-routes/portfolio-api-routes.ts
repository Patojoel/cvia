const project = (projectId: string) =>
  `me/portfolio/projects/${encodeURIComponent(projectId)}`;

/** URL relatives à `VITE_API_BASE_URL`. */
export const portfolioApiRoutes = {
  mine: "me/portfolio",
  project,
  projectImage: (projectId: string, imageId: string) =>
    `${project(projectId)}/images/${encodeURIComponent(imageId)}`,
  image: (imageId: string) =>
    `me/portfolio/images/${encodeURIComponent(imageId)}`,
  descriptions: "me/portfolio/descriptions",
  description: (descriptionId: string) =>
    `me/portfolio/descriptions/${encodeURIComponent(descriptionId)}`,
} as const;
