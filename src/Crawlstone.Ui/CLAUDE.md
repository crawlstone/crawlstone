# The design system

- `<Group>/<Family>/` holds one component with its parts. The namespace is the folder, so never name a family like a
  type: `Sidebars`, not `Sidebar`.
- A new family needs its `@using` in two `_Imports.razor`: here and in `src/Crawlstone/Components`.
- Nothing here knows the app. What a component needs of it is an interface the app implements, as `ILiveRows` is.
- `overlay.js` closes a `Dialog` or `Sheet` on a click outside, not `closedby`, which would lose what was typed.
- Assets are served under `_content/Crawlstone.Ui/`. Name them without a leading slash, since a host may run under a
  path; its pages need a `<base>`.
- Look in Maxi10022/outreach (`src/Outreach.Ui/`) before you write a base component. A port replaces its `.resx`
  strings with literals.

@../Crawlstone/Components/CLAUDE.md
