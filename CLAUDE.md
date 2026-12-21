# StampFinder

Windows desktop app (WinForms, .NET 6) that searches configurable websites for wanted stamps by
Scott catalogue number and tracks what is listed: each search drops listings that are no longer
returned and highlights listings that appeared for the first time.

## Global Rules

`boilerplate.md` in this folder holds the global development rules. Read it before making changes
and follow it. When a task-specific instruction conflicts with `boilerplate.md`, ask for
clarification unless the task-specific instruction is clearly more restrictive and safer.
Report completed work in the boilerplate's section 20 session format.

`boilerplate.md` is a copy of the shared file and is not edited here unless explicitly asked.

## Layout

| Path | Role |
|---|---|
| `src/StampFinder.Core/` | All logic, no UI. Class library, unit-tested. |
| `src/StampFinder.App/` | WinForms front end. Layout is in the `*.Designer.cs` files using Dock and Anchor only. |
| `tests/StampFinder.Tests/` | xUnit tests. No network: sites are faked through `IPageFetcher`. |
| `nuget.config` | Points restore at nuget.org (this machine has no global NuGet source). |
| `README.md` | User-facing instructions and known limitations. |
| `Place-DesktopIcon.ps1` | Moves the desktop shortcut to a screen corner (next free cell if the corner is taken). One-off utility. |
| `publish/` | Release build the desktop shortcut starts (not in git). Refresh with `dotnet publish src/StampFinder.App -c Release -o publish --no-self-contained` after changes. |

Core files, each the single owner of its concern:

| File | Owns |
|---|---|
| `Models.cs` | Config and result shapes. `AppSettings` is the only place defaults are defined. |
| `ConfigValidator.cs` | Every rule about what configuration is acceptable. UI and storage both call it. |
| `DataStore.cs` | Data folder and JSON files; atomic save (temp, read-back, swap, `.bak`). |
| `ScottNumber.cs` | Scott number validity and the "title mentions this number" test. |
| `SearchUrlBuilder.cs` | `{query}` / `{page}` / `{country}` / `{number}` substitution. |
| `PageFetcher.cs` | `IPageFetcher` and the HTTP implementation (timeout, size cap). |
| `ListingExtractor.cs` | Results page -> listings (key, title, price); bot-check page detection. |
| `SiteAccess.cs` | The available ways to read a site: plain HTTP, built-in browser, eBay API (`AccessMode` on each site picks one). |
| `EbayClient.cs` | eBay Browse API (`item_summary/search`) with client-credentials token; verified against eBay's OpenAPI spec and live eBay (2026-12-16). Also returns seller and category names. |
| `HipStampClient.cs` | HipStamp API (`GET /api/listings?keywords=&limit=&page=`, key in the `X-ApiKey` header only). Verified live 2026-12-21: `/listings/active` in the docs' sample is wrong (404); the search covers all sellers; **a wrong key still gets 200 with results**, so a search cannot prove a key is valid; `start_time` is US Eastern clock time (DST included); values arrive as strings; sponsored results come first with `?sponsored=1` on the url. ItemKey is host + path, identical to browser mode, so switching modes keeps listing identity. A 200 without a `results` array is a failure, never "nothing for sale". |
| `SearchRunner.cs` | Runs sites x wanted stamps: sites side by side, a page site one request at a time with a delay, the eBay API `ApiParallelRequests` at once; skips fresh pairs (`SearchRunOptions.IsFresh`), hands each finished `PairOutcome` to `OnOutcome`, waits out HTTP 429; routes by `AccessMode`. |
| `ResultMerger.cs` | Previous results + outcomes -> new results (removed / new / carried over). |
| `SiteResearcher.cs` | "Research" for a website name: eBay -> API instructions; otherwise plain pass, then browser pass if refused/empty; robots.txt, search address discovery, listing link pattern, instructions. |
| `LinkShape.cs`, `RobotsRules.cs` | Helpers for research. |
| `ListingClassifier.cs` | Condition and type of a listing from its title and the website's own details; number ranges; unwanted-word check. All words from settings. |
| `XlsxWriter.cs` | One table -> .xlsx (zip + XML, no Excel package): bold frozen header with filter, inline text, numbers, external hyperlinks; temp file then move. Used by Export Results, which exports the grid rows as shown plus two export-only columns: the stamp's listing count (`StampAvailability.Counts`) and the listing's picture link (`Listing.ImageUrl`, kept by `ResultMerger`). The owner wants these in the file only, not on screen. |
| `XlsxReader.cs` | Cell text of an .xlsx workbook using only the framework (zip + XML); no Excel package. Size cap, no DTD. |
| `ChecklistImporter.cs` | ATA checklist workbook -> `WantedList` (finds the sheet by its Country/Scott headings from settings; nothing ticked; counts skipped rows). |
| `CatalogTopics.cs` | Mystic catalogue category -> stamps, from the JSON product search service behind Mystic's category pages (Searchspring; address in `CatalogTopicApiUrlTemplate`, verified live 2026-12-18): category tree (`ChildrenAsync`), whole-topic read (`ReadAsync`), update rule (`Apply`). Plain HTTP, no browser needed. |
| `ListingPictureFinder.cs` | Seller photos usable as a stamp's picture, from the listings one website returned (`FoundItem.ImageUrl`: eBay `thumbnailImages`, page data `image`, or an `img` in the listing block). |
| `CatalogPictureFinder.cs` | Stamp picture from a dealer catalogue's search page (Mystic): the image whose caption starts with exactly "`<number> - `". Mystic's results are script-rendered, so the page must be read through the built-in browser. |

