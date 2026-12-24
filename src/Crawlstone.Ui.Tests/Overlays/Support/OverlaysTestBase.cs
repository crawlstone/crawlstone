using Crawlstone.Ui;
using Crawlstone.Ui.Forms.Fields;
using Crawlstone.Ui.Foundations.Buttons;
using Crawlstone.Ui.Overlays;
using Crawlstone.Ui.Overlays.Comboboxes;
using Crawlstone.Ui.Overlays.Commands;
using Crawlstone.Ui.Overlays.Menus;
using Crawlstone.Ui.Overlays.Toasts;
using Crawlstone.Ui.Primitives.Keyboard;
using Crawlstone.Ui.Primitives.Pointer;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Microsoft.JSInterop;

namespace Crawlstone.Ui.Tests.Overlays.Support;

public abstract class OverlaysTestBase : ComponentTestBase
{
    // The modules as the components import them; in Loose mode they record every call and answer with defaults
    protected OverlaysTestBase()
    {
        Overlay = JSInterop.SetupModule(OverlayModule.ModulePath);
        Keyboard = JSInterop.SetupModule(PreventedKeys.ModulePath);
        Pointer = JSInterop.SetupModule(PointerHighlight.ModulePath);
    }

    protected OverlaysTestData Overlays => Data.Overlays;

    protected BunitJSInterop Overlay { get; }

    // The clock the toasts run on, standing at the test's own instant until a test advances it
    protected FakeTimeProvider Time => field ??= new FakeTimeProvider(Overlays.Now);

    // Resolved after the first render, which registers it
    protected ToastService Toasts => Services.GetRequiredService<ToastService>();

    protected override void InitializeComponentServices()
    {
        Services.AddSingleton<TimeProvider>(Time);
        Services.AddUi();
    }

    // The trigger a popover or a menu hands its attributes to, as a page writes it with @attributes="context"
    protected Action<ComponentParameterCollectionBuilder<Button>> TriggerButton(
        IReadOnlyDictionary<string, object> attributes) =>
        button => button
            .Add(trigger => trigger.AdditionalAttributes, attributes)
            .AddChildContent(Overlays.TriggerLabel);

    // A toast's action that notes its text in the steps when it runs, for the order of what a click does
    protected static ToastAction RecordedAction(string text, List<string> steps) =>
        new(text, () =>
        {
            steps.Add(text);
            return Task.CompletedTask;
        });

    // An index no item has, for the lists in which no item is disabled
    private const int NoIndex = -1;

    protected BunitJSModuleInterop Keyboard { get; }

    private protected BunitJSModuleInterop Pointer { get; }

    // What the browser answers when a toggle event makes the component ask whether its popover is open
    protected void GivenThePopoverIs(bool open) => Overlay.Setup<bool>("isPopoverOpen", _ => true).SetResult(open);

    protected IRenderedComponent<DropdownMenu> RenderMenu(IReadOnlyList<DropdownMenuEntry> items) =>
        RenderMenu(items, _ => { });

    // A dropdown menu with a button trigger over the items, plus the parameters a test sets
    protected IRenderedComponent<DropdownMenu> RenderMenu(
        IReadOnlyList<DropdownMenuEntry> items, Action<ComponentParameterCollectionBuilder<DropdownMenu>> parameters) =>
        Render<DropdownMenu>(menu =>
        {
            menu.Add<Button, IReadOnlyDictionary<string, object>>(dropdown => dropdown.Trigger, TriggerButton);
            menu.Add(dropdown => dropdown.Items, items);
            parameters(menu);
        });

    protected IRenderedComponent<DropdownMenu> RenderMenuWithItem(DropdownMenuItem item) => RenderMenu([item]);

    // A menu on a page that builds its items anew on every render and renders again after each callback it made
    protected IRenderedComponent<OverlayPage> RenderMenuOnPage(
        Func<OverlayPage, IReadOnlyList<DropdownMenuEntry>> items) =>
        Render<OverlayPage>(page => page.Add<DropdownMenu, OverlayPage>(
            parameter => parameter.Content,
            owner => menu => menu
                .Add<Button, IReadOnlyDictionary<string, object>>(dropdown => dropdown.Trigger, TriggerButton)
                .Add(dropdown => dropdown.Items, items(owner))
                .Add(dropdown => dropdown.OpenChanged, owner.OpenChanged)));

