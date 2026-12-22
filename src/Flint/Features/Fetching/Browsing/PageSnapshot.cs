namespace Flint.Features.Fetching.Browsing;

/// <summary>The scripts that read a page, each a function Chrome calls in Flint's own world.</summary>
internal static class PageSnapshot
{
    public const string TextLength = "() => document.body?.innerText.length ?? 0";

    public const string ContentType = "() => document.contentType";

    public const string Height = "() => (document.scrollingElement ?? document.documentElement).scrollHeight";

    /// <summary>Completes when the page's letters are there, or after so many ms without them.</summary>
    public const string FontsLoaded =
        """
        async longest => {
          await Promise.race([document.fonts.ready, new Promise(resolve => setTimeout(resolve, longest))]);
        }
        """;

    /// <summary>
    /// The page as HTML, null when it is longer than the first argument. What open shadow roots show stands where
    /// their host is, and frames of the same origin (at most as many and as long as the arguments say) in place.
    /// </summary>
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

    /// <summary>
    /// Shows every part of the page once, so what loads on sight does. It stops at the height of the first argument
    /// and rests at each step for the second (ms).
    /// </summary>
    public const string ScrollThrough =
        """
        async (highest, pause) => {
          const page = document.scrollingElement ?? document.documentElement;
          for (let top = 0; top < Math.min(page.scrollHeight, highest); top += innerHeight) {
            scrollTo({ top, behavior: 'instant' });
            await new Promise(resolve => setTimeout(resolve, pause));
          }
          scrollTo({ top: 0, behavior: 'instant' });
        }
        """;
}
