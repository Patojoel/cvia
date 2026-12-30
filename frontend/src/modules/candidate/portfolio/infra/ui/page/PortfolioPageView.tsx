import {
  ChevronRightIcon,
  EyeIcon,
  FilePlusIcon,
  GlobeIcon,
  ImagesIcon,
  LinkIcon,
  PaletteIcon,
  PlusIcon,
  Share2Icon,
  TextIcon,
} from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";

import { ActionError } from "@/components/feedback/ActionError";
import { AppShellActionBar } from "@/components/app-shell";
import { Busy } from "@/components/feedback/Busy";
import { WorkBagIllustration } from "@/components/illustrations";
import { Button, buttonVariants } from "@/components/ui/button";
import {
  Empty,
  EmptyDescription,
  EmptyHeader,
  EmptyMedia,
  EmptyTitle,
} from "@/components/ui/empty";
import { ListGroup, ListRow } from "@/components/ui/list-group";
import { Modal } from "@/components/ui/modal";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

import { candidatePaths } from "../../../../routes/candidateRoutes";
import { AddressPanel } from "../address/AddressPanel";
import { DrawnCheck } from "../components/DrawnCheck";
import { LivePreview } from "../components/LivePreview";
import { MySiteState } from "../components/MySiteState";
import { ProjectsPanel } from "../projects/ProjectsPanel";
import { ProjectWindow } from "../projects/ProjectWindow";
import { StylePanel } from "../style/StylePanel";
import { TextsPanel } from "../texts/TextsPanel";
import {
  usePortfolioPage,
  type PageWindow,
  type PortfolioPageBehavior,
} from "./usePortfolioPage";
import { ViewerWindow } from "./ViewerWindow";

type Props = { page: PortfolioPageBehavior };

/** UC-117 : « Mon portfolio ». */
export function PortfolioPageView() {
  const page = usePortfolioPage();
  return (
    <MySiteState mine={page.mine}>{() => <Page page={page} />}</MySiteState>
  );
}

function Page({ page }: Props) {
  return (
    <section className="flex flex-1 flex-col gap-3 md:gap-4">
      <Busy
        busy={page.mine.isFetching}
        className="grid gap-3 md:gap-4 lg:grid-cols-[minmax(0,1fr)_20rem] lg:items-start"
      >
        <Hero page={page} />
        <Rows page={page} />
      </Busy>

      <PrimaryAction page={page} />
      <Windows page={page} />
    </section>
  );
}

function Hero({ page }: Props) {
  const { formatMessage } = useI18n();

  if (!page.preview)
    return (
      <Empty className="surface px-3 py-4">
        <EmptyHeader>
          <EmptyMedia>
            <WorkBagIllustration />
          </EmptyMedia>
          <EmptyTitle>
            {formatMessage({ id: "portfolio.needCvTitle" })}
          </EmptyTitle>
          <EmptyDescription>
            {formatMessage({ id: "portfolio.needCv" })}
          </EmptyDescription>
        </EmptyHeader>
      </Empty>
    );

  return (
    <div className="surface relative min-w-0 overflow-hidden">
      <LivePreview
        site={page.preview.site}
        label={formatMessage({ id: "portfolio.preview.label" })}
        autoScroll
        isDecor
        className="h-88 md:h-128"
      />
      <button
        type="button"
        onClick={() => page.open("view")}
        className="group absolute inset-0 flex items-end justify-center bg-linear-to-b from-transparent from-60% to-black/50 p-4 outline-none"
      >
        <span
          className={cn(
            buttonVariants({ size: "lg" }),
            "shadow-lg group-focus-visible:ring-3 group-focus-visible:ring-ring",
          )}
        >
          <EyeIcon aria-hidden="true" />
          {formatMessage({ id: "portfolio.page.view" })}
        </span>
      </button>
    </div>
  );
}

