import { ExternalLinkIcon } from "lucide-react";
import { useState } from "react";

import { buttonVariants } from "@/components/ui/button";
import { PillList } from "@/components/ui/pill";
import {
  Sheet,
  SheetContent,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { safeLink } from "@/modules/candidate/portfolio/models/links";
import type { PortfolioProject } from "@/modules/candidate/portfolio/models/Portfolio";
import {
  templateLayout,
  type ProjectBlock,
  type TemplateLayout,
} from "@/modules/candidate/portfolio/models/portfolioLayout";
import { cn } from "@/shared/lib/utils";

import type { PublicPortfolioPage } from "../../../../models/PublicPage";
import { PublicIdentity } from "./PublicIdentity";

const RATIO = {
  wide: "aspect-[4/3]",
  square: "aspect-square",
  tall: "aspect-[4/5]",
} as const;

interface Zoom {
  url: string;
  title: string;
}

/** Un seul composant pour les six modèles : ils changent l'ordre et l'allure. */
export function PublicPortfolio({ page }: { page: PublicPortfolioPage }) {
  const { formatMessage } = useI18n();
  const layout = templateLayout(page.template);
  const [zoom, setZoom] = useState<Zoom | null>(null);
  const skills = page.skills.length > 0 && (
    <section className="surface flex flex-col gap-2 p-3">
      <h2 className="text-base font-semibold">
        {formatMessage({ id: "publicPage.skills" })}
      </h2>
      <PillList items={page.skills} />
    </section>
  );

  return (
    <>
      <PublicIdentity
        identity={page.identity}
        photoUrl={page.photoUrl}
        intro={page.intro}
        centered={layout.centeredHeader}
        largeIntro={layout.largeIntro}
      />
      {layout.skillsFirst && skills}
      <section className="flex flex-col gap-3 md:gap-4">
        <h2 className="sr-only">
          {formatMessage({ id: "publicPage.projects" })}
        </h2>
        {page.projects.map((project) => (
          <article key={project.id} className="surface flex flex-col gap-2 p-3">
            {layout.order.map((block) => (
              <Block
                key={block}
                block={block}
                project={project}
                layout={layout}
                onZoom={setZoom}
              />
            ))}
          </article>
        ))}
      </section>
      {!layout.skillsFirst && skills}

      <Sheet open={zoom !== null} onOpenChange={() => setZoom(null)}>
        <SheetContent side="bottom" className="mx-auto max-w-2xl rounded-t-2xl">
          <SheetHeader className="px-3 pr-14">
            <SheetTitle>{zoom?.title}</SheetTitle>
          </SheetHeader>
          {zoom && (
            <img
              src={zoom.url}
              alt={zoom.title}
              className="max-h-[75dvh] w-full object-contain pb-3"
            />
          )}
        </SheetContent>
      </Sheet>
    </>
  );
}

function Block({
  block,
  project,
  layout,
  onZoom,
}: {
  block: ProjectBlock;
  project: PortfolioProject;
  layout: TemplateLayout;
  onZoom: (zoom: Zoom) => void;
}) {
  const { formatMessage } = useI18n();

  if (block === "heading")
    return (
      <div>
        <h3 className="text-lg font-semibold">{project.title}</h3>
        {project.role && (
          <p className="text-sm font-medium text-muted-foreground">
            {project.role}
          </p>
        )}
      </div>
    );

  if (block === "description")
    return project.description ? (
      <p className="whitespace-pre-line">{project.description}</p>
    ) : null;

  if (block === "links") {
    const links = project.links.flatMap((link) => safeLink(link) ?? []);
    return links.length > 0 ? (
      <ul className="flex flex-wrap gap-2">
        {links.map((link) => (
          <li key={link.href} className="max-w-full">
            <a
              href={link.href}
              target="_blank"
              rel="noopener noreferrer nofollow"
              className={cn(
                buttonVariants({ variant: "outline" }),
                "h-auto min-h-11 max-w-full break-all whitespace-normal",
              )}
            >
              <ExternalLinkIcon aria-hidden="true" />
              {link.site}
            </a>
          </li>
        ))}
      </ul>
    ) : null;
  }

  return project.images.length > 0 ? (
    <ul
      className={cn(
        "grid gap-2",
        layout.images === "grid" ? "grid-cols-2" : "grid-cols-1",
      )}
    >
      {project.images.map((image, index) => {
        const values = { number: index + 1, title: project.title };
        return (
          <li key={image.id}>
            <button
              type="button"
              className="block w-full overflow-hidden rounded-xl border bg-muted outline-none focus-visible:ring-3 focus-visible:ring-ring/40"
              aria-label={formatMessage({
                id: "publicPage.image.open",
                values,
              })}
              onClick={() =>
                onZoom({
                  url: image.url,
                  title: formatMessage({ id: "publicPage.image", values }),
                })
              }
            >
              <img
                src={image.url}
                alt=""
                loading="lazy"
                decoding="async"
                className={cn("w-full object-cover", RATIO[layout.imageRatio])}
              />
            </button>
          </li>
        );
      })}
    </ul>
  ) : null;
}