App files beyond the forms:

| File | Owns |
|---|---|
| `BrowserFetcher.cs` / `BrowserForm.cs` | `IPageFetcher` over WebView2. All WebView2 calls on the UI thread; `GetAsync` posts to it; one page at a time. Profile in `<data>/browser`. |
| `CredentialStore.cs` | eBay keys and the HipStamp API key in `credentials.json`; secrets DPAPI-encrypted (CurrentUser); both entries are written together so saving one never drops the other. **Never log, print or commit a secret.** |
| `EbayKeysForm.cs` | Enter/replace/remove the keys. |
| `HipStampKeyForm.cs` | Enter/replace/remove the HipStamp key; after a save `MainForm.OfferHipStampApi` asks before switching a HipStamp website from pages to the API. |
| `StampPictureForm.cs` | Pop-up for one stamp, drawn in WebView2 (sharing the browser profile): the catalogue picture found by `CatalogPictureFinder` (Core), or the configured image search when the catalogue has none. WebView2, not a PictureBox, because the picture host serves some files as WebP. |

## Commands

```
dotnet build
dotnet test
dotnet run --project src/StampFinder.App
```

Only the .NET 6 SDK is installed on the owner's PC, so projects target `net6.0` / `net6.0-windows`.

## Data

Stored in `%APPDATA%\StampFinder` (override with the `STAMPFINDER_HOME` environment variable;
use that for any manual testing so real data is untouched):

- `config.json` - settings, wanted stamps (`Wanted` = the custom list), imported checklists
  (`Checklists`), the list in use (`ActiveList`, empty = custom), websites. Settings have no UI.
- **Imported ATA checklists are copyrighted member material.** They live only in the data folder.
  Never commit checklist data, copy it into the repo, publish folder, tests, logs or reports, or
  send it anywhere. Tests build their own synthetic workbook.
- `results.json` - current listings and each website's last search status.
- `stampfinder.log` - activity log, one rotated backup.
- `view.json` - filter choices above the results.
- `credentials.json` - eBay keys and HipStamp API key (secrets encrypted). `browser/` - WebView2 profile.

## Behaviour that must not regress

- One wanted list is in use at a time: `AppConfig.ActiveWanted` (the custom list or one
  checklist). Search, merge, prune, filters and counts all read `ActiveWanted`, never `Wanted`
  directly. A checklist is read-only except for its ticks; add/edit/delete work on the custom
  list only. Switching lists saves through `ChangeLists`, which never prunes saved listings (only
  a finished search does). Copy to custom list clones the stamp ticked and skips ones already
  there. Re-importing a checklist keeps existing ticks. The tick box in the Search heading (owner-drawn
  in `wantedGrid_CellPainting`) ticks/unticks the rows on show (`ShownWanted`: the list in use, narrowed by the
  Country choice, which is display-only and never saved) and is a user action; checklist rows already on the custom list are tinted (`Theme.Owned`); the app still never ticks on its own.