function Rows({ page }: Props) {
  const { formatMessage } = useI18n();
  const chevron = (
    <ChevronRightIcon
      className="size-5 shrink-0 text-muted-foreground"
      aria-hidden="true"
    />
  );
  const rows: {
    id: Exclude<PageWindow, "view">;
    icon: typeof ImagesIcon;
    value: string;
  }[] = [
    {
      id: "projects",
      icon: ImagesIcon,
      value: formatMessage({
        id: "portfolio.page.projectsValue",
        values: { count: page.projectCount },
      }),
    },
    { id: "style", icon: PaletteIcon, value: page.styleName },
    {
      id: "texts",
      icon: TextIcon,
      value: formatMessage({ id: "portfolio.page.textsValue" }),
    },
    {
      id: "address",
      icon: LinkIcon,
      value: page.address.isOnline
        ? page.address.shownUrl
        : formatMessage({ id: "portfolio.page.offline" }),
    },
  ];

  return (
    <ListGroup>
      {rows.map(({ id, icon, value }) => (
        <ListRow
          key={id}
          icon={icon}
          title={formatMessage({ id: `portfolio.page.${id}` })}
          description={value}
          trailing={chevron}
          className="wrap-anywhere"
          onClick={() => page.open(id)}
        />
      ))}
    </ListGroup>
  );
}

function PrimaryAction({ page }: Props) {
  const { formatMessage } = useI18n();
  const { address } = page;
  const width = "w-full md:w-80";

  return (
    <AppShellActionBar>
      <div className="flex w-full flex-col gap-1 md:w-80">
        <ActionError
          message={page.opened === null && address.errorMessage}
          onRetry={address.retry && (() => void address.retry?.())}
        />
        {address.phase === "done" ? (
          <Button type="button" size="lg" className={width} disabled>
            <DrawnCheck />
            {formatMessage({ id: "portfolio.publish.done" })}
          </Button>
        ) : page.action === "cv" ? (
          <Link
            to={candidatePaths.globalCv}
            className={cn(buttonVariants({ size: "lg" }), width)}
          >
            <FilePlusIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.needCvAction" })}
          </Link>
        ) : page.action === "project" ? (
          <Button
            type="button"
            size="lg"
            className={width}
            onClick={() => page.open("projects")}
          >
            <PlusIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.projects.add" })}
          </Button>
        ) : page.action === "share" ? (
          <Button
            type="button"
            size="lg"
            className={width}
            onClick={address.share}
          >
            <Share2Icon aria-hidden="true" />
            {formatMessage({ id: "portfolio.share" })}
          </Button>
        ) : (
          <Button
            type="button"
            size="lg"
            className={width}
            pendingLabel={
              address.phase === "sending"
                ? formatMessage({ id: "loading.publish" })
                : address.status.kind === "checking" &&
                  formatMessage({ id: "loading.addressCheck" })
            }
            onClick={page.publish}
          >
            <GlobeIcon aria-hidden="true" />
            {formatMessage({ id: "portfolio.publish.submit" })}
          </Button>
        )}
        {page.action === "publish" && (
          // UC-110 : ce qui devient public est dit avant la mise en ligne.
          <p className="text-center text-xs text-muted-foreground">
            {formatMessage({ id: "portfolio.address.always" })}
          </p>
        )}
      </div>
    </AppShellActionBar>
  );
}

function Windows({ page }: Props) {
  const { formatMessage } = useI18n();
  const panel = page.opened === "view" ? null : page.opened;
  // La fenêtre garde son contenu pendant qu'elle se ferme.
  const [shown, setShown] = useState(panel);
  if (panel && panel !== shown) setShown(panel);
  const isForm = page.projects.form !== null;

  return (
    <>
      <Modal
        open={panel !== null && !isForm}
        onClose={page.closeWindow}
        title={shown ? formatMessage({ id: `portfolio.page.${shown}` }) : ""}
        className={
          shown === "style" ? "lg:w-[min(66rem,calc(100vw-2rem))]" : undefined
        }
      >
        {shown === "projects" && <ProjectsPanel projects={page.projects} />}
        {shown === "style" && (
          <StylePanel mine={page.mine} onSaved={page.closeWindow} />
        )}
        {shown === "texts" && (
          <TextsPanel mine={page.mine} onSaved={page.closeWindow} />
        )}
        {shown === "address" && (
          <AddressPanel address={page.address} onSaved={page.closeWindow} />
        )}
      </Modal>
      <ProjectWindow projects={page.projects} />
      <ViewerWindow
        open={page.opened === "view"}
        onClose={page.closeWindow}
        site={page.preview?.site ?? null}
        address={page.address}
      />
    </>
  );
}
