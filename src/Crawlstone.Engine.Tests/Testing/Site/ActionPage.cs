namespace Crawlstone.Engine.Tests.Testing.Site;

// A page with something for each action to do
public static class ActionPage
{
    public const string Html =
        """
        <!doctype html>
        <html>
        <head><title>Actions</title></head>
        <body style="margin:0">
        <h1>Order form</h1>
        <input id="name">
        <button id="greet" onclick="document.getElementById('out').textContent =
            'Hello ' + document.getElementById('name').value">Greet</button>
        <p id="out"></p>
        <button class="add" onclick="this.insertAdjacentHTML('afterend', '<b>one</b>')">Add</button>
        <button class="add" onclick="this.insertAdjacentHTML('afterend', '<b>two</b>')">Add</button>
        <a id="next" href="/next">Next</a>
        <a id="file" href="/file">File</a>
        <a id="inside" href="http://10.0.0.1/">Inside</a>
        <button id="hang" onclick="while (true) {}">Hang</button>
        <div id="box" style="height:100px;overflow:auto"><div style="height:900px">box</div></div>
        <div style="height:3000px;background:#ddd">tall</div>
        </body>
        </html>
        """;

    // A box inside a component of the page, which is long itself
    public const string Shadowed =
        """
        <!doctype html>
        <body>
        <x-box></x-box>
        <div style="height:3000px">tall</div>
        <script>
            document.querySelector('x-box').attachShadow({ mode: 'open' }).innerHTML =
                '<div id="inner" style="height:100px;overflow:auto"><div style="height:900px">box</div></div>';
        </script>
        </body>
        """;

    // Six parts in all, each loaded once the end of the one before it is in sight
    public const string Growing =
        """
        <!doctype html>
        <body>
        <h1>Parts</h1>
        <section style="height:2000px">Part</section>
        <script>
            addEventListener('scroll', () => {
                const page = document.scrollingElement;
                if (page.scrollTop + innerHeight < page.scrollHeight - 5) return;
                if (document.querySelectorAll('section').length === 6) return;
                document.body.insertAdjacentHTML('beforeend', '<section style="height:2000px">Part</section>');
            });
        </script>
        </body>
        """;

    // Notes that go away when they are closed; the last one of the page brings another a moment later
    public const string Closing =
        """
        <!doctype html>
        <body>
        <p id="log">Closed</p>
        <div id="notes"></div>
        <script>
            const add = number => {
                const note = document.createElement('button');
                note.className = 'close';
                note.textContent = 'Close ' + number;
                note.onclick = () => {
                    note.remove();
                    document.getElementById('log').append(' ' + number);
                    if (number === 4) setTimeout(() => add(5), 200);
                };
                document.getElementById('notes').append(note);
            };
            [1, 2, 3, 4].forEach(add);
        </script>
        </body>
        """;

    // A hundred and twenty buttons that count their clicks
    public const string Counting =
        """
        <!doctype html>
        <body>
        <p id="count">0</p>
        <script>
            for (let number = 0; number < 120; number++) {
                const button = document.createElement('button');
                button.className = 'count';
                button.textContent = 'Count';
                button.onclick = () => { document.getElementById('count').textContent++; };
                document.body.append(button);
            }
        </script>
        </body>
        """;

    // As apps have it: the page is as high as the window, and its middle scrolls for 3,000 pixels
    public const string Boxed =
        """
        <body style="margin:0;height:100vh;overflow:hidden;display:flex">
        <nav style="width:200px">Menu</nav>
        <main style="flex:1;overflow-y:auto"><h1>The beginning</h1><div style="height:3000px"></div>
        <p>The end</p><img src="/late.png" loading="lazy"></main></body>
        """;
}