    // A menu whose Open a page binds and holds closed, so an open the menu asks for stays refused
    protected IRenderedComponent<RefusingMenuPage> RenderMenuOnRefusingPage(IReadOnlyList<DropdownMenuEntry> items) =>
        Render<RefusingMenuPage>(page => page.Add<DropdownMenu, RefusingMenuPage>(
            parameter => parameter.Content,
            owner => menu => menu
                .Add<Button, IReadOnlyDictionary<string, object>>(dropdown => dropdown.Trigger, TriggerButton)
                .Add(dropdown => dropdown.Items, items)
                .Add(dropdown => dropdown.Open, owner.Open)
                .Add(dropdown => dropdown.OpenChanged, owner.OpenChanged)));

    protected static IReadOnlyList<DropdownMenuEntry> MenuItems(IReadOnlyList<string> texts) =>
        MenuItems(texts, NoIndex);

    // One menu item per text, in order; the text at disabledIndex is disabled
    protected static IReadOnlyList<DropdownMenuEntry> MenuItems(IReadOnlyList<string> texts, int disabledIndex) =>
    [
        .. texts.Select((text, index) => new DropdownMenuItem(text, Disabled: index == disabledIndex))
    ];

    // The parts of a menu one after the other: labels, items and separators
    protected static IReadOnlyList<DropdownMenuEntry> MenuContent(params IReadOnlyList<DropdownMenuEntry>[] parts) =>
    [
        .. parts.SelectMany(part => part)
    ];

    protected static IReadOnlyList<DropdownMenuEntry> Label(string text) => [new DropdownMenuLabel(text)];

    protected static IReadOnlyList<DropdownMenuEntry> Separator() => [new DropdownMenuSeparator()];

    // One radio item per text, in order, the one at checkedIndex checked; the page passes each selection's text on
    protected static IReadOnlyList<DropdownMenuEntry> RadioItems(
        IReadOnlyList<string> texts, int checkedIndex, OverlayPage page, Action<string> onSelect) =>
    [
        .. texts.Select((text, index) => RadioItem(text, index == checkedIndex, page, onSelect))
    ];

    private static DropdownMenuRadioItem RadioItem(
        string text, bool isChecked, OverlayPage page, Action<string> onSelect) =>
        new(
            Text: text,
            Checked: isChecked,
            OnSelect: page.Selecting(() => onSelect(text))
        );

    // One enabled item whose selections the test counts, its callback made by the page as a page makes it
    protected static IReadOnlyList<DropdownMenuEntry> SelectableItem(string text, OverlayPage page, Action onSelect) =>
    [
        new DropdownMenuItem(text, OnSelect: page.Selecting(onSelect))
    ];

    // The context a FormField cascades, with every state on, for the tests of what a control takes from it
    protected FieldContext MarkedField() =>
        new(
            ControlId: Overlays.FieldId,
            LabelId: $"{Overlays.FieldId}-label",
            DescribedBy: $"{Overlays.FieldId}-description",
            Invalid: true,
            Disabled: true,
            Required: true
        );

    protected IRenderedComponent<Combobox<City>> RenderCombobox() => RenderCombobox(_ => { });

    // A combobox over the test's cities, each shown by its name, plus the parameters a test sets
    protected IRenderedComponent<Combobox<City>> RenderCombobox(
        Action<ComponentParameterCollectionBuilder<Combobox<City>>> parameters) =>
        Render<Combobox<City>>(combobox =>
        {
            combobox.Add(cities => cities.Items, Overlays.Cities);
            combobox.Add(cities => cities.ItemText, city => city.Name);
            parameters(combobox);
        });

    protected IRenderedComponent<CommandPalette> RenderPalette(IReadOnlyList<CommandEntry> items) =>
        RenderPalette(items, _ => { });

    // An open command palette over the items, plus the parameters a test sets
    protected IRenderedComponent<CommandPalette> RenderPalette(
        IReadOnlyList<CommandEntry> items, Action<ComponentParameterCollectionBuilder<CommandPalette>> parameters) =>
        Render<CommandPalette>(palette =>
        {
            palette.Add(commands => commands.Title, Overlays.PaletteTitle);
            palette.Add(commands => commands.Open, true);
            palette.Add(commands => commands.Items, items);
            parameters(palette);
        });

