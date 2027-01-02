import { SearchIcon, Trash2Icon } from "lucide-react";

import { Busy } from "@/components/feedback/Busy";
import { BlockLoader } from "@/components/feedback/Loaders";
import { Button } from "@/components/ui/button";
import { Field, FieldDescription, FieldLabel } from "@/components/ui/field";
import { Input } from "@/components/ui/input";
import { ListGroup } from "@/components/ui/list-group";
import { Modal } from "@/components/ui/modal";
import { QueryError } from "@/components/ui/query-error";
import { SelectOptions } from "@/components/ui/select";
import { useI18n } from "@/lib/i18n/hooks/useI18n";

import {
  POSTING_SEARCH_MAX,
  type CatalogPosting,
} from "../../../models/CatalogPosting";
import { RemovePostingForm } from "./components/RemovePostingForm";
import { usePostingsPage, type PostingsPageBehavior } from "./usePostingsPage";

/** UC-119 R14 : une annonce signalée se cherche par son titre ou son adresse web. */
export function PostingsView() {
  const { formatMessage } = useI18n();
  const page = usePostingsPage();

  return (
    <section className="mx-auto flex w-full max-w-2xl flex-1 flex-col gap-3">
      {page.isLoading ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.catalog" })} />
      ) : page.overviewError ? (
        <QueryError error={page.overviewError} onRetry={page.retryOverview} />
      ) : (
        <SearchForm page={page} />
      )}

      {page.isSearching ? (
        <BlockLoader label={formatMessage({ id: "admin.loading.postings" })} />
      ) : page.searchError ? (
        <QueryError error={page.searchError} onRetry={page.retrySearch} />
      ) : (
        page.postings && (
          <Busy busy={page.isRefetching}>
            {page.postings.length === 0 ? (
              <p className="surface p-3 text-sm">
                {formatMessage({ id: "admin.postings.none" })}
              </p>
            ) : (
              <ListGroup
                title={formatMessage({ id: "admin.postings.found" })}
                pagination={page.pagination}
              >
                {page.postings.map((posting) => (
                  <PostingRow
                    key={posting.id}
                    posting={posting}
                    onRemove={() => page.askRemoval(posting)}
                  />
                ))}
              </ListGroup>
            )}
          </Busy>
        )
      )}

      <Modal
        open={page.removing !== null}
        onClose={page.closeRemoval}
        title={formatMessage({ id: "admin.postings.remove" })}
      >
        {page.removing && (
          <RemovePostingForm
            posting={page.removing}
            onRemoved={page.closeRemoval}
          />
        )}
      </Modal>
    </section>
  );
}

function SearchForm({ page }: { page: PostingsPageBehavior }) {
  const { formatMessage } = useI18n();
  return (
    <form
      onSubmit={page.search}
      noValidate
      className="surface flex flex-col gap-3 p-3"
    >
      <Field>
        <FieldLabel htmlFor="postings-country">
          {formatMessage({ id: "admin.country.label" })}
        </FieldLabel>
        <SelectOptions
          id="postings-country"
          value={page.countryCode}
          onChange={page.setCountryCode}
          options={page.countries}
        />
      </Field>
      <Field>
        <FieldLabel htmlFor="postings-text">
          {formatMessage({ id: "admin.postings.text" })}
        </FieldLabel>
        <Input
          id="postings-text"
          type="search"
          maxLength={POSTING_SEARCH_MAX}
          value={page.text}
          onChange={(event) => page.setText(event.target.value)}
        />
        <FieldDescription>
          {formatMessage({ id: "admin.postings.text.help" })}
        </FieldDescription>
      </Field>
      <Button type="submit" size="lg" disabled={!page.canSearch}>
        <SearchIcon aria-hidden="true" />
        {formatMessage({ id: "admin.postings.search" })}
      </Button>
    </form>
  );
}

/** Les textes viennent d'un site inconnu : du texte, rien d'autre. */
function PostingRow({
  posting,
  onRemove,
}: {
  posting: CatalogPosting;
  onRemove: () => void;
}) {
  const { formatMessage, formatDate } = useI18n();
  return (
    <li className="flex items-center gap-3 p-3 not-last:border-b">
      <span className="flex min-w-0 flex-1 flex-col text-xs text-muted-foreground">
        <span className="line-clamp-2 text-sm font-medium wrap-anywhere text-foreground">
          {posting.title}
        </span>
        <span className="line-clamp-1 wrap-anywhere">
          {[posting.company, posting.city].filter(Boolean).join(", ")}
        </span>
        <span className="line-clamp-2 wrap-anywhere">
          {formatMessage({
            id: "admin.postings.from",
            values: {
              site: posting.sourceName,
              date: formatDate(posting.addedOn, { dateStyle: "medium" }),
            },
          })}
        </span>
        {!posting.hasContact && (
          <span>{formatMessage({ id: "admin.postings.noContact" })}</span>
        )}
      </span>
      <Button
        variant="outline"
        size="icon"
        aria-label={formatMessage({
          id: "admin.postings.removeOne",
          values: { title: posting.title },
        })}
        onClick={onRemove}
      >
        <Trash2Icon aria-hidden="true" />
      </Button>
    </li>
  );
}
