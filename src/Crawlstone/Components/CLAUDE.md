# Traps: pages and components

Convention tests refuse raw press handlers, pointer handlers, direct `FocusAsync` calls and hand-kept filters, and name
the component to use.

The suite doesn't run the browser scripts, and bUnit has no slow line. After a change to what is named here, run its
script in `scripts/qa/` against the running app:

| Changed | Run |
|---|---|
| `pointer.js` | `hover.js` |
| `overlay.js`, a dialog, what a control does on hover | `outside.js` |
| `browser.js`, `focus.js` | `focus-slow.js` |
| `data-table.js` | `table-end.js` |
| `ActionGate`, `presses.js` | `twice.js` |
| fields, filters | `typing.js`, `clear.js` |
| `Form`, validation | `validation.js` |
| live tables | `live.js`, `jobs-live.js` |
| setup, sign-in, the account page | `sign-in.js` |
| a secret shown once, the signing secret | `new-key.js`, `secret-conflict.js` |
| how Activity, the shell or the dark theme looks | `readme-shot.js`, then look at the picture and commit it with the change |

A component's C# goes in `@code`, and a `.razor.cs` needs a reason; see "A component's C#" in the root `CLAUDE.md`.

## Typing and filters

- Bind a field with `@bind:get`, `@bind:set` and `@bind:event="oninput"`. `value` beside `@oninput` loses letters on a
  slow line.
- A text field is validated on submit and then with every letter while it is wrong, never on leaving: a message that
  comes or goes then moves the button under the click.
- A filter in the query string is a `FilterInput`, and the page keeps its filters with `FilterAddress`:
  `Navigation.Uri` is the old address until the browser answered.
- A button that clears filters has `data-clears-filters`, or the server's answer wipes what was typed since.
- One message from the browser may hold 32 KB, a longer one ends the circuit. Bound fields with `FieldLimits`, and take
  a large text as a stream (`ProxyImporter.razor.js`).

## Presses

- Buttons, `Form` and menu entries start their action once, through `ActionGate`. Return the task of the whole action:
  what runs on behind it isn't covered. `Repeats` lets every press count, for toggles and steps only.
- A component with its own `ActionGate` calls `RenderBegins()` first in its markup and `RenderShown()` in
  `OnAfterRender`.
- Two buttons are two gates: "Confirm" and "Cancel" can both arrive. If the result can't be shown again, check the state
  in the handler, not only through `Disabled`.
- A click was meant for what the browser showed then. An action that ends something for good sends the version shown
  (`RenderWatch`, `SecretSection`), never the newest.
- `presses.js` drops clicks with a `detail` over 1 and a held Enter. To press twice in a script, use `element.click()`
  or `scripts/qa/presses.js`.
- A menu's keys and clicks can arrive while `Open` is still false on the server. They count.

## Focus and dialogs

- Use `DeferredFocus` for focus that follows a change, and `FocusModule` for focus after a round trip: it leaves alone
  whoever has moved on.
- A second Escape closes a dialog the page holds open and raises `OnClosed`. One that must stay checks its `Open` there,
  as `KeyDialogBase` does.
- A secret shown once goes through `Components/Shared`, which with `Common/Secrets` holds all its rules.

## Live data and tables

- A table that others add to takes its rows from `LiveRows`, reloaded with `ShowNew`, never on an update. Any other
  live page takes `LiveRefresh` and passes its token to every query.
- Rows that change while read need both `RowRefresh` and `DataTable.Live`.
- Give a `DataTable` an `ItemKey` when items change in place: a row's menu and focus belong to its key.
- `DataTableColumn.Width` is a percentage, not pixels.

## Rendering

- A component that serves several routes without parameters doesn't render again when a navigation stays on it.
  Subscribe to `LocationChanged`.
- The first render comes before `OnParametersSet` while `OnInitializedAsync` waits. Drop an action from the query only
  once `OnParametersSet` has seen it.
- Show text of a fetched page as text or through `SafeMarkdown`, never as a `MarkupString`.
- Show times with `RelativeTime`, which knows the browser's zone. Words for an enum stand in `EnumLabels.cs`,
  those for a setting's choices in its `EditableSetting`, where the audit log reads them too.
- `<Form Class="x">` doesn't get the page's CSS scope. Write `.around ::deep .x`.

## Where the `dotnet-blazor` skills don't fit

Nothing is prerendered. Forms are our `Form` and `FormField`. Never use `async void` for an outside event: hand it to
`LiveFeed` or `LiveRefresh`. Sign-in is ours (`Accounts/`, `Security/`), without ASP.NET Identity, and
data comes from Marten.
