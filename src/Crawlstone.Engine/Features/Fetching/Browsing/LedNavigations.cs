using Microsoft.Playwright;

namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Tells what a click or a key of Crawlstone begins to load apart from what the page loads by itself. Only a script
/// beside the page's own can: handlers and links run in the same task as the input, and the task it posts then comes
/// right behind, ahead of any timer. A form is sent in a later one, but asks for its data in this one. A click that
/// only puts the cursor into a field leads nowhere, whatever the page makes of it.
/// </summary>
internal sealed class LedNavigations
{
    private const string Leading = "crawlstoneLeads";

    private const string Listen =
        $$"""
        () => {
            if (window !== top) return;
            if (globalThis.listen) return globalThis.listen();

            const fields = 'input:not([type=submit], [type=button], [type=image], [type=reset], [type=checkbox], '
                + '[type=radio], [type=file], [type=color]), textarea';
            let input = null;
            let form = null;

            const isField = node => node instanceof HTMLElement && (node.matches(fields) || node.isContentEditable);
            const begin = event => {
                if (!event.isTrusted) return;
                const isCursor = event instanceof MouseEvent && isField(event.composedPath()[0]);
                input = isCursor ? null : event;
                scheduler.postTask(() => { if (input === event) input = null; }, { priority: 'user-blocking' });
            };

            const types = ['pointerdown', 'mousedown', 'pointerup', 'mouseup', 'click', 'keydown', 'keypress', 'keyup'];
            const remember = event => {
                if (!input) return;
                form = event.target;
                setTimeout(() => setTimeout(() => { form = null; }));
            };
            const tell = event => {
                const source = event.sourceElement;
                const isOfForm = form && source && (source === form || source.form === form);
                const { destination } = event;
                if (destination.sameDocument || event.downloadRequest || !destination.url.startsWith('http')) return;
                if (input || isOfForm) globalThis.{{Leading}}?.(destination.url);
            };

            // The same ones, so none is there twice; a document written anew has lost them
            globalThis.listen = () => {
                for (const type of types) addEventListener(type, begin, true);
                addEventListener('formdata', remember, true);
                navigation.addEventListener('navigate', tell);
            };
            globalThis.listen();
        }
        """;

    // A form is on its way by then, and Chrome tells of it before it answers this
    private const string WaitForForms = "() => new Promise(done => setTimeout(() => setTimeout(() => done(true))))";

    private readonly PageScripts _scripts;

    private readonly PageWay _way;

    public LedNavigations(ICDPSession session, PageScripts scripts, PageWay way)
    {
        _way = way;
        _scripts = scripts;

        session.Event("Runtime.bindingCalled").OnEvent += (_, call) =>
        {
            if (call!.Value.GetProperty("name").GetString() == Leading)
                _way.Lead(call.Value.GetProperty("payload").GetString()!);
        };
    }

    /// <summary>Listens on every page to come before a script of the page's own does.</summary>
    public Task AttachAsync() => _scripts.AddAsync(Listen);

    /// <summary>
    /// Performs an input on the page that stands there now: until it is over, the page goes to no other site but the
    /// one the input leads to. `check` is asked once nothing can come in between any more.
    /// </summary>
    public async Task PerformAsync(Func<PageHold, Task> check, Func<Task> input)
    {
        using var hold = _way.Hold();
        var isHere = _way.IsAtHome && await hold.FinishesAsync(ListenAsync());
        if (!isHere) throw new PageStrayedException();

        await check(hold);
        _way.Listen();

        // A page that leaves in the middle of a click takes the element along, and with it the rest of the click
        if (!await hold.FinishesAsync(input())) throw new PageStrayedException();

        // Whatever comes behind that is no more of the input's doing
        if (await hold.FinishesAsync(_scripts.RunNowAsync<bool>(WaitForForms))) _way.StopListening();
    }

    // A document has the function only once it is there
    private async Task ListenAsync()
    {
        await _scripts.RunNowAsync<object>(Listen);
        await _scripts.BindAsync(Leading);
    }
}
