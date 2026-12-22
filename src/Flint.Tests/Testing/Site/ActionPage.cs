namespace Flint.Tests.Testing.Site;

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
}
