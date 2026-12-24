# The design system

- `<Group>/<Family>/` holds one component with its parts and enums, or a few that are chosen between (`Toggles`:
  `Checkbox`, `Switch`). What several families of a group share stands in the group's root. Tests mirror it in
  `src/Crawlstone.Ui.Tests`, with `Support/` one per group.
- The namespace is the folder, so a family is never named like a type or a member its code uses: `Sidebars`, not
  `Sidebar`; `TabLists`, since the component is `Tabs`. A plural that isn't a type is the usual way out.
- A new family needs its `@using` in three `_Imports.razor`: here, in `src/Crawlstone/Components` and in
  `src/Crawlstone/Features`.
- Nothing here knows the app. What a component needs of it is an interface the app implements, as `ILiveRows` is.
- Assets are served under `/_content/Crawlstone.Ui/`; a script's `ModulePath` and an image's address start with it.

The traps of pages and components hold here too:

@../Crawlstone/Components/CLAUDE.md
