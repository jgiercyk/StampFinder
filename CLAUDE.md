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
| `EbayClient.cs` | eBay Browse API (`item_summary/search`) with client-credentials token; verified against eBay's OpenAPI spec, not yet against live eBay. |
| `SearchRunner.cs` | Runs sites x wanted stamps sequentially with a delay; routes by `AccessMode`; produces `PairOutcome`s. |
| `ResultMerger.cs` | Previous results + outcomes -> new results (removed / new / carried over). |
| `SiteResearcher.cs` | "Research" for a website name: eBay -> API instructions; otherwise plain pass, then browser pass if refused/empty; robots.txt, search address discovery, listing link pattern, instructions. |
| `LinkShape.cs`, `RobotsRules.cs` | Helpers for research. |
| `GroupListingDetector.cs` | Classifies a listing title as Single, Range (catalogue-number run covering the wanted number), Multiple (`MultipleListingWords`) or Group (`GroupListingWords`; "Lot 126" is a label, not a group). Decided at display time from the title, never stored. |
| `CatalogPictureFinder.cs` | Stamp picture from a dealer catalogue's search page (Mystic): the image whose caption starts with exactly "`<number> - `". Mystic's results are script-rendered, so the page must be read through the built-in browser. |

App files beyond the forms:

| File | Owns |
|---|---|
| `BrowserFetcher.cs` / `BrowserForm.cs` | `IPageFetcher` over WebView2. All WebView2 calls on the UI thread; `GetAsync` posts to it; one page at a time. Profile in `<data>/browser`. |
| `CredentialStore.cs` | eBay keys in `credentials.json`; secret DPAPI-encrypted (CurrentUser). **Never log, print or commit the secret.** |
| `EbayKeysForm.cs` | Enter/replace/remove the keys. |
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

- `config.json` - settings, wanted stamps, websites. Settings have no UI; edit the file.
- `results.json` - current listings and each website's last search status.
- `stampfinder.log` - activity log, one rotated backup.
- `credentials.json` - eBay keys (secret encrypted). `browser/` - WebView2 profile.

## Behaviour that must not regress

- A listing is identified by website + wanted stamp + item key (host and the part of the address
  the item link pattern matched), never by title or full URL.
- A search that fails (HTTP error, timeout, bot-check page) is never treated as "nothing for sale":
  the earlier listings for that website/stamp are kept and the website shows FAILED.
- A cancelled search changes nothing on disk. Starting a search blanks the results window and log
  on screen only; saved listings are still needed to work out what is new or removed.
- Clear Results is the only thing that deletes all saved listings, and it asks first.
- A wanted stamp with `Include` false is not searched and its listings are never shown or counted.
  A finished search removes them from `results.json` (results are only ever for the ticked stamps).
  The app never ticks or unticks a stamp itself; that is the user's choice alone.
  Stamps saved before `Include` existed load as included.
- Listings whose title matches `ExcludedListingWords` (sheets, baseball cards) are hidden and not
  counted, at display time; they stay in `results.json` so removing a word brings them back.
- Listings are classified at display time as Single, Range, Multiple or Group
  (`GroupListingDetector.Classify`), in that order of precedence after Single: a catalogue-number
  run covering the wanted number is a Range; else a pair/block/strip word makes it a Multiple (a
  plate block is not a collection); else a collection/lot/set word makes it a Group. Only Group is
  red (`GroupResultColor`), whether new or not; new ones keep the bold font.
- The "Show stamp" drop-down lists only wanted stamps ticked for searching (`Include` true).
- Research never enables a website; the user ticks Enabled after reading the instructions.
- Research does not fetch a search address that the site's robots.txt disallows.
- A website cannot be enabled without a search URL template and an item link pattern
  (eBay API sites: without a marketplace).
- Every stored listing has an http(s) link to its own page on the website (`Listing.Url`);
  `ResultMerger` drops anything without one and the grid shows it as a clickable link.
- The stamp picture is only ever the catalogue image captioned with exactly the wanted number
  (never a variety such as 65b, never the "coming soon" placeholder); otherwise the pop-up shows the
  image search and says why. A found picture is remembered on the wanted stamp and forgotten when
  its country or number is edited.
- eBay addresses are never fetched as web pages; they go to the API.
- The eBay secret never appears in logs, errors, or the UI after entry.
- All network work is awaited off the UI thread; all control updates happen on the UI thread.
  Config editing is disabled while a search runs.