- A listing is matched between searches by website + wanted stamp + item key (host and the part of
  the address the item link pattern matched), never by title or full URL. Each stored listing has
  an application `Id` (primary key, from `ResultsFile.NextListingId`, never reused) and a
  `BusinessKey` (website | item key | listing day, or "undated"). Same item with a different known
  listing day = a relisting = new listing with a new Id. A date that is merely learned later, or
  missing in one search, does not change identity. There is no last-seen field: a listing a
  successful search does not return is removed.
- A search that fails (HTTP error, timeout, bot-check page) is never treated as "nothing for sale":
  the earlier listings for that website/stamp are kept and the website shows FAILED.
- Starting a search blanks the results window and log; the listings come back when it ends.
- **Search speed and deltas** (owner's request 2026-12-17: a full ATA list took over an hour and
  HipStamp cut it off with HTTP 429 after 166 stamps). Do not regress any of these:
  - A site/stamp pair with **no outcome** in a merge was not asked this time; its listings stay
    exactly as they were, NEW mark included. Only a pair that was asked and failed loses NEW.
  - `ResultsFile.Searched` holds when each pair last succeeded. Search Now skips pairs younger
    than `SearchFreshHours` while the Skip box (`ViewState.SkipFreshSearches`) is ticked. A
    failure is never recorded as searched. Unticking a stamp, switching lists, Prune and Clear
    Results drop its entry together with its listings.
  - A running search saves every `SearchSaveEverySeconds` by merging everything finished so far
    into the results as they were when it started (never merge a batch into a batch: that would
    strip NEW from the earlier batch). Cancel and close-while-searching save the same way.
  - Never speed up a website read as pages (Http/Browser): one request at a time with
    `DelayBetweenRequestsMs`. HTTP 429 means wait (`RateLimitPauseSeconds`, `RateLimitMaxPauses`),
    then leave the site alone. Only the eBay API runs in parallel; its measured allowance is
    5,000 Browse calls a day (Analytics API, 2026-12-17), and 4 at once answered without refusal.
  - `EbayClient` is called from several tasks at once; only the token is behind its gate.
- Clear Results is the only thing that deletes all saved listings, and it asks first.
- A wanted stamp with `Include` false is not searched and its listings are never shown or counted.
  A finished search removes them from `results.json` (results are only ever for the ticked stamps).
  The app never ticks or unticks a stamp itself; that is the user's choice alone.
  Stamps saved before `Include` existed load as included.
- Listings whose title matches `ExcludedListingWords` (baseball cards) are hidden and not counted,
  at display time; they stay in `results.json` so removing a word brings them back.
- Condition (New / Used / Unspecified) and type (Individual, PlateBlock, Sheet, Collection,
  YearSet, FirstDayCover, Other) are worked out at display time by `ListingClassifier`, never stored: from
  the title first, then from what the website said (`Listing.SourceCondition` / `SourceFormat`).
  Nothing said = Individual, Unspecified. A plate block is never a Collection. Collection is only
  ever taken from the title, never from the website's category (eBay sellers file singles under
  "Collections, Lots"). "Lot" followed by a number or reference ("Lot # MO-5146") is a label. Type order: first day
  cover, number range covering the wanted stamp (Collection), plate block, sheet, other multiple,
  "single", group word (Collection). Year set comes right after first day cover, before the range.
- `ListingType.Quantity`: several copies of the one stamp ("100 used Scott #1173", "lot of 50", "x 100",
  "(5) stamps"). Decided last, only for a listing that would be Individual or Collection and names no range:
  a count within `QuantityMinimum`..`QuantityMaximum` that is not the wanted number or (before a word) a
  year; never when a `MixedLotWords` word is present ("set", "different") or the title gives a tight run or a
  list of three numbers. `ListingTraits.Quantity` carries the count; `PriceText.Each` the per-stamp price.
- A new `ListingType` needs no view migration: `ViewState.KnownTypes` records the types a saved view has
  had a tick box for, and `AdmitNewTypes` ticks any it has never seen, so a new type is not silently hidden.
