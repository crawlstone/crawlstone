# Traps: pages and components, those in `Features/*/Pages` too

- A component that serves several routes without parameters isn't rendered again when a navigation stays on it:
  subscribe to `LocationChanged`.
- `DataTableColumn.Width` is a percentage, not pixels: two large widths squeeze the other columns to nothing.
- The shell cascades the browser's `TimeZoneInfo` to the page. Show a moment with `RelativeTime`, which reads it; the
  server's own zone is UTC.
- A page's words for an enum come from `Components/Words/EnumLabels.cs`; a new value needs its label there. The
  search providers have theirs in `Features/Searching`, since a setting holds them too.
- `value="@..."` beside `@oninput` loses typed letters when the server is away: an older render overwrites newer
  typing. Bind with `@bind:get`, `@bind:set` and `@bind:event="oninput"`; `tools/qa/typing.js` shows it.
- A filter the query string holds is a `FilterInput`: a page that writes its own navigation back into a field
  overwrites newer typing.
- A Blazor pointer, wheel or scroll handler sends every move over the circuit. Report changes from a script, as
  `PointerHighlight` does for lists; `PointerConventionTests` refuses the handlers and `tools/qa/hover.js` counts.
- No suite test runs `js/pointer.js` of `Crawlstone.Ui`: a change of it runs `tools/qa/hover.js` against the running app.
- A table that others add to while it is read takes its rows from `LiveRows`: `Show(load, countNew)` per filter,
  `Provider` for the `DataTable`, `NewCount` and `ShowNew` for a `NewRowsButton`. Reload it with `ShowNew`, never on an
  update. Any other live page takes `LiveRefresh` and hands the token it gets to every query. `tools/qa/live.js` checks.
- Rows that change while read get `LiveRows`' `RowRefresh` (read by id) and `DataTable.Live`, both or neither: the rows
  on screen are swapped where they stand, and a dropped page comes back by its ids. `tools/qa/jobs-live.js` checks.
- A second Escape closes a dialog the page holds open, and raises `OnClosed`. A dialog that must stay, such as one
  showing a secret, checks its `Open` there before it takes itself away, as `KeyDialogBase` does.
- `Button`, `IconButton`, `RowButton`, `Form` and the entries of a menu and a palette start their action once:
  `ActionGate` opens when the browser acknowledged the render after it. So the handler returns the task of the whole
  action; what it leaves running behind it is not covered. `Repeats` lets every press count: a toggle, a step, nothing
  that hurts twice.
- Two different buttons are two gates. "Confirm" and then "Cancel" over a slow line both arrive: a change that can't be
  shown again checks its state in the handler, not through `Disabled` alone, as `KeyDialogBase` does;
  `tools/qa/new-key.js` tries every order.
- A component with an `ActionGate` of its own calls `RenderBegins()` first in its markup and `RenderShown()` in
  `OnAfterRender`, or the gate opens too early. bUnit acknowledges at once: only `tools/qa/twice.js` sees a slow line.
- `<Form Class="x">` has the page's class but not its CSS scope: write `.around ::deep .x`, with an element around it.
- Never call `FocusAsync` of an `ElementReference`: `FocusIfRenderedAsync` forgives one that is gone, `TryFocusAsync`
  tells.
- A page handles no press itself: no `@onclick`, `@onpointerdown` and the like on an element or a component, no raw form
  with `@onsubmit`, and no `OnClick` on a submit button, which has no gate. `PressConventionTests` refuses all of them.
- `js/presses.js` of `Crawlstone.Ui` drops every click with a `detail` over 1 on a control, and a held Enter, before Blazor sees
  them. A script test of two presses uses `element.click()`; `tools/qa/presses.js` has the ways to press twice.
- A menu takes the focus in the browser as it opens (`autofocus`, `openOnArrows`), a round trip before the server knows:
  its keys and clicks arrive while `Open` is still false, and count.
