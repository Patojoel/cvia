import example1 from "../../assets/example-1.webp";
import example2 from "../../assets/example-2.webp";
import example3 from "../../assets/example-3.webp";
import example4 from "../../assets/example-4.webp";
import example5 from "../../assets/example-5.webp";
import type { PortfolioImage } from "../../models/Portfolio";

/** Les cinq photos d'exemple de l'aperçu (UC-116 R3). */
export const EXAMPLE_IMAGES: readonly PortfolioImage[] = [
  { id: "example-1", url: example1, width: 800, height: 534 },
  { id: "example-2", url: example2, width: 534, height: 800 },
  { id: "example-3", url: example3, width: 800, height: 534 },
  { id: "example-4", url: example4, width: 534, height: 800 },
  { id: "example-5", url: example5, width: 800, height: 552 },
];