- Only a Collection that is not a number range is red (`GroupResultColor`); new rows keep the bold font.
- The Condition, Type and Website tick boxes and the Listed choice filter the results and are
  saved to `view.json` on every change so they survive searches and restarts. Website boxes store
  the hidden sites, so a new website shows. The Listed filter works on local calendar days of
  `ListedUtc`, falling back to `FirstSeenUtc` (`ListedFilter`). Sheet and Year set start unticked.
- Seller, source condition and source format come from the eBay API (seller.username, category
  names) or, for browser-read sites, from the page's own data (`window.__NUXT__` /
  `__NEXT_DATA__`) which `BrowserFetcher` appends to the HTML as a JSON block
  (`ListingExtractor.PageDataElementId`). Sites without such data still get condition/type from titles.
- "Collection"/"estate" with an owner before it ("my", a possessive) or a label mark after it
  ("Collection_", "Collection:") is a seller's heading, not a group (`GroupOwnedLabelWords`,
  `GroupOwnerWords`, `GroupLabelMarks`).
- Topic suggestions (`TopicSuggester`, `TopicForm`): topic names come from the public ATA index
  page (names only - never read or copy the members' checklists); stamps come from the Mystic
  catalogue search, read through the built-in browser, using the same "number - description"
  picture captions as the stamp picture. Single Scott numbers only (`TopicNumberPattern`); the
  catalogue's own stock prefixes are skipped (`TopicHouseNumberPrefixes`). Names are cached in
  `topics.json`. Worldwide suggestions come from eBay keyword searches, one per category in `EbayKeywordCategoryIds`
  (eBay allows one category per request; verified live 2026-12-17)
  (`FromListingTitles(worldwide: true)`, country by `TopicSuggester.CountryOf`: US category first, then a
  country named in the title, then the country category; other catalogues' numbers skipped; abroad only a number after "Scott"/"Sc" is taken, never a bare "#35", which is usually a seller's sheet number). Home telegraph numbers ("16T99": digits, T, digits) are read by their shape alone (`TitleTelegraphNumberPattern`), marker or not, since sellers mostly write them bare; neither end of a run ("16T99-16T103") is taken. Mystic also sells other countries' stamps: a caption that names a country right after the year ("2000 Marshall Islands") gives that country, not US. Its "UN1042" is United Nations 1042 (`CatalogCountryPrefixes`). Keyword-found listings that are covers (`TopicSuggestionSkipWords`) are no source of suggestions: there the topic word describes the cachet, not the stamp.
- **Country check on found listings** (`ListingCountry.Fits`, used by `SearchRunner`): the number alone is not enough, every country numbers from 1. Foreign stamp: title or eBay category must name the country or an alias (`CountryOtherNames`); home stamp: dropped only when the eBay category names another country (home titles name places that are countries, e.g. New Mexico). Check any change against real saved results, not only unit tests.
- **A lettered number is searched for exactly as listed** ("4546g" asks for and keeps only "4546g"). A search of the number without its letter was tried and removed at the owner's request (2026-12-17): the root is not reliably the set, and it brought in other stamps.
- **Era check** (`IssueYear.Fits`): years in the stamp's Notes vs years in the title, 15 years tolerance on purpose (1 year dropped real listings: Laos 1981/1991, China 1985/1996 overprint). **Shown once** (`ListingDuplicates.Distinct`, display and export only; saved results keep every pair). `CountryNamesThatDecide` holds only Taiwan/Formosa: Hong Kong in a title is usually the subject ("Nevis - Hong Kong Pandas").
- A changed default for a setting does not reach a config file that already saved the old value: give the setting a new name . Ticked
  suggestions can go to a list of their own (`WantedList.Editable`), stored with the checklists but
  editable like the custom list (`AppConfig.ActiveIsEditable`). The second US source is eBay's Topic item detail in category 261 (US stamps):
  `EbayClient.TopicsAsync` lists the topics, a topic search uses `aspect_filter`, and
  `TopicSuggester.FromListingTitles` tallies Scott numbers in titles by distinct seller
  (`EbayTopicMinSellers`), because single sellers misfile runs of unrelated stamps.
- Filters are display-only: a search fetches and saves everything for the ticked stamps, and the
  filter boxes above the results only choose what is shown. Do not filter at search or merge time.
- Result columns sort on a heading click (`resultsGrid_SortCompare`: value order for ID, stamp,
  price, dates); the chosen column and direction live in `view.json` and are re-applied after
  every refresh. Colours, fonts and button/grid styling live in `Theme.cs`.
- The stamp drop-down (Show box) lists only wanted stamps ticked for searching (`Include` true).
- Research never enables a website; the user ticks Enabled after reading the instructions.
- Research does not fetch a search address that the site's robots.txt disallows.
- A website cannot be enabled without a search URL template and an item link pattern
  (eBay API sites: without a marketplace).
- Every stored listing has an http(s) link to its own page on the website (`Listing.Url`);
  `ResultMerger` drops anything without one and the grid shows it as a clickable link.
- The stamp picture is only ever the catalogue image captioned with exactly the wanted number
  (never a variety such as 65b, never the "coming soon" placeholder). Without one, the pop-up shows
  a seller's photo from a listing on the first enabled website that has one (`ListingPictureFinder`:
  number named in the title, single stamps of the country first) and labels it as a seller's photo;
  only then the image search, saying why. A catalogue picture is remembered on the wanted stamp and
  forgotten when its country or number is edited; a seller's photo is never remembered.
