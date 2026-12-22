# Traps: pages and components, those in `Features/*/Pages` too

- A component that serves several routes without parameters isn't rendered again when a navigation stays on it:
  subscribe to `LocationChanged`.
- `DataTableColumn.Width` is a percentage, not pixels: two large widths squeeze the other columns to nothing.
- The shell cascades the browser's `TimeZoneInfo` to the page. Show a moment with `RelativeTime`, which reads it; the
  server's own zone is UTC.
- A page's words for an enum come from `Components/Words/EnumLabels.cs`; a new value needs its label there.
- `value="@..."` beside `@oninput` loses typed letters when the server is away: an older render overwrites newer
  typing. Bind with `@bind:get`, `@bind:set` and `@bind:event="oninput"`; `tools/qa/typing.js` shows it.
- A filter the query string holds is a `FilterInput`: a page that writes its own navigation back into a field
  overwrites newer typing.
- A Blazor pointer, wheel or scroll handler sends every move over the circuit. Report changes from a script, as
  `PointerHighlight` does for lists; `PointerConventionTests` refuses the handlers and `tools/qa/hover.js` counts.
- No suite test runs `wwwroot/js/pointer.js`: a change of it runs `tools/qa/hover.js` against the running app.
- A table that others add to while it is read takes its rows from `LiveRows`: `Show(load, countNew)` per filter,
  `Provider` for the `DataTable`, `NewCount` and `ShowNew` for a `NewRowsButton`. Reload it with `ShowNew`, never on an
  update. Any other live page takes `LiveRefresh` and hands the token it gets to every query. `tools/qa/live.js` checks.
- Rows that change while read get `LiveRows`' `RowRefresh` (read by id) and `DataTable.Live`, both or neither: the rows
  on screen are swapped where they stand, and a dropped page comes back by its ids. `tools/qa/jobs-live.js` checks.
- A second Escape closes a dialog the page holds open, and raises `OnClosed`. A dialog that must stay, such as one
  showing a secret, checks its `Open` there before it takes itself away, as `KeyDialogBase` does.
- Over a slow line a click on a button that is gone still reaches its handler, and a second submit runs after the first.
  A change that can't be shown again checks its state in the handler, not through `Disabled` alone, as `KeyDialogBase`
  does; `tools/qa/new-key.js` tries every order.
- A page's first render comes before `OnParametersSet` while `OnInitializedAsync` waits. A query that asks for an
  action is dropped from the address only once `OnParametersSet` has seen it, as `ApiKeysPage` does.
- Text of a fetched page is shown as text, or through the playground's `SafeMarkdown`, never as a `MarkupString`: Markdig
  copies a reference's address for each use while it parses, so a small text fills gigabytes without its guards.
- A field's `maxlength` bounds what one key sends over the circuit: SignalR closes it at 32 KB (`FieldLimits`).
- `Tabs` within `Tabs` need the same `Variant`, or the outer one's look shows on the inner one.
- A message from the browser may hold 32 KB, a longer one ends the circuit: take a large text as a stream
  (`ProxyImporter.razor.js`). For `InvokeAsync<IJSStreamReference>` the script returns the bytes themselves.
- `DataTable` rows are keyed: a row, its menu and its focus belong to the item, or to what `ItemKey` names (give one
  when items change in place). Virtualize scrolls its box on Home and End from any control inside, prevented or not;
  `keyboard.js` hides those two from the box for a widget that handles them.
- A click over a slow line was meant for what the browser showed then. An action that ends something for good goes with the
  version the browser has shown for certain (`BrowserEcho`, `SettingRow`), never with the newest: `State.Version` at the
  moment of the click undoes unseen what somebody else just did. `tools/qa/secret-conflict.js` checks.
- `Virtualize` can leave a `DataTable` blank: it keeps its box at the bottom after End, and takes what a spacer tells
  after its own anchor restore for its own scrolling. `data-table.js` sees to both; `tools/qa/table-end.js` checks.
