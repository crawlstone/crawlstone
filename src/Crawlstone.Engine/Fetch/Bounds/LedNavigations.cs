using Crawlstone.Engine.Fetch.Visits;
using Microsoft.Playwright;

namespace Crawlstone.Engine.Fetch.Bounds;

// Tells what a click or key of ours begins to load from what the page loads itself, from a script beside the page's
internal sealed class LedNavigations
{
    // `formdata` is listened to because a form is sent in a later task, but asks for its data in the input's own
    private const string Leading = "crawlstoneLeads";

    // A task posted from a handler runs right behind the input, ahead of timers; a mere focusing click leads nowhere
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

    // Listens on every page to come before a script of the page's own does
    public Task AttachAsync() => _scripts.AddAsync(Listen);

    // Until the input is over the page goes only to its target; check runs when nothing can come between any more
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
