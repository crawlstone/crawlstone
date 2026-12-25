# The design system

- `<Group>/<Family>/` holds one component with its parts. The namespace is the folder, so never name a family like a
  type: `Sidebars`, not `Sidebar`.
- A new family needs its `@using` in three `_Imports.razor`: here, in `src/Crawlstone/Components` and in
  `src/Crawlstone/Features`.
- Nothing here knows the app. What a component needs of it is an interface the app implements, as `ILiveRows` is.
- Assets are served under `/_content/Crawlstone.Ui/`.
- Look in Maxi10022/outreach (`src/Outreach.Ui/`) before you write a base component. A port replaces its `.resx`
  strings with literals.

@../Crawlstone/Components/CLAUDE.md
