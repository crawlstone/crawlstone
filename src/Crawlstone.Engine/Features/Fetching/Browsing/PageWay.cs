namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// Where the page stands and where it is going, and whether the caller led it there. What actions type may go to the
/// site the caller named and to the one an action of theirs led to last, and to no site the page chose by itself.
/// `HasStayedFrom` tells whether an address the page went to brought it nothing.
/// </summary>
internal sealed class PageWay(Uri named, Func<Uri, bool> hasStayedFrom)
{
    private readonly Lock _changing = new();

    private readonly NamedSite _home = new(named);

    // All that Chrome may still show, the last one at the end
    private readonly List<PageTrip> _trips = [];

    // What an action has begun to load and Chrome hasn't asked for yet
    private readonly List<Uri> _led = [];

    // The other site an action led to, while the page is there
    private NamedSite? _reached;

    private Uri? _shown;

    private bool _isListening;

    private int _moves;

    private int _arrivals;

    private int? _firstRefresh;

    // Where the refresh at once goes, until Chrome asks for it
    private Uri? _refresh;

    private readonly RefreshesAtOnce _refreshes = new();

    // The last one, whatever keeps the page where it is
    private PageHold? _hold;

    /// <summary>How often an action has led the page to another site.</summary>
    public int Moves
    {
        get
        {
            lock (_changing) return _moves;
        }
    }

    /// <summary>How many pages have come so far.</summary>
    public int Arrivals
    {
        get
        {
            lock (_changing) return _arrivals;
        }
    }

    /// <summary>How many pages had come when Chrome followed the first refresh that one declares, or null.</summary>
    public int? FirstRefresh
    {
        get
        {
            lock (_changing) return _firstRefresh;
        }
    }

    /// <summary>Whether the page that is there has refreshed at once, whatever became of it.</summary>
    public bool HasRefreshedAtOnce
    {
        get
        {
            lock (_changing) return _refreshes.Last == _arrivals;
        }
    }

    /// <summary>Whether the page that is there refreshed at once once too often and was made to stay.</summary>
    public bool IsEndless
    {
        get
        {
            lock (_changing) return _refreshes.Ended == _arrivals;
        }
    }

    /// <summary>Whether the page stands where actions may run and is not on its way to anywhere else.</summary>
    public bool IsAtHome
    {
        get
        {
            lock (_changing) return _shown is not null && MayRunAt(_shown) && _trips.All(StaysAtHome);
        }
    }

    /// <summary>Whether the page stands where no action may run and doesn't leave for where one may.</summary>
    public bool IsElsewhere
    {
        get
        {
            lock (_changing) return _shown is not null && !MayRunAt(_shown) && !_trips.Exists(LeadsBack);
        }
    }

    /// <summary>Whether a page of the same site, or one an action leads to, is on its way.</summary>
    public bool IsLeaving
    {
        get
        {
            lock (_changing) return _trips is [.., var last] && LeadsBack(last);
        }
    }

    /// <summary>The way on which the page that is there leaves, or null; it answers nothing until then.</summary>
    public PageTrip? Departure
    {
        get
        {
            lock (_changing)
            {
                return _shown is not null && _trips is [.., var last] && !hasStayedFrom(last.Address)
                    ? last
                    : null;
            }
        }
    }

    /// <summary>Whether an action has begun to load a page that isn't there yet.</summary>
    public bool IsLed
    {
        get
        {
            lock (_changing) return _led.Count > 0 || _trips.Exists(trip => trip.IsLed && !hasStayedFrom(trip.Address));
        }
    }

    /// <summary>Keeps the page from leaving by itself for another site until the result is disposed.</summary>
    public PageHold Hold()
    {
        var hold = new PageHold();
        lock (_changing) _hold = hold;

        return hold;
    }

    /// <summary>From here on what an action begins to load is the caller's way.</summary>
    public void Listen()
    {
        lock (_changing)
        {
            _led.Clear();
            _isListening = true;
        }
    }

    /// <summary>What is begun from here on is the page's own doing; what was begun before still counts.</summary>
    public void StopListening()
    {
        lock (_changing) _isListening = false;
    }

    /// <summary>What a former input began and Chrome hasn't asked for by now is no way any more.</summary>
    public void Forget()
    {
        lock (_changing)
        {
            _led.Clear();
            _isListening = false;
        }
    }

    /// <summary>An action has begun to load the address, told before or after Chrome asks for it.</summary>
    public void Lead(string address)
    {
        if (!Uri.TryCreate(address, UriKind.Absolute, out var url)) return;

        lock (_changing)
        {
            if (!_isListening) return;

            if (_trips is [.., { IsLed: false } last] && IsSame(url, last.First) && !hasStayedFrom(last.Address))
                last.IsLed = true;
            else
                _led.Add(url);
        }
    }

