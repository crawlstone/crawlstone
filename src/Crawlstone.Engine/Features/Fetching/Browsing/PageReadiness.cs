namespace Crawlstone.Engine.Features.Fetching.Browsing;

/// <summary>
/// How much text a page shows, whether its script had yet to write it, and whether it may, which a page of one
/// sentence leaves open. Beside content something can turn or hold a place, and a thin page has so little of its own
/// that a script still at work may bring more.
/// </summary>
internal sealed record PageReadiness(int Text, bool IsUnwritten, bool MayBeUnwritten, bool HasOrnament, bool IsThin)
{
    public bool IsWaiting => IsUnwritten || MayBeUnwritten || HasOrnament;

    /// <summary>
    /// Reads it from the page, where the first argument is as much text as needs no further question. What counts is
    /// the page's own part: its `main` and the running text beside menus, header, footer and dialogs. A page with a
    /// script is unwritten while that part shows nothing, a sign of loading, an empty app root, or next to a menu a
    /// mere sentence without a heading, link, control or picture. It may be while the whole page is such a sentence,
    /// which can ask for patience or be all there is, or while something turns there or grey boxes hold the place.
    /// Words tell nothing, every site has its own.
    /// </summary>
    public const string Script =
        """
        enough => {
          // With more a sentence is no placeholder
          const mostOfPlaceholder = 100;
          const mostBoxes = 2;
          const appRoots = '#root, #app, #__next, #__nuxt, app-root';
          const mains = 'main, [role="main"]';
          const overlays = 'dialog, [role="dialog"], [role="alertdialog"], [aria-modal="true"]';
          const menus = `nav, [role="navigation"], ${overlays}`;
          const frames = `${menus}, header, footer, aside, [role="banner"], [role="contentinfo"],`
            + '[role="complementary"], [role="search"]';
          const fields = 'input:not([type="search"]), select, textarea';
          const heads = 'h1, h2, h3, h4, h5, h6';
          const offers = `${heads}, a[href], button, input, select, textarea, table`;
          const pictures = 'img, video, canvas, iframe, embed, object';
          const silent = 'script, style, noscript, template, svg';
          const signs = '[aria-busy="true"], [role="progressbar"]:not([aria-valuenow]), progress:not([value])';
          const drawings = 'animate[repeatCount="indefinite"], animateTransform[repeatCount="indefinite"]';
          const frameName = /^(?:top|main|site|page)?[-_]?(?:nav|navi|navbar|navigation|menu|header|footer|sidebar)$/i;
          const consentName = /^(?:cookie|consent)/i;

          const body = document.body;
          const state = { isUnwritten: false, mayBeUnwritten: false, hasOrnament: false, isThin: false };
          const written = text => ({ ...state, text });
          if (!body) return written(0);

          // A field of a form can take the name of anything the form itself says
          const isForm = node => Object.prototype.toString.call(node) === '[object HTMLFormElement]';
          const is = (element, selector) => Element.prototype.matches.call(element, selector);
          const childrenOf = Object.getOwnPropertyDescriptor(Node.prototype, 'childNodes').get;

          const textIn = element => (element.innerText ?? '').trim().length;
          const text = textIn(body);
          const isShown = element =>
            Element.prototype.checkVisibility.call(element, { visibilityProperty: true })
            || getComputedStyle(element).display === 'contents';
          const isLarge = element => {
            const box = element.getBoundingClientRect();
            // One in the page's own address holds the place of the real one, or hides the page meanwhile
            const isLoaded = element.localName !== 'img'
              || (element.naturalWidth > 0 && !element.src.startsWith('data:'));
            return isLoaded && isShown(element) && box.width * box.height > innerWidth * innerHeight / 8;
          };

          const boxOf = element => Element.prototype.getBoundingClientRect.call(element);
          const innerTextOf = Object.getOwnPropertyDescriptor(HTMLElement.prototype, 'innerText').get;
          // The text of a component is none of the page around it
          const hasWords = element =>
            innerTextOf.call(element).trim() !== ''
            || !!element.shadowRoot
            || [...Element.prototype.querySelectorAll.call(element, '*:not(form)')].some(inside => inside.shadowRoot);
          const isPinned = element => {
            const box = boxOf(element);
            return getComputedStyle(element).position === 'fixed'
              && box.width * box.height < innerWidth * innerHeight / 2;
          };
          const isNamedFrame = element => {
            const names = [element.id, ...element.classList];
            const isNotice = names.some(name => consentName.test(name)) && !element.closest('article');
            if (isNotice && textIn(element) * 2 <= text) return true;
            if (!names.some(name => frameName.test(name))) return false;
            const links = [...element.querySelectorAll('a, button')].reduce((sum, link) => sum + textIn(link), 0);
            return links * 2 >= textIn(element);
          };
          // The header of an article or a section is no frame of the page
          const isOfPart = element =>
            element.matches('header, footer') && !!element.parentElement?.closest('article, section, main');
          const isFrame = (element, inMain) =>
            element !== body
            && ((element.matches(inMain ? menus : frames) && !isOfPart(element))
              || isPinned(element)
              || (!inMain && isNamedFrame(element)))
            && !element.querySelector(mains);

          const isFormOfFrame = (form, inMain) => {
            const names = (Element.prototype.getAttribute.call(form, 'class') ?? '').split(/\s+/);
            return is(form, menus) || isPinned(form) || (!inMain && names.some(name => consentName.test(name)));
          };

          // Goes through the page's own part until it has enough, into open shadow roots and frames of the same site
          const readOwn = () => {
            const own = { text: 0, hasMain: false, hasFrame: false, isPart: false, inMain: [], beside: [] };
            const waiting = [[body, false, false]];
            while (waiting.length > 0 && own.text < enough) {
              const [node, inMain, inLink] = waiting.pop();
              if (isForm(node)) {
                if (!isShown(node)) continue;
                if (isFormOfFrame(node, inMain)) {
                  own.hasFrame ||= hasWords(node);
                  continue;
                }
                (inMain ? own.inMain : own.beside).push(node);
                for (const field of [...childrenOf.call(node)].reverse()) waiting.push([field, inMain, inLink]);
                continue;
              }
              if (node.nodeType === Node.TEXT_NODE) {
                const length = node.data.trim().replace(/\s+/g, ' ').length;
                if (!inLink) own.text += length;
                own.isPart ||= length > 0 && !inMain;
                continue;
              }
              if (node.nodeType === Node.ELEMENT_NODE) {
                if (node.matches(silent) || !isShown(node)) continue;
                if (isFrame(node, inMain)) {
                  own.hasFrame ||= hasWords(node);
                  continue;
                }
              }
              const isInMain = inMain || (node.nodeType === Node.ELEMENT_NODE && node.matches(mains));
              own.hasMain ||= isInMain;
              if (node.nodeType === Node.ELEMENT_NODE) (isInMain ? own.inMain : own.beside).push(node);

              // The words of links beside the main part are a menu's, whatever holds them
              const isLink = node.nodeType === Node.ELEMENT_NODE && node.matches('a, button');
              const isInLink = !isInMain && (inLink || isLink);
              const inside = node.localName === 'iframe' ? node.contentDocument?.body : null;
              const parts = [...node.childNodes, ...(node.shadowRoot?.childNodes ?? []), ...(inside ? [inside] : [])];
              for (const part of parts.reverse()) waiting.push([part, isInMain, isInLink]);
            }
            return own;
          };

          const own = readOwn();
          if (own.text >= enough) return written(text);

          const textOf = root => [...root.children]
            .filter(isShown)
            .reduce((length, element) => length + textIn(element), 0);

          // Neither shadow roots nor frames are part of the body's text
          const roots = [document];
          let all = text;
          for (const root of roots) {
            for (const element of root.querySelectorAll('*:not(form)')) {
              if (element.shadowRoot) {
                roots.push(element.shadowRoot);
                all += textOf(element.shadowRoot);
              }
              if (element.localName !== 'iframe' || !isShown(element) || element.offsetWidth < 2) continue;
              const inside = element.contentDocument;
              if (!inside?.body) continue;
              roots.push(inside);
              all += textIn(inside.body);
            }
          }

          const some = (selector, test) =>
            roots.some(root => [...root.querySelectorAll(selector)].some(test));
          const runs = script => ['', 'module'].includes(script.type) || !!script.type?.endsWith('javascript');
          if (!some('script', runs)) return written(text);

          const isBlank = element =>
            isShown(element) && textIn(element) === 0 && ![...element.querySelectorAll(pictures)].some(isLarge);
          const says = element =>
            isShown(element) && (element.matches('input, select, textarea') || textIn(element) > 0);

          // A preloader that faded out goes on turning, and what animates a drawing has no box of its own
          const isSeen = element => {
            const drawn = element.closest('svg') ?? element;
            return isShown(drawn)
              && (drawn.checkVisibility({ opacityProperty: true }) || getComputedStyle(drawn).display === 'contents');
          };

          // Something is there beside what counts, so that this alone may still be missing
          const isFramed = (own.hasFrame || own.isPart) && (own.hasMain || own.hasFrame || all >= enough);
          const parts = own.hasMain ? own.inMain : own.beside;
          const owned = new Set(parts);
          const isOwn = element =>
            !isFramed || owned.has(element.closest('svg')?.parentElement ?? element) || !!element.querySelector(mains);

          // What moves for ever and says nothing is a spinner, a placeholder, or beside content an ornament
          const isSpinner = animation => {
            const target = animation.effect?.target;
            return animation.playState === 'running'
              && animation.effect.getComputedTiming().iterations === Infinity
              && !!target && isOwn(target) && isSeen(target) && textIn(target) === 0;
          };

          const isLoading = some(signs, element => isOwn(element) && isSeen(element));
          const isMoving = some(drawings, element => isOwn(element) && isSeen(element))
            || roots.some(root => root.getAnimations().some(isSpinner));
          const isEmptyApp = (isFramed || all === text) && some(appRoots, isBlank);
          // One that draws on a large canvas is always at work
          const isThin = !some('canvas', isLarge);
          const thin = (isUnwritten, mayBeUnwritten, hasOrnament) =>
            ({ text, isUnwritten, mayBeUnwritten, hasOrnament, isThin });

          if (!isFramed) {
            if (all >= enough) return written(text);
            const hasContent = some(offers, says) || some(pictures, isLarge);
            const isBare = !hasContent && (all === 0 || isMoving);
            return thin(isLoading || isEmptyApp || isBare, !hasContent, isMoving);
          }

          const isBox = element => {
            const isEmpty = childrenOf.call(element).length === 0 && !is(element, `${pictures}, input, hr`);
            if (!isEmpty || !isSeen(element)) return false;
            const box = element.getBoundingClientRect();
            const color = getComputedStyle(element).backgroundColor;
            return box.width >= 40 && box.height >= 8 && !/^(?:transparent|rgba\(.*, 0\))$/.test(color);
          };
          // Without a screenshot no picture is loaded, but a gallery is still one
          const isTiny = element => element.hasAttribute('width') && element.getAttribute('width') <= 32;
          const isPicture = element =>
            element.localName === 'img' && /^https?:/.test(element.src) && !isTiny(element);
          const offered = own.hasMain ? offers : `${heads}, ${fields}, table`;
          const hasForm = own.beside
            .some(element => is(element, fields) && !element.closest('[role="search"]') && isShown(element));
          const hasContent = hasForm || parts.some(element =>
              (is(element, offered) && says(element)) || (is(element, pictures) && isLarge(element)))
            || parts.filter(isPicture).length > 1;
          const hasBoxes = parts.filter(isBox).length > mostBoxes;
          const isPlaceholder = !hasContent && own.text < mostOfPlaceholder;
          return thin(isLoading || isEmptyApp || isPlaceholder, false, isMoving || hasBoxes);
        }
        """;
}
