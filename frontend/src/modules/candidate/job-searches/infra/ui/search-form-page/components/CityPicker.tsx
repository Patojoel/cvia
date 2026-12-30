import { useId, useState } from "react";

import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Field, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import { TOWN_MAX } from "../../../../models/JobSearch";
import { SearchableList } from "../../components/SearchableList";
import { EVERYWHERE, type SearchPlaceBehavior } from "../useSearchPlace";

/** « Toutes les villes », les grandes villes, et toujours un champ libre. */
export function CityPicker({ place }: { place: SearchPlaceBehavior }) {
  const { formatMessage } = useI18n();
  const id = useId();
  const [written, setWritten] = useState(() =>
    place.town && !place.towns.includes(place.town) ? place.town : "",
  );

  return (
    <>
      {place.isLoadingCities ? (
        <BlockLoader label={formatMessage({ id: "loading.cities" })} />
      ) : (
        <SearchableList
          searchLabel={formatMessage({ id: "jobSearches.form.searchTown" })}
          emptyText={formatMessage({ id: "jobSearches.form.noTownFound" })}
          value={place.townValue}
          onPick={place.pickTown}
          groups={[
            {
              key: "all",
              items: [{ value: EVERYWHERE, label: place.allTowns }],
            },
            {
              key: "cities",
              items: place.towns.map((town) => ({ value: town, label: town })),
            },
          ]}
        />
      )}
      {place.hasNoCityList && (
        <p role="status" className="text-sm">
          {formatMessage({ id: "jobSearches.form.noCityList" })}
        </p>
      )}
      <p className="text-right text-xs text-muted-foreground">
        {formatMessage({ id: "jobSearches.form.citiesSource" })}
      </p>
      <form
        className="flex shrink-0 flex-col gap-2 border-t pt-3"
        onSubmit={(event) => {
          event.preventDefault();
          place.setTownOpen(false);
        }}
      >
        <Field>
          <FieldLabel htmlFor={id}>
            {formatMessage({ id: "jobSearches.form.otherTown" })}
          </FieldLabel>
          <Input
            id={id}
            value={written}
            maxLength={TOWN_MAX}
            autoComplete="off"
            placeholder={formatMessage({ id: "jobSearches.form.townExample" })}
            onChange={(event) => {
              setWritten(event.target.value);
              place.writeTown(event.target.value);
            }}
          />
        </Field>
        {written.trim() !== "" && (
          <Button type="submit">
            {formatMessage({ id: "jobSearches.form.useTown" })}
          </Button>
        )}
      </form>
    </>
  );
}
