namespace Crawlstone.Engine.Features.Fetching.Browsing;

// The scripts that read a page, each a function Chrome calls in Crawlstone's own world
internal static class PageSnapshot
{
    public const string TextLength = "() => document.body?.innerText.length ?? 0";

    public const string ContentType = "() => document.contentType";

    public const string Height = "() => (document.scrollingElement ?? document.documentElement).scrollHeight";

    // Page as HTML, null if longer than the 1st arg; open shadow roots and same-origin frames (args 2, 3) are inlined
    public const string Html =
        """
        (longest, mostFrames, longestFrame) => {
          const within = html => html.length > longest ? null : html;
          const plain = () => document.documentElement?.outerHTML ?? '';
          const doctype = document.doctype ? new XMLSerializer().serializeToString(document.doctype) : '';
          const inert = document.implementation.createHTMLDocument('');
          let framesLeft = mostFrames;

          const contentOf = frame => {
            const box = frame.getBoundingClientRect();
            if (framesLeft === 0 || box.width < 2 || box.height < 2) return null;
            try {
              const body = frame.contentDocument?.body;
              if (!body?.innerText.trim() || body.outerHTML.length > longestFrame) return null;
              framesLeft--;
              return body;
            } catch { return null; }
          };

          const absolute = (node, copy) => {
            for (const name of ['href', 'src']) {
              if (node.hasAttribute(name) && typeof node[name] === 'string') copy.setAttribute(name, node[name]);
            }
          };

          const childrenOf = node => {
            if (node.shadowRoot) return node.shadowRoot.childNodes;
            if (node.localName !== 'slot') return node.childNodes;
            const assigned = node.assignedNodes();
            return assigned.length > 0 ? assigned : node.childNodes;
          };

          const append = (target, nodes, inFrame) => {
            for (const node of nodes) {
              if (node.nodeType !== Node.ELEMENT_NODE) {
                target.append(inert.importNode(node, true));
                continue;
              }
              const frame = node.localName === 'iframe' ? contentOf(node) : null;
              if (frame) {
                const block = inert.createElement('div');
                append(block, frame.childNodes, true);
                target.append(block);
                continue;
              }
              const isWhole = node.localName === 'template';
              const copy = inert.importNode(node, isWhole);
              if (inFrame) absolute(node, copy);
              if (node.localName === 'noscript') copy.innerHTML = node.textContent;
              else if (!isWhole) append(copy, childrenOf(node), inFrame);
              target.append(copy);
            }
          };

          const isSimple = !document.querySelector('iframe')
            && ![...document.querySelectorAll('*')].some(element => element.shadowRoot);
          if (isSimple || document.contentType !== 'text/html') return within(doctype + plain());

          try {
            const root = inert.createElement('div');
            append(root, [document.documentElement], false);
            return within(doctype + root.innerHTML);
          } catch { return within(doctype + plain()); }
        }
        """;
}
