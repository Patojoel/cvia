import { GiftIcon, LogInIcon } from "lucide-react";

import { Button } from "@/components/ui/button";
import { LANGUAGE_OPTIONS } from "@/components/ui/language-toggle";
import { Tabs, TabsList, TabsTrigger } from "@/components/ui/tabs";
import { useI18n } from "@/lib/i18n/hooks/useI18n";
import { cn } from "@/shared/lib/utils";

interface WelcomePanelProps {
  onStart: () => void;
  showTitle?: boolean;
  className?: string;
}

/** E01 : choix de la langue, avantage d'inscription, bouton « Commencer ». */
export function WelcomePanel({
  onStart,
  showTitle = true,
  className,
}: WelcomePanelProps) {
  const { formatMessage, language, setLanguage } = useI18n();

  return (
    <div className={cn("flex flex-col gap-5", className)}>
      {showTitle && (
        <h1 className="text-xl font-semibold text-balance">
          {formatMessage({ id: "auth.welcome.title" })}
        </h1>
      )}

      <div className="flex flex-col gap-2">
        <span className="text-sm font-medium">
          {formatMessage({ id: "auth.welcome.language" })}
        </span>
        <Tabs
          value={language}
          onValueChange={(value) =>
            (value === "Fr" || value === "En") && setLanguage(value)
          }
        >
          <TabsList>
            {LANGUAGE_OPTIONS.map(({ value, label, lang }) => (
              <TabsTrigger key={value} value={value} lang={lang}>
                {label}
              </TabsTrigger>
            ))}
          </TabsList>
        </Tabs>
      </div>

      <p className="flex items-center gap-3 rounded-xl bg-muted px-3 py-3 text-sm font-medium">
        <GiftIcon aria-hidden="true" className="size-5 shrink-0 text-primary" />
        {formatMessage({ id: "auth.welcome.gift" })}
      </p>

      <Button size="lg" className="w-full" onClick={onStart}>
        <LogInIcon aria-hidden="true" />
        {formatMessage({ id: "auth.welcome.start" })}
      </Button>
    </div>
  );
}
