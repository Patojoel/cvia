import { createElement } from "react";
import { renderToStaticMarkup } from "react-dom/server";
import { describe, expect, it } from "vitest";

import { Mascot } from "./Mascot";
import mascotCss from "./mascot.css?raw";

/**
 * `public/mascot.svg` s'affiche avant que l'application soit téléchargée
 * (`index.html`). Il est tiré du composant : après un changement de dessin,
 * `npx vitest run src/components/mascot -u` le réécrit.
 */
describe("La mascotte de l'écran d'ouverture", () => {
  it("est la même que celle de l'application", async () => {
    const css = mascotCss
      .replace(/\/\*[\s\S]*?\*\//g, "")
      .replace(/\s*([{};,])\s*/g, "$1")
      .replace(/:\s+/g, ":")
      .replace(/\s+/g, " ")
      .trim();
    const svg = renderToStaticMarkup(createElement(Mascot, { mood: "walk" }))
      .replace("<svg ", '<svg xmlns="http://www.w3.org/2000/svg" ')
      .replace(/ class="mascot[^"]*"/, ' class="mascot"')
      .replace(/(<svg[^>]*>)/, `$1<style>${css}</style>`);

    // Sans son style, elle montrerait tous ses accessoires à la fois.
    expect(css).toContain("mascot-blink");
    await expect(svg).toMatchFileSnapshot("../../../public/mascot.svg");
  });
});