- eBay addresses are never fetched as web pages; they go to the API.
- The eBay secret never appears in logs, errors, or the UI after entry.
- All network work is awaited off the UI thread; all control updates happen on the UI thread.
  Config editing is disabled while a search runs.

- **Mystic topic lists** (owner's intent, 2026-12-18: Mystic is only the base of a combined
  number list; numbers found on eBay and HipStamp that Mystic lacks are added to the same list).
  `WantedList.CatalogTopic` holds the category path; the list is `Editable` and named by
  `CatalogTopicListNameFormat` ("Telegraph - combined"). `CatalogTopicForm` picks or re-reads;
  `MainForm.ReadCatalogTopic` applies. A topic is all or nothing: a page that fails, comes back
  empty mid-way, or a topic over `CatalogTopicMaxPages` changes no list. **An update only adds**
  (`CatalogTopics.Apply`): it must never remove or alter a stamp, since the list also holds
  numbers from other sources. Stamps arrive unticked. One request at a time with
  `CatalogTopicDelayMs` between pages; do not parallelise it. The picker checks each category it shows for sub-topics (`CheckChildrenAsync`, one at a time, `CatalogTopicCheckDelayMs`) so a "+" stays only on real folders (owner's request 2026-12-18: a "+" that opens nothing reads as a fault). Stock code "<country> <number>"
  must end with the number in the name's "<number> - " caption, or the item is not a stamp.
  Plain sets ("54-55", "C19-20") expand to their stamps; "//", "/" and letter runs are partial
  sets and are skipped. Mystic's catalogue is a shop's public listing, not ATA material: ATA
  checklists are never used to fill these lists.

- **Listings column / scarcity** (`StampAvailability`, owner's rule 2026-12-18): zero listings
  is shown as `NoListingsText` ("NA") and must never be confused with 1, nor with "not known".
  NA is said only when every enabled website has a `ResultsFile.Searched` entry for the stamp
  (a failure records none); otherwise the cell is blank. Counts are per stamp before
  `ListingDuplicates.Distinct`, so a shared lot counts for each stamp it was found for.

- **Find boxes** (`TextFilter`; `wantedFindBox`, `resultsFindBox`, `TopicForm.findBox`) are
  display-only and never saved. The wanted one is part of `ShownWanted`, so the heading tick box
  works on the found rows; it is cleared when the list changes. The results one sits with the
  other result filters (`matching`) and is cleared by Reset filters. In Suggest by Topic it
  hides rows; a hidden ticked row is still added.

## Ticking a range

Every table with a tick-box column gets `TickRange.Attach(grid, column, apply)` (`src/StampFinder.App/TickRange.cs`): Space or the right-click menu ticks/unticks all highlighted rows. `apply` belongs to the form so a range is saved once (`MainForm.SetTicks`), not once per row, and the rows stay highlighted in place. A new tick table must attach it too. The Websites list is a short ListView and has none.
