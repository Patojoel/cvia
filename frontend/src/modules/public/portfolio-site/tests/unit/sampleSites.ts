import type {
  PortfolioSite,
  PortfolioSiteProject,
} from "../../models/PortfolioSite";

/**
 * Personnes et réalisations fictives des maquettes, pour les tests et plus tard
 * les vignettes. Ce fichier n'entre pas dans le paquet de production.
 */
export const sampleProject = (
  values: Partial<PortfolioSiteProject> = {},
): PortfolioSiteProject => ({
  id: "0198c000-0000-7000-8000-000000000001",
  title: "Robe de mariée, dentelle et wax",
  role: "Création et couture",
  year: "2026",
  place: "Mariage à Kribi",
  description:
    "Une robe en dentelle blanche avec un ourlet en wax, pour une cérémonie sur la plage.",
  links: [],
  images: [
    { id: "i1", url: "/images/dress.webp", width: 1600, height: 1067 },
    { id: "i2", url: "/images/couple.webp", width: 1067, height: 1600 },
  ],
  ...values,
});

export const sampleSite = (
  values: Partial<PortfolioSite> = {},
): PortfolioSite => ({
  language: "fr",
  photoUrl: "/images/photo.webp",
  isListed: false,
  template: "kiosque",
  palette: "soleil",
  identity: {
    fullName: "Mireille Etoa",
    headline: "Couturière et modéliste",
    city: "Douala",
    phone: "+237 6 90 00 00 00",
    email: "mireille@exemple.cm",
  },
  headline: "Robes de mariée et vestes en pagne, cousues à Douala",
  intro: "Je couds sur mesure depuis onze ans.",
  skills: ["Patronage", "Broderie main"],
  experiences: [
    {
      title: "Couturière à mon compte",
      company: "",
      city: "Douala",
      start: "2019",
      end: "",
    },
  ],
  educations: [
    {
      degree: "CAP Industrie de l'habillement",
      school: "Lycée technique",
      city: "Yaoundé",
      year: "2015",
    },
  ],
  links: [{ url: "https://www.exemple.cm/atelier", site: "exemple.cm" }],
  projects: [
    sampleProject(),
    sampleProject({
      id: "0198c000-0000-7000-8000-000000000002",
      title: "Uniformes d'une école primaire",
      images: [
        { id: "i3", url: "/images/uniforms.webp", width: 750, height: 1600 },
      ],
    }),
  ],
  ...values,
});
