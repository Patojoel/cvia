import { cn } from "@/shared/lib/utils";

/** Petite page de CV, décorative : grisée tant que le CV n'est pas lisible. */
export function MiniPaper({ muted }: { muted: boolean }) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "flex h-13 w-9.5 shrink-0 flex-col gap-1 rounded-[5px] border bg-background px-1.5 py-1.5",
        muted ? "text-muted-foreground/50" : "text-primary",
      )}
    >
      <span className="h-1 w-4.5 rounded-full bg-current" />
      <span className="h-0.5 w-full bg-border" />
      <span className="h-0.5 w-full bg-border" />
      <span className="h-[3px] w-3.5 rounded-full bg-current" />
      <span className="h-0.5 w-full bg-border" />
    </span>
  );
}
