import { Button as ButtonPrimitive } from "@base-ui/react/button";
import { cva, type VariantProps } from "class-variance-authority";

import { MascotFace } from "@/components/mascot";
import { cn } from "@/shared/lib/utils";

/**
 * Bouton shadcn (Base UI), tailles adaptées au tactile : 44 px minimum
 * (CLAUDE.md, principes d'interface) : pas de taille plus petite. Un prix
 * (`Pill`) qui ne tient pas à côté du texte passe à la ligne.
 */
const buttonVariants = cva(
  "group/button inline-flex shrink-0 items-center justify-center gap-2 rounded-full border bg-clip-padding font-medium whitespace-nowrap transition-all outline-none select-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/40 active:not-aria-[haspopup]:translate-y-px disabled:pointer-events-none disabled:opacity-50 disabled:data-pending:opacity-100 aria-invalid:border-destructive aria-invalid:ring-2 aria-invalid:ring-destructive/20 [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-5 has-data-[slot=pill]:h-auto has-data-[slot=pill]:flex-wrap has-data-[slot=pill]:gap-y-1 has-data-[slot=pill]:py-1.5",
  {
    variants: {
      variant: {
        default:
          "border-transparent bg-primary text-primary-foreground hover:bg-primary/85",
        outline:
          "border-[1.5px] border-primary bg-card text-primary hover:bg-secondary aria-expanded:bg-secondary",
        secondary:
          "border-transparent bg-secondary text-secondary-foreground hover:bg-[color-mix(in_oklch,var(--secondary),var(--foreground)_6%)]",
        ghost:
          "border-transparent hover:bg-muted hover:text-foreground aria-expanded:bg-muted",
        destructive:
          "border-transparent bg-destructive text-destructive-foreground hover:bg-destructive/90",
        link: "border-transparent text-primary underline-offset-4 hover:underline",
      },
      size: {
        default: "h-11 min-h-11 px-4 text-sm",
        lg: "h-12.5 min-h-12.5 px-5 text-base font-semibold",
        icon: "size-11",
      },
    },
    defaultVariants: {
      variant: "default",
      size: "default",
    },
  },
);

/**
 * `pendingLabel` : l'action est en cours. Le bouton ne se touche plus, le visage
 * de la mascotte et ce texte (« On enregistre ») prennent la place du contenu ;
 * un bouton d'icône ne montre que le visage et garde le texte pour les lecteurs
 * d'écran.
 */
function Button({
  className,
  variant = "default",
  size = "default",
  pendingLabel,
  disabled,
  children,
  ...props
}: ButtonPrimitive.Props &
  VariantProps<typeof buttonVariants> & {
    pendingLabel?: string | false | null;
  }) {
  const isPending = !!pendingLabel;
  return (
    <ButtonPrimitive
      data-slot="button"
      data-pending={isPending ? "" : undefined}
      aria-busy={isPending || undefined}
      disabled={disabled || isPending}
      className={cn(buttonVariants({ variant, size, className }))}
      {...props}
    >
      {isPending ? (
        <>
          <MascotFace className="-my-1" />
          <span
            aria-live="polite"
            className={size === "icon" ? "sr-only" : "truncate"}
          >
            {pendingLabel}
          </span>
        </>
      ) : (
        children
      )}
    </ButtonPrimitive>
  );
}

export { Button, buttonVariants };