    /// <summary>Chrome wants to load the address; the trip goes on with each redirect.</summary>
    public void Begin(string id, Uri url)
    {
        lock (_changing)
        {
            if (Find(id) is not null) return;

            // Chrome gave up what it never sent
            _trips.RemoveAll(trip => !trip.HasLeft);

            _trips.Add(new PageTrip(id, url)
            {
                IsLed = _led.RemoveAll(led => IsSame(led, url)) > 0
            });
        }
    }

    /// <summary>
    /// Whether Chrome may ask for the address now, or a task to wait for before it is asked again. In one step, so
    /// whoever holds the page either sees where it goes or has it wait.
    /// </summary>
    public bool TryLeave(string id, Uri url, out Task held)
    {
        lock (_changing)
        {
            held = _hold?.Ended ?? Task.CompletedTask;
            var trip = Find(id) ?? throw new OperationCanceledException("Chrome has given it up for another address");

            if (!held.IsCompleted && !trip.IsLed && !MayRunAt(url))
            {
                _hold!.Use();
                return false;
            }

            trip.Address = url;
            trip.HasLeft = true;
            return true;
        }
    }

    /// <summary>
    /// Whether a frame may load the address now: while the page is held none of them turns into one of another site.
    /// </summary>
    public bool MayFrameLoad(Uri url, out Task held)
    {
        lock (_changing)
        {
            held = _hold?.Ended ?? Task.CompletedTask;
            return held.IsCompleted || MayRunAt(url);
        }
    }

    /// <summary>Chrome goes where the page's `meta http-equiv=refresh` or its header says.</summary>
    public void Refresh()
    {
        lock (_changing) _firstRefresh ??= _arrivals;
    }

    /// <summary>It does so before anybody can read the page, and asks for the address next.</summary>
    public void RefreshAtOnce(string address)
    {
        lock (_changing) Uri.TryCreate(address, UriKind.Absolute, out _refresh);
    }

    /// <summary>
    /// Whether Chrome may ask for the address. Not for that of a refresh at once behind too many others since the last
    /// page an action led to.
    /// </summary>
    public bool MayAskFor(Uri url)
    {
        lock (_changing)
        {
            var isRefresh = _refresh is not null && IsSame(_refresh, url) && !_led.Exists(led => IsSame(led, url));
            _refresh = null;

            return !isRefresh || _refreshes.TryFollow(_arrivals);
        }
    }

    /// <summary>The address was refused, so the page shows an error of Chrome's own.</summary>
    public void Refuse(string id)
    {
        lock (_changing) _trips.RemoveAll(trip => trip.Id == id);
    }

    /// <summary>
    /// Forgets the way, for whoever stops the page then; false when it is over already or the caller's own.
    /// </summary>
    public bool TryGiveUp(PageTrip trip)
    {
        lock (_changing)
        {
            if (_trips is not [.., var last] || last != trip) return false;
            if (trip.IsLed || hasStayedFrom(trip.Address)) return false;

            _trips.Clear();
            return true;
        }
    }

    /// <summary>Another page is there, and every trip before it has ended.</summary>
    public void Arrive(string id, Uri url)
    {
        lock (_changing)
        {
            var trip = Find(id);
            _trips.RemoveRange(0, trip is null ? 0 : _trips.IndexOf(trip) + 1);
            _shown = url;
            _refresh = null;
            _arrivals++;
            if (trip is { IsLed: true }) _refreshes.Restart();

            if (_home.Covers(url))
            {
                _reached = null;
            }
            else if (trip is { IsLed: true } && !MayRunAt(url))
            {
                _reached = new NamedSite(url);
                _moves++;
            }
        }
    }

    private PageTrip? Find(string id) => _trips.Find(trip => trip.Id == id);

    private bool StaysAtHome(PageTrip trip) =>
        !trip.HasLeft || IsWanted(trip) || hasStayedFrom(trip.Address);

    private bool LeadsBack(PageTrip trip) => IsWanted(trip) && !hasStayedFrom(trip.Address);

    private bool IsWanted(PageTrip trip) => trip.IsLed || MayRunAt(trip.Address);

    private bool MayRunAt(Uri url) => _home.Covers(url) || _reached?.Covers(url) == true;

    // Chrome asks without the fragment, and over https where a policy of the page says so
    private static bool IsSame(Uri led, Uri asked) =>
        new NamedSite(led).Covers(asked) && led.PathAndQuery == asked.PathAndQuery;
}
