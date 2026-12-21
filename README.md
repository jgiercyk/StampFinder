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
     listings are not shown, and the next finished search removes them for good.
   - **Edit**: click a stamp's row, change the boxes below, click **Save Changes**. Changing the
     country or number makes it a different stamp, so listings saved for the old one are dropped.
   - **List** (top of the tab): the list in use. **Custom list** is your own list, the one you
     add to and edit. **Import checklist...** (also File > Import ATA Checklist...) reads an ATA
     checklist spreadsheet (.xlsx) you own and makes a separate wanted list from it, named after
     the checklist. Only one list is in use at a time: searches and results are for the ticked
     stamps of that list. A checklist arrives with nothing ticked and is not edited here; you
     only tick what to search for. Importing the same checklist again replaces it and keeps your
     ticks. **Remove list** takes a checklist out of StampFinder (the spreadsheet is untouched).
   - **Mystic topic...** (also File > List from a Mystic Topic...) starts a list of your own
     from a topic of the Mystic Stamp Company catalogue, as the base for a combined list. Open
     **US Stamps** or **Worldwide**, open the categories below (for example US Stamps > Stamp
     Types, or Worldwide > Topical Stamps), pick a topic and click **Make List**. The list is
     called after the topic ("Telegraph - combined"), holds every Scott number the catalogue
     files under the topic, and arrives with nothing ticked. It is yours to edit: add numbers
     you find on eBay or HipStamp that Mystic does not carry with the boxes under the list, or
     from **Suggest by Topic** by typing this list's name in its list-name box (numbers already
     on the list are skipped). A set the catalogue sells as one item ("54-55") is listed as its
     stamps (54 and 55). Packets, coins and partial runs ("431//1258") are left out and counted
     in the Activity line. Reading takes about 3 seconds per 96 catalogue items.
     A "+" beside a category means it has topics below it. When a category is opened, the
     ones below it are checked one by one (a few seconds) and the "+" is taken off those with
     nothing below; a category without a "+" is a topic itself: click it, then Make List.
   - **Update from Mystic** (shown while such a list is in use) reads the topic again and adds
     the numbers the list does not have yet. Nothing on the list is changed or removed, so the
     numbers you added from other websites and your ticks stay; a number you removed by hand
     that Mystic still lists comes back. If the catalogue cannot be read in full, the list is
     left exactly as it was and the window says so.
   - **Find boxes** (under the Country choice, beside "Search results", and at the bottom of
     Suggest by Topic): type to show only the rows containing those words in any column, for
     example `1881`. Several words must all appear. It only changes what is shown; searches
     and saved results are not affected. On the wanted list, the tick box in the Search
     heading then ticks or unticks just the rows on show. Reset filters clears the results box.
   - **Listings column**: how many listings the last searches found for each ticked stamp, so
     scarce stamps stand out. **NA** means not available: every enabled website answered a
     search for the stamp and none has it. That is a different answer from 1, and from a
     blank, which means not known yet (the stamp is unticked, was never searched, or a website
     failed for it). A lot found for several of your stamps counts for each. Click the
     heading to sort by scarcity: NA first, then fewest listings.
   - **The tick box in the Search heading** ticks every stamp on the list in use, or unticks
     them all when every one is already ticked. It shows a filled box when only some are ticked.
     When a country is chosen (below), the box works on that country's stamps only.
   - **Ticking a range**: highlight several rows (drag down the list, or click the first and
     Shift+click the last; Ctrl+click picks single rows), then press **Space** or right-click
     and choose **Tick** or **Untick the highlighted rows**. Space ticks them all, or unticks
     them all when every one is already ticked. The suggestions table in **Suggest by Topic**
     works the same way.
   - **Country** (under List): show one country's stamps. It only changes what is shown: ticked
     stamps of other countries are still searched, and the line above the list always says how
     many of the whole list are ticked.
   - **Click the Country, Scott # or Notes heading** to sort the list by it; click again to
     reverse. The order is remembered.
   - On a checklist, **green rows** are stamps already on your custom list.
   - **Copy Selected to Custom List** (shown for a checklist): select one or more rows (Ctrl or
     Shift for several) and click it. The stamps are added to the custom list, ticked; stamps
     already there are skipped.
   - Changing the list hides the listings found for the other list. They are not deleted by the
     change, but the next finished search keeps listings only for the list then in use.
   - **Picture**: click the Scott number to open a pop-up with the stamp's catalogue picture from
     mysticstamp.com. Click the picture (or the link under it) to open that stamp's page at
     Mystic in your browser. The first look-up of a stamp takes a
     few seconds; after that the picture is remembered. Mystic sells United States stamps and has
     one picture per catalogue number, so for other countries, or a number Mystic does not picture,
     StampFinder next looks for a seller's photo: it searches each ticked website (eBay,
     HipStamp, and any you add) for that stamp and shows the photo from a listing that names the
     number, preferring a single stamp. The pop-up says it is a seller's photo and clicking it
     opens that listing. Only when no website has one does it show an image search, and says so.