    protected static IReadOnlyList<CommandEntry> CommandGroupOf(
        string heading, IReadOnlyList<PaletteCommand> commands) =>
        CommandGroupOf(heading, commands, NoIndex);

    // One group under a heading over the commands, in order; the command at disabledIndex is disabled
    protected static IReadOnlyList<CommandEntry> CommandGroupOf(
        string heading, IReadOnlyList<PaletteCommand> commands, int disabledIndex) =>
    [
        new CommandGroup(heading, [.. CommandsOf(commands, disabledIndex)])
    ];

    protected static IReadOnlyList<CommandEntry> CommandItems(IReadOnlyList<PaletteCommand> commands) =>
        CommandItems(commands, NoIndex);

    // One command per entry, in order; the command at disabledIndex is disabled
    protected static IReadOnlyList<CommandEntry> CommandItems(
        IReadOnlyList<PaletteCommand> commands, int disabledIndex) =>
    [
        .. CommandsOf(commands, disabledIndex)
    ];

    // The commands and groups of a palette one after the other
    protected static IReadOnlyList<CommandEntry> PaletteContent(params IReadOnlyList<CommandEntry>[] parts) =>
    [
        .. parts.SelectMany(part => part)
    ];

    // An open palette on a page that builds its items anew on every render, binds Open and renders after each callback
    protected IRenderedComponent<OverlayPage> RenderPaletteOnPage(
        Func<OverlayPage, IReadOnlyList<CommandEntry>> items) =>
        Render<OverlayPage>(page => page.Add<CommandPalette, OverlayPage>(
            parameter => parameter.Content,
            owner => palette => palette
                .Add(commands => commands.Title, Overlays.PaletteTitle)
                .Add(commands => commands.Open, owner.Open)
                .Add(commands => commands.OpenChanged, owner.OpenChanged)
                .Add(commands => commands.Items, items(owner))));

    // One enabled command whose runs the test counts, its callback made by the page as a page makes it
    protected static IReadOnlyList<CommandEntry> RunnableCommand(string text, OverlayPage page, Action onSelect) =>
    [
        new CommandItem(text, OnSelect: page.Selecting(onSelect))
    ];

    // One command per text, in order, for the tests of the list's order
    protected static IReadOnlyList<CommandEntry> CommandItemsOf(IReadOnlyList<string> texts) =>
    [
        .. texts.Select(text => new CommandItem(text))
    ];

    private static IEnumerable<CommandItem> CommandsOf(IReadOnlyList<PaletteCommand> commands, int disabledIndex) =>
        commands.Select((command, index) => new CommandItem(command.Text, Disabled: index == disabledIndex));

    // Items that note their text in the list when they run, built anew as a page builds them on every render
    protected IReadOnlyList<DropdownMenuEntry> RecordingItems(IReadOnlyList<string> texts, List<string> ran) =>
    [
        .. texts.Select(text => new DropdownMenuItem(text, OnSelect: Recording(text, ran)))
    ];

    protected IReadOnlyList<CommandEntry> RecordingCommands(
        IReadOnlyList<PaletteCommand> commands, List<string> ran) =>
    [
        .. commands.Select(command => new CommandItem(command.Text, OnSelect: Recording(command.Text, ran)))
    ];

    // Counts its runs, each of which lasts as long as the work does
    protected DropdownMenuItem HeldItem(string text, Task work, Action onRun) => new(text, OnSelect: Held(work, onRun));

    protected CommandItem HeldCommand(string text, Task work, Action onRun) => new(text, OnSelect: Held(work, onRun));

    // The browser's answer to a focus call for an element that left the page
    protected void GivenFocusFails() =>
        JSInterop
            .SetupVoid("Blazor._internal.domWrapper.focus", _ => true)
            .SetException(new JSException("Unable to focus an invalid element."));

    private EventCallback Held(Task work, Action onRun) =>
        EventCallback.Factory.Create(this, () =>
        {
            onRun();
            return work;
        });

    private EventCallback Recording(string text, List<string> ran) =>
        EventCallback.Factory.Create(this, () => ran.Add(text));
}