- `FilterInput` hands its text on when the field is left, also by a link the browser follows at once, and
  `Navigation.Uri` is the old address until the browser answered. So a page keeps its filters with `FilterAddress`,
  which leads nobody back and loses no other filter; a convention test refuses the rest, `tools/qa/clear.js` checks.
- A button that clears filters has `data-clears-filters`: `js/filters.js` empties the fields at the press, or the
  server's answer wipes what was typed since.
- A page's first render comes before `OnParametersSet` while `OnInitializedAsync` waits. A query that asks for an
  action is dropped from the address only once `OnParametersSet` has seen it, as `ApiKeysPage` does.
- Text of a fetched page is shown as text, or through the playground's `SafeMarkdown`, never as a `MarkupString`:
  Markdig copies a reference's address for each use while it parses, so a small text fills gigabytes without its guards.
- A field's `maxlength` bounds what one key sends over the circuit: SignalR closes it at 32 KB (`FieldLimits`).
- `Tabs` within `Tabs` need the same `Variant`, or the outer one's look shows on the inner one.
- A message from the browser may hold 32 KB, a longer one ends the circuit: take a large text as a stream
  (`ProxyImporter.razor.js`). For `InvokeAsync<IJSStreamReference>` the script returns the bytes themselves.
- `DataTable` rows are keyed: a row, its menu and its focus belong to the item, or to what `ItemKey` names (give one
  when items change in place). Virtualize scrolls its box on Home and End from any control inside, prevented or not;
  `keyboard.js` hides those two from the box for a widget that handles them.
- A click over a slow line was meant for what the browser showed then. An action that ends something for good goes with the
  version the browser has shown for certain (`RenderWatch`, `SettingRow`), never with the newest: `State.Version` at the
  moment of the click undoes unseen what somebody else just did. `tools/qa/secret-conflict.js` checks.
- A secret that is shown once goes through `Components/Secrets`: `SecretKeeper` holds the rules, `SecretDialog` and
  `SecretLock` keep it on screen, `BrowserEcho` asks whether the browser is there before one is made. A component
  watched by `RenderWatch` calls `RenderBegins` first in its markup, or an older render counts as seen.
- `Virtualize` can leave a `DataTable` blank: it keeps its box at the bottom after End, and takes what a spacer tells
  after its own anchor restore for its own scrolling. `data-table.js` sees to both; `tools/qa/table-end.js` checks.
- `OnAfterRender` may answer an older render than the state it reads: over a slow line, and Blazor holds renders back
  after a burst of typing. Focus that follows a change takes `DeferredFocus`; bUnit can't see it.
- A focus the server moves after a round trip goes through `FocusModule` (`js/focus.js`), which leaves alone whoever
  has gone on; a plain `FocusAsync` there takes the focus from them.
- A page arrived at with a modal dialog is inert, so `focusHeading` waits for the dialog's `close`. No suite test runs
  `browser.js` or `focus.js`: a change of them runs `tools/qa/f34.js` against the running app.
- A page that changes its own route (`/settings` to its first section) tells `HeadingFocus.StaysFor` first, or the
  heading takes the focus from whoever is busy there.

## Where the `dotnet-blazor` skills don't fit

- Nothing is prerendered (`App.razor.cs`): `support-prerendering` and `[PersistentState]` have no use here.
- No `async void` handler for an outside event, which `author-component` recommends: a throw on a dead circuit would end
  the process. Hand the work to `LiveFeed` or `LiveRefresh`, which watch it.
- `Task.Delay` and timers take the injected `TimeProvider`; the overloads without it don't build.
- Forms are our `Form` and `FormField`, not `EditForm`; components are our own, never Syncfusion or Ignite UI.
- Accessibility is required (`docs/ui-rules.md`), not the "gold-plating" `author-component` calls it.
- Sign-in is Authentik (`configure-auth` assumes ASP.NET Core Identity), and data comes from Marten, not a `DbContext`.