2. **Websites tab** - click **Add...**, type the website's name or address, and click **Research**.
   StampFinder works out how the site can be searched, runs one test search, and writes what it
   found and what you should do next. When the sample listings look right, tick **Enabled** and
   click **OK**. **Test Search** re-runs the test with whatever is in the boxes.
3. Click **Search Now** (F5). Every ticked website is searched for every wanted stamp.
   The websites are searched at the same time. A website read as pages is asked for one page at a
   time with a pause between (it is somebody's shop, not a service); eBay's search service takes
   four searches at once. With **Skip stamps searched in the last 12 hours** ticked (top bar),
   a stamp a website was already searched for in that time is left alone, so a second click of
   Search Now only does what is still owed: the stamps you just added or ticked, the ones a site
   refused, and the ones a stopped search never reached. Untick it to search everything again.
4. Results appear on the right. Rows marked **NEW** and highlighted first appeared in the most
   recent search. Every row has a **Listing page** link to the listing's own page on the website:
   click the link (or double-click the row) to open it in your browser, or right-click to copy it.
   A listing without such a link is never stored.

   - **Suggest by Topic...** (top bar, or Search menu): pick a topic from the American Topical
     Association's list of checklist topics (only the topic names are read from its public
     page), or type your own. StampFinder searches the Mystic catalogue for the search words,
     which you can edit, and lists the US stamps it finds. With eBay keys stored it also reads
     the eBay listings filed under an **eBay topic** (eBay has about a hundred for US stamps;
     the nearest is picked for you and you can change it) and suggests the Scott numbers named
     in their titles by at least two different sellers. For **stamps of every country** it also
     searches eBay's stamp listings for each search word, once for all stamps and once for each
     part of the world, and suggests the Scott numbers in the titles; the country comes from the title or from the country category the seller
     used, and listings that quote Michel, Gibbons or Yvert numbers are skipped. US telegraph numbers
     such as "16T99" are read from a title with or without "Scott" or "#" in front. Tick the ones
     you want and click **Add Ticked to Custom List** (stamps already on it are marked), or type
     a name such as "Telegraph" and click **Add Ticked to This List** to put them on a list of
     their own. Such a list appears in the List box next to your checklists; unlike a checklist
     you can add to it, change it and remove stamps from it, and adding to the same name again
     extends it. The suggestions are a starting point, not a complete checklist.
   - Every filter sits in the framed boxes above the results (Show, Condition, Website, Listed,
     Type). Filters never change what a search fetches or saves: they only choose which of the
     found listings are shown, and the heading says "Showing X of Y found". **Reset filters**
     puts them all back.
   - **Export Results...** (top bar, or File > Export Results to Excel...) saves the listings
     on show as an Excel spreadsheet: the same rows, columns and order as the list, so the
     filters and sort apply (it tells you if filters left any out). The listing title and the
     Link column open the listing's page. The spreadsheet has two columns the list does not:
     **Listings for stamp** (how many listings that row's stamp has in all, the same figure as
     the wanted list's Listings column, whatever the filters hide) and **Picture** (a link to
     the listing's own picture; empty for listings found before pictures were kept, until
     the stamp is searched again). Use it to keep a search: results are replaced by the
     next search, the spreadsheet is yours.
   - **Click a column heading** to sort by it; click again to reverse. Prices, dates, IDs and
     Scott numbers sort by value. The order is remembered. Right-click a listing and choose
     **Default order** to go back to new listings first.
   - **Show** box, stamp drop-down: show only the listings for one Scott number, or "All stamps".
     It lists only the stamps ticked in the Search column.
   - **Seller, Condition and Type columns**: who is selling it, whether it is new (mint/unused),
     used or unspecified, and what it is - individual stamp, plate block, sheet, collection, year
     set, first day cover or other (pairs, strips, plain blocks, booklets). StampFinder reads these from the
     listing's title first, then from what the website says: eBay's category, or the item details
     HipStamp carries in its page. A listing that says nothing is an individual stamp of
     unspecified condition.
   - **Condition and Type tick boxes** above the results: tick the kinds you want to see. Several
     can be ticked at once. They are remembered between searches and when StampFinder is restarted.
     Sheet and Year set start unticked. The status bar says how many listings the boxes are hiding.
   - **Quantity** (a type): several loose copies of the one stamp sold together, such as
     "100 USED SCOTT #1173", "Lot of 50", "#1260 x 100" or "(5) stamps". The **Qty** column
     shows the count and **Each** the price divided by it (postage not included); both are
     blank for every other type. Tick only Quantity, and Used under Condition, to see just the
     bulk used copies, then click the Each heading to sort by price per stamp. Fewer than 5
     copies, sets, runs of numbers ("2111-16") and lots that say "different" or "mixed" are
     not a quantity. The count is whatever the seller wrote in the title, so check the listing.
   - **Website tick boxes**: one per website; untick one to hide its listings. A website added
     later starts ticked.
   - **Listed** drop-down: Any time, Today, This week (the last 7 days), This month (the last 30
     days) or Custom dates (pick the first and last day). It uses the day the website says the
     item was listed (the **Listed** column); when the website does not say, the day StampFinder
     first saw it. All of these choices are remembered like the Condition and Type boxes.
   - **ID column**: StampFinder's own number for each listing. A listing keeps its number for as
     long as it stays listed; numbers are not reused. Behind it StampFinder keeps a business key
     (website + the site's item number + listing day). After each search, saved listings the
     search no longer returned are removed; an item that comes back listed on a later day counts
     as a new listing with a new ID.
   - **Red rows** are collections: a title with collection, accumulation, batch, lot, set or a
     similar word (`GroupListingWords` in the settings). New ones are still bold. A run of catalogue
     numbers such as "Scott #1242-1260" that covers your stamp is also a collection, but not red.
   - **Never shown**: listings whose title has an unwanted word - baseball cards by default
     (`ExcludedListingWords` in the settings). For eBay, also put `260` (Stamps) in the website's
     **eBay category** box so non-stamp items are not returned in the first place.
   - **New only** (in the Show box): show only listings that first appeared in the last search.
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
| HipStamp API (official) | hipstamp.com | HipStamp's own search service. Needs your API key. Much faster than the built-in browser and never meets a bot check. |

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

### HipStamp

HipStamp can be read in the built-in browser with no key at all. With a key it is searched
through HipStamp's official API instead: every seller's active listings, about a quarter of a
second per stamp instead of five seconds, and no bot checks.

1. Ask HipStamp for an API key (https://hip-ecommerce.readme.io/reference/api-basics, "Get your
   API key"); they send one by e-mail.
2. In StampFinder: **File > HipStamp API Key...**, paste the key. It is encrypted with Windows
   for your account, kept in `credentials.json`, and never shown or logged.
3. StampFinder offers to switch your hipstamp.com website to the API. To do it by hand:
   Websites tab, select hipstamp.com, **Edit...**, set "How to read the site" to
   **HipStamp API (official)**, **Test Search**, OK. Choosing **Built-in browser** there
   switches back; the page settings are kept.

The API finds the same listings as the web pages, with the same seller, price, condition,
format, listing date and picture, so switching does not mark your saved listings as new. Each
search reads up to 100 listings per stamp per page (raise Max pages for more). HipStamp allows
10,000 requests a day and 10 a second; StampFinder sends two at a time with a pause.

### What a search does to the saved results

- A listing returned again stays, with its original "first seen" time.
- A listing returned for the first time is added and marked NEW.
- A listing no longer returned is removed.
- If a website's search **fails** (error, timeout, bot-check page), its earlier listings are left
  untouched and the Websites tab shows `FAILED` with the reason. Nothing is removed on a failure.
- A search saves what it has found every minute, and again when it is cancelled or the window
  is closed. The searches it had not reached leave their listings exactly as they were, so
  Search Now afterwards carries on with the rest.
- A website that answers "too many requests" (HTTP 429) is given a five-minute rest and then asked
  again for the same stamp, up to three times in one search. After that it is left alone for the
  rest of that search; its remaining stamps show as not searched, and the next Search Now picks
  them up. eBay allows 5,000 searches a day for one set of keys; when that is used up eBay is
  left alone until the next search.

### Website settings

| Field | Meaning |
|---|---|
| How to read the site | Plain web request, Built-in browser, eBay API or HipStamp API (see above). |
| eBay marketplace / category | eBay API only: marketplace code such as `EBAY_US`; optional category number. |
| Search URL template | The address of a results page with `{query}` where the search words go. Add `{page}` where the page number goes if you want more than the first page. |
| Search words (format) | What is typed into the site's search. `{country}` and `{number}` are replaced, e.g. `{country} Scott {number}`. |
| Item link pattern | A regular expression matched against a link's path and query (the part after the site name). Links that match are listings, e.g. `^/item/\d+`. |
| Max pages | How many result pages to read when the template contains `{page}`. |
| Listing title must contain the Scott number | Keeps only listings whose title mentions the number as a whole token (`65` matches `SC#65`, not `1865`, `65a`, `$65`, `Lot 65` or `set of 65`). A number that reads as a year (`1984`) only counts when the title marks it as a catalogue number (`Scott 1984`, `#1984`), because most titles give the year of issue. |
| Listing must be a stamp of the wanted country | Every country numbers its stamps from 1, so a search for `United Nations 1042` also returns US 1042 and Ghana 1042. For a stamp of another country the title or the eBay category must name the country (or one of its other names in `CountryOtherNames`: UN, PRC, USSR...). A US stamp is only dropped when eBay filed the listing under another country. Turn off with `MatchListingCountry`. |
| Listing must be from the stamp's era | When the stamp's notes and the listing title both give years and none are within `IssueYearTolerance` (15) of each other, the listing is another stamp with the same number (Maldives 186 of 1966 for a 1993 stamp). Turn off with `MatchIssueYear`. |
| Each listing is shown once | A listing found for several wanted stamps (a set `1983-1987`, or `1987` for both 1987 and 1987a) is shown under the stamp whose own number its title names, else the first of them on the list. |

## Data files

Everything is stored as JSON in `%APPDATA%\StampFinder` (**File > Open Data Folder**):

- `config.json` - settings, wanted stamps, websites
- `results.json` - current listings and each website's last search status
- `view.json` - the filter choices above the results (Condition, Type, Website, Listed)
- `stampfinder.log` - activity log
- `credentials.json` - eBay keys and HipStamp API key (secrets encrypted for your Windows account)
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
| `DelayBetweenRequestsMs` | `2000` | Pause between requests to a website read as pages, to be polite to it |
| `MaxResponseBytes` | `5000000` | Larger pages are skipped |
| `MaxFailuresPerSite` | `2` | After this many failures in a row, the rest of that site is skipped for this search |
| `ApiParallelRequests` | `4` | Searches of eBay's search service running at once |
| `ApiDelayBetweenRequestsMs` | `0` | Pause each of them takes between its requests |
| `SearchFreshHours` | `12` | A website/stamp search done within this many hours is skipped while the Skip box is ticked |
| `SearchSaveEverySeconds` | `60` | How often a running search saves what it has found |
| `RateLimitPauseSeconds` | `300` | Rest given to a website that answers "too many requests" |
| `RateLimitMaxPauses` | `3` | How many such rests one search gives a website before leaving it alone |
| `MaxLogLines` | `500` | Lines kept in the on-screen log |
| `MaxLogFileBytes` | `1000000` | Log file size before it is rotated |
| `NewResultColor` | `#FFF2A8` | Highlight colour for new listings |
| `GroupResultColor` | `#FF9E9E` | Highlight colour for collections |
| `GroupListingWords` | `collection`, `accumulation`, `batch`, `lot`, `group`, `set`, ... | Words that make a listing a Collection. Whole words only; plurals match too |
| `GroupNumberedLabelWords` | `lot` | Words that are just a label when a number follows, so "Lot 126" is not a collection but "Lot of 12" is |
| `PlateBlockWords`, `SheetWords`, `FirstDayCoverWords` | `plate block`, `pb` / `sheet`, `full pane` / `fdc`, `first day`, `cachet`, ... | Words for those types |
| `MultipleListingWords` | `pair`, `block`, `strip`, `pane`, `booklet`, ... | Words for the "Other" type (another multiple of the one stamp) |
| `YearSetWords` | `year set`, `full year`, `complete year`, ... | Words for the Year set type. Plain `year` is left out because of stamp names like "Lunar New Year" |
| `SingleStampWords` | `single` | Words that make a listing an individual stamp even if a collection word is also there |
| `NewConditionWords`, `UsedConditionWords` | `mint`, `mnh`, `unused`, `og`, ... / `used`, `cancelled`, `cto`, ... | Words for condition. A listing with both, or neither, is Unspecified |
| `ExcludedListingWords` | `baseball`, `topps`, `trading card`, ... | Words for listings you never want shown |
| `ScottRangeSeparators`, `MaxScottRangeSpan` | `-`, `/`, `to`, `thru` / `200` | How a run of catalogue numbers is recognised; a wider "run" is taken as a number beside a year |
| `PageDataRoots` | `__NUXT__`, `__NEXT_DATA__` | Page variables searched for a site's own listing data (built-in browser only) |
| `CatalogPictureCaptionSeparator`, `CatalogPicturePlaceholderMarkers` | ` - ` / `coming-soon` | How the catalogue captions its pictures, and what marks its "no picture yet" stand-in |
| `EbayDeveloperSiteUrl`, `EbayKeysPageUrl` | `https://developer.ebay.com`, `.../my/keys` | Links shown in the eBay research instructions |
| `ListedThisWeekDays`, `ListedThisMonthDays` | `7`, `30` | How many days back, counting today, "This week" and "This month" reach |
| `PageDataSellerKeys`, `PageDataConditionKeys`, `PageDataFormatKeys`, `PageDataListedKeys` | `username`, `seller` / `condition` / `stamp_format`, `format` / `start_time`, `created_at` | Field names looked for in a page's own listing data (built-in browser only) |
| `BrowserSettleMs` | `2500` | How long the built-in browser lets a page's scripts run before reading it |
| `BrowserChallengeWaitSeconds` | `15` | How long it waits for a bot-check page to clear by itself |
| `EbayTokenUrl`, `EbaySearchUrl`, `EbayScope` | eBay production values | eBay API addresses |
| `EbayDefaultMarketplaceId` | `EBAY_US` | Marketplace used when an eBay address is not recognised |
| `EbayPageSize` | `200` | Listings requested per eBay page (eBay's maximum is 200) |
| `HipStampSearchUrl`, `HipStampKeyHeader` | HipStamp's values | HipStamp API address (must be https) and the header the key travels in |
| `HipStampHosts` | `hipstamp.com`, `www.hipstamp.com` | Websites offered the HipStamp API once a key is stored |
| `HipStampPageSize` | `100` | Listings requested per HipStamp page (HipStamp's maximum is 100) |
| `HipStampParallelRequests`, `HipStampDelayBetweenRequestsMs` | `2`, `250` | How many HipStamp searches run at once and the pause each takes between requests |
| `HipStampTimeZoneId` | `Eastern Standard Time` | HipStamp gives listing times as US Eastern clock time |
| `HipStampDollarCurrency` | `USD` | Prices in this currency show as `$5.00`; others as `5.00 EUR` |
| `CatalogPictureSiteName` | `mysticstamp.com` | Name shown for the dealer catalogue the stamp picture comes from |
| `CatalogPictureSearchUrlTemplate` | `https://www.mysticstamp.com/shop/?search_query={query}` | Catalogue search page read (through the built-in browser) when a Scott number is clicked |
| `CatalogPictureQueryFormat` | `{number}` | Search words sent to the catalogue |
| `CatalogPictureCountries` | `US`, `USA`, `United States` | Countries the catalogue covers; other stamps go straight to the image search |
| `StampPictureUrlTemplate` | `https://www.bing.com/images/search?q={query}` | Image search shown when the catalogue has no picture of the stamp |
| `ListingPictureCandidates` | `3` | Listing photos tried per website when one will not download |
| `PageDataImageKeys` | `images`, `image`, ... | Names of the field holding a listing's photo in a website's page data |
| `StampPictureQueryFormat` | `{country} Scott {number} stamp` | Search words used for that image search |

## Known limitations

- **Mystic topic lists** come from the product search service behind Mystic's own category
  pages (settings `CatalogTopic...`). If Mystic changes that service, Make List and Update
  report that the topic was NOT read and change nothing. A topic of more than 5,760 catalogue
  items (`CatalogTopicMaxPages` x `CatalogTopicPageSize`) is refused; pick a narrower one.
  Country names are Mystic's spellings ("Korea, Dem. People's Republic"), which a website may
  know under another name. Only the catalogue's "AC" and "MDS" stock prefixes are known to be
  its own numbers, not Scott numbers; another such prefix would be listed as a stamp.

- **ATA checklists belong to the American Topical Association** and are for its members. An
  imported checklist is kept only in your own data folder (`config.json`); it is never sent
  anywhere and must not be shared. The importer expects the ATA layout: a sheet with `Country`
  and `Scott` column headings. Rows without a usable Scott number are skipped and counted.
- Checklist countries are spelled out ("Argentina"); how well a website finds a non-US stamp
  depends on that website's search.

- **The stamp picture is Mystic's one catalogue picture for that number.** Mystic does not publish
  separate mint and used photos; the picture is whichever example they photographed (usually an
  unused one). The stamp is found by the caption Mystic puts on its pictures ("65 - 1861-62 3c
  Washington..."), so if Mystic changes that convention the pop-up falls back to the image search.

- eBay only issues tokens for a Production keyset once its Marketplace Account Deletion notice has
  been answered (the exemption fits: StampFinder stores no eBay user data). Until then every eBay
  search fails with "eBay rejected the API keys (HTTP 401)".
- The built-in browser's profile folder (`browser/`: cookies and cache) is managed by the WebView2
  runtime and has no size limit set by StampFinder. It can be deleted while StampFinder is closed.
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
