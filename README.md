# StampFinder

Keeps a want list of stamps by Scott catalogue number, searches the websites you choose for them,
and shows what is currently listed. Each new search removes listings that are gone and highlights
listings that were not there last time.

## Requirements

- Windows with the .NET 6 Desktop Runtime (the .NET 6 SDK to build).

## Build and run

```
dotnet build
dotnet run --project src/StampFinder.App
dotnet test
```

## Using it

1. **Wanted Stamps tab** - type a country (default `US`) and a Scott number (`65`, `C3a`, `RW1`),
   optionally a note, and click **Add**.
2. **Websites tab** - click **Add...**, type the website's name or address, and click **Research**.
   StampFinder visits the site, reads its robots.txt, finds how its search is addressed, runs one
   test search, and writes what it found and what you should do next. When the sample listings
   look right, tick **Enabled** and click **OK**. **Test Search** re-runs the test with whatever is
   in the boxes.
3. Click **Search Now** (F5). Every ticked website is searched for every wanted stamp.
4. Results appear on the right. Rows marked **NEW** and highlighted first appeared in the most
   recent search. Double-click a row to open the listing in your browser.

### What a search does to the saved results

- A listing returned again stays, with its original "first seen" time.
- A listing returned for the first time is added and marked NEW.
- A listing no longer returned is removed.
- If a website's search **fails** (error, timeout, bot-check page), its earlier listings are left
  untouched and the Websites tab shows `FAILED` with the reason. Nothing is removed on a failure.
- Cancelling a search changes nothing.

### Website settings

| Field | Meaning |
|---|---|
| Search URL template | The address of a results page with `{query}` where the search words go. Add `{page}` where the page number goes if you want more than the first page. |
| Search words (format) | What is typed into the site's search. `{country}` and `{number}` are replaced, e.g. `{country} Scott {number}`. |
| Item link pattern | A regular expression matched against a link's path and query (the part after the site name). Links that match are listings, e.g. `^/item/\d+`. |
| Max pages | How many result pages to read when the template contains `{page}`. |
| Listing title must contain the Scott number | Keeps only listings whose title mentions the number as a whole token (`65` matches `SC#65`, not `1865`, `65a`, `$65` or `Lot 65`). |

## Data files

Everything is stored as JSON in `%APPDATA%\StampFinder` (**File > Open Data Folder**):

- `config.json` - settings, wanted stamps, websites
- `results.json` - current listings and each website's last search status
- `stampfinder.log` - activity log

Each save keeps the previous version as `.bak`. Set the `STAMPFINDER_HOME` environment variable to
use a different folder.

Settings without a screen are edited in `config.json` under `Settings` (close the app first):

| Setting | Default | Meaning |
|---|---|---|
| `DefaultCountry` | `US` | Pre-filled country for new wanted stamps |
| `DefaultQueryFormat` | `{country} Scott {number}` | Search words for newly added websites |
| `ResearchSampleNumber` | `65` | Scott number used for test searches when the want list is empty |
| `UserAgent` | `Mozilla/5.0 (compatible; StampFinder/1.0)` | How the app identifies itself to websites |
| `RequestTimeoutSeconds` | `30` | Per-request timeout |
| `DelayBetweenRequestsMs` | `2000` | Pause between requests, to be polite to the sites |
| `MaxResponseBytes` | `5000000` | Larger pages are skipped |
| `MaxFailuresPerSite` | `2` | After this many failures in one search, the rest of that site is skipped |
| `MaxLogLines` | `500` | Lines kept in the on-screen log |
| `MaxLogFileBytes` | `1000000` | Log file size before it is rotated |
| `NewResultColor` | `#FFF2A8` | Highlight colour for new listings |

## Known limitations

- **Sites that refuse automated visitors cannot be searched.** StampFinder fetches pages as a plain
  program, not a browser. In testing (December 2026) eBay, HipStamp, Kenmore, Henry Gitner
  and StampWorld answered `403`; Research reports this and
  leaves the site disabled. Such sites usually offer saved-search e-mail alerts or a developer API.
- **Sites that build their results with JavaScript** return an almost empty page to StampFinder;
  Research says so when it sees it.
- Sites whose robots.txt disallows their search are reported and left disabled.
- Only the first results page is read unless the template contains `{page}`.
- Listing recognition is by link shape. Unrelated links of the same shape (for example a
  "recommended products" strip) are filtered out only by the title-must-contain-the-number rule.
- Price is best-effort: the first price-looking text inside the listing's block; blank when none.
- Matching is on the Scott number only; the country is part of the search words, not verified in
  the title.
- Searches run when you click Search Now; there is no scheduler.
