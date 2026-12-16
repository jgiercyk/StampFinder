# StampFinder

Keeps a want list of stamps by Scott catalogue number, searches the websites you choose for them,
and shows what is currently listed. Each new search removes listings that are gone and highlights
listings that were not there last time.

## Requirements

- Windows with the .NET 6 Desktop Runtime (the .NET 6 SDK to build).
- Microsoft Edge WebView2 Runtime for the built-in browser (part of Windows 11).
- For eBay only: your own eBay developer keys (free; see "eBay" below).

## Build and run

```
dotnet build
dotnet run --project src/StampFinder.App
dotnet test
```

## Using it

1. **Wanted Stamps tab** - type a country (default `US`) and a Scott number (`65`, `C3a`, `RW1`),
   optionally a note, and click **Add New**.
   - **Search** tick box: untick a stamp to leave it on the list but skip it in searches. Its
     listings disappear from the results while it is unticked and come back when it is ticked again.
   - **Edit**: click a stamp's row, change the boxes below, click **Save Changes**. Changing the
     country or number makes it a different stamp, so listings saved for the old one are dropped.
   - **Picture**: click the Scott number to open a pop-up with the stamp's catalogue picture from
     mysticstamp.com, with a link to that stamp's page there. The first look-up of a stamp takes a
     few seconds; after that the picture is remembered. Mystic sells United States stamps and has
     one picture per catalogue number, so for other countries, or a number Mystic does not picture,
     the pop-up shows an image search instead and says so (those are other people's photos).
2. **Websites tab** - click **Add...**, type the website's name or address, and click **Research**.
   StampFinder works out how the site can be searched, runs one test search, and writes what it
   found and what you should do next. When the sample listings look right, tick **Enabled** and
   click **OK**. **Test Search** re-runs the test with whatever is in the boxes.
3. Click **Search Now** (F5). Every ticked website is searched for every wanted stamp.
4. Results appear on the right. Rows marked **NEW** and highlighted first appeared in the most
   recent search. Every row has a **Listing page** link to the listing's own page on the website:
   click the link (or double-click the row) to open it in your browser, or right-click to copy it.
   A listing without such a link is never stored.

   - **Show stamp** drop-down: show only the listings for one Scott number, or "All stamps".
     It lists only the stamps ticked in the Search column.
   - **Red rows** are listings whose title says they are more than one stamp: a multiple of one
     stamp (pair, block, plate block, strip) or a group (collection, accumulation, batch, lot,
     set and similar words). New ones are still bold. The word lists are in the settings
     (`MultipleListingWords`, `GroupListingWords`).
   - **Never shown**: listings whose title has an unwanted word - sheets and baseball cards by
     default (`ExcludedListingWords` in the settings). For eBay, also put `260` (Stamps) in the
     website's **eBay category** box so non-stamp items are not returned in the first place.
   - **Number ranges** such as "Scott #1242-1260" that cover your stamp are listed but never red.
   - **All listings / Individual stamps only / Not individual stamps** drop-down: show everything,
     only single stamps, or only the multiples, groups and number ranges.
   - **Show new only**: show only listings that first appeared in the last search.
   - **Clear Results**: removes every saved listing and empties the log (it asks first). The next
     search then shows everything it finds as NEW.
   - Starting a search empties the results window and the log; the results reappear when the
     search finishes. The saved listings are only replaced then, so cancelling brings them back.

### How a website is read

Research picks one of three methods; you can change it under **How to read the site**.

| Method | When | Notes |
|---|---|---|
| Plain web request | Sites that answer an ordinary program | Fastest. Tried first. |
| Built-in browser | Sites that refuse a plain request or build their pages with scripts | Pages load in a browser inside StampFinder (hidden while searching). If a site shows a check or wants a sign-in, open **View > Browser Window**, deal with it once, and it is remembered. |
| eBay API (official) | Any eBay address | eBay's own search service. Needs your developer keys. |

Research still reads the site's robots.txt in either web mode and will not test a search the site
disallows; it tells you and leaves the site disabled.

### eBay

eBay does not allow programs to read its web pages, so StampFinder uses eBay's Browse API.

1. Create a free developer account at https://developer.ebay.com.
2. On https://developer.ebay.com/my/keys create a **Production** keyset.
3. eBay activates the keyset only after you subscribe to, or opt out of, "Marketplace Account
   Deletion" notifications (the Notifications link next to the App ID). StampFinder stores no eBay
   user data, so the opt-out applies.
4. In StampFinder: **File > eBay API Keys...**, paste the App ID (Client ID) and Cert ID (Client
   Secret). The secret is encrypted with Windows for your account, kept in `credentials.json`,
   and never shown or logged.
5. Add `ebay` (or `ebay.co.uk`, `ebay.de`, ...) on the Websites tab, **Test Search**, tick Enabled.

Each eBay search reads up to 200 listings per stamp per page (raise Max pages for more). An
optional eBay category number narrows the search.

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
| How to read the site | Plain web request, Built-in browser, or eBay API (see above). |
| eBay marketplace / category | eBay API only: marketplace code such as `EBAY_US`; optional category number. |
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
- `credentials.json` - eBay keys (secret encrypted for your Windows account)
- `browser/` - the built-in browser's profile (cookies, sign-ins)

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
| `GroupResultColor` | `#FF9E9E` | Highlight colour for listings that are a group of stamps (collection, lot, set...) |
| `GroupListingWords` | `collection`, `accumulation`, `batch`, `lot`, `group`, `set`, ... | Title words that mark a listing as a group of stamps. Whole words only; plurals match too. Add or remove words to taste |
| `ExcludedListingWords` | `sheet`, `sheetlet`, `baseball`, `topps`, `trading card`, ... | Title words for listings you do not want; they are never shown or counted |
| `MultipleListingWords` | `pair`, `block`, `strip`, `pane`, ... | Title words that mark a listing as several copies of one stamp (also shown red) |
| `ScottRangeSeparators` | `-`, `/`, `to`, `thru`, ... | What joins the two numbers of a catalogue-number range in a title |
| `GroupNumberedLabelWords` | `lot` | Words that are just a label when a number follows, so "Lot 126" is not treated as a group but "Lot of 12" is |
| `BrowserSettleMs` | `2500` | How long the built-in browser lets a page's scripts run before reading it |
| `BrowserChallengeWaitSeconds` | `15` | How long it waits for a bot-check page to clear by itself |
| `EbayTokenUrl`, `EbaySearchUrl`, `EbayScope` | eBay production values | eBay API addresses |
| `EbayDefaultMarketplaceId` | `EBAY_US` | Marketplace used when an eBay address is not recognised |
| `EbayPageSize` | `200` | Listings requested per eBay page (eBay's maximum is 200) |
| `CatalogPictureSiteName` | `mysticstamp.com` | Name shown for the dealer catalogue the stamp picture comes from |
| `CatalogPictureSearchUrlTemplate` | `https://www.mysticstamp.com/shop/?search_query={query}` | Catalogue search page read (through the built-in browser) when a Scott number is clicked |
| `CatalogPictureQueryFormat` | `{number}` | Search words sent to the catalogue |
| `CatalogPictureCountries` | `US`, `USA`, `United States` | Countries the catalogue covers; other stamps go straight to the image search |
| `StampPictureUrlTemplate` | `https://www.bing.com/images/search?q={query}` | Image search shown when the catalogue has no picture of the stamp |
| `StampPictureQueryFormat` | `{country} Scott {number} stamp` | Search words used for that image search |

## Known limitations

- **The stamp picture is Mystic's one catalogue picture for that number.** Mystic does not publish
  separate mint and used photos; the picture is whichever example they photographed (usually an
  unused one). The stamp is found by the caption Mystic puts on its pictures ("65 - 1861-62 3c
  Washington..."), so if Mystic changes that convention the pop-up falls back to the image search.

- **The eBay connector has not been run against eBay itself.** It was built from eBay's published
  API specification and tested against a stand-in; the first real test needs your keys.
- The built-in browser was verified on HipStamp (December 2026). Other sites that refused a plain
  request have not each been tried; a site can still block the browser or demand a check, in which
  case Research says so and points you to View > Browser Window.
- Sites whose robots.txt disallows their search are reported and left disabled.
- Only the first results page is read unless the template contains `{page}` (eBay: Max pages).
- Listing recognition on web pages is by link shape. Unrelated links of the same shape (for
  example a "recommended products" strip) are filtered out only by the
  title-must-contain-the-number rule.
- Title and price come from the elements the site marks as title/price when it does so, otherwise
  from the link text and the first price-looking text near it; price is blank when none is found.
- Matching is on the Scott number only; the country is part of the search words, not verified in
  the title.
- Searches run when you click Search Now; there is no scheduler.
