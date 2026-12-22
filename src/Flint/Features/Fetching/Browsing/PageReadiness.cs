namespace Flint.Features.Fetching.Browsing;

/// <summary>
/// How much text a page shows, whether its script had yet to write it, and whether it may, which a page of one
/// sentence leaves open.
/// </summary>
internal sealed record PageReadiness(int Text, bool IsUnwritten, bool MayBeUnwritten)
{
    public bool IsWaiting => IsUnwritten || MayBeUnwritten;

    /// <summary>
    /// Reads it from the page. One with a script that shows less text than the first argument is unwritten while it
    /// shows nothing, an empty app root or a sign of loading. It may be while it has no heading, link, control or
    /// large picture, whose sentence can ask for patience or be all there is, or while something turns beside them.
    /// Words tell nothing, every site has its own.
    /// </summary>
    public const string Script =
        """
        enough => {
          const appRoots = '#root, #app, #__next, #__nuxt, app-root';
          const offers = 'h1, h2, h3, h4, h5, h6, a[href], button, input, select, textarea, table';
          const pictures = 'img, video, canvas, iframe, embed, object';
          const signs = '[aria-busy="true"], [role="progressbar"]:not([aria-valuenow]), progress:not([value])';
          const drawings = 'animate[repeatCount="indefinite"], animateTransform[repeatCount="indefinite"]';

          const body = document.body;
          const written = text => ({ text, isUnwritten: false, mayBeUnwritten: false });
          if (!body) return written(0);

          const text = body.innerText.trim().length;
          if (text >= enough) return written(text);

          const isShown = element =>
            element.checkVisibility({ visibilityProperty: true }) || getComputedStyle(element).display === 'contents';
          const textOf = root => [...root.children]
            .filter(isShown)
            .reduce((length, element) => length + (element.innerText ?? '').trim().length, 0);

          // Neither shadow roots nor frames are part of the body's text
          const roots = [document];
          let all = text;
          for (const root of roots) {
            for (const element of root.querySelectorAll('*')) {
              if (element.shadowRoot) {
                roots.push(element.shadowRoot);
                all += textOf(element.shadowRoot);
              }
              if (element.localName !== 'iframe' || !isShown(element) || element.offsetWidth < 2) continue;
              const inside = element.contentDocument;
              if (!inside?.body) continue;
              roots.push(inside);
              all += inside.body.innerText.trim().length;
            }
          }

          const some = (selector, test) =>
            roots.some(root => [...root.querySelectorAll(selector)].some(test));
          const runs = script => ['', 'module'].includes(script.type) || !!script.type?.endsWith('javascript');
          if (all >= enough || !some('script', runs)) return written(all);

          const isLarge = element => {
            const box = element.getBoundingClientRect();
            const isLoaded = element.localName !== 'img' || element.naturalWidth > 0;
            return isLoaded && isShown(element) && box.width * box.height > innerWidth * innerHeight / 8;
          };
          const isBlank = element =>
            isShown(element)
            && !(element.innerText ?? '').trim()
            && ![...element.querySelectorAll(pictures)].some(isLarge);
          const says = element =>
            isShown(element) && (element.matches('input, select, textarea') || (element.innerText ?? '').trim() !== '');

          // A preloader that faded out goes on turning, and what animates a drawing has no box of its own
          const isSeen = element => {
            const drawn = element.closest('svg') ?? element;
            return isShown(drawn)
              && (drawn.checkVisibility({ opacityProperty: true }) || getComputedStyle(drawn).display === 'contents');
          };

          // What moves for ever and says nothing is a spinner, a placeholder, or beside content an ornament
          const isSpinner = animation => {
            const target = animation.effect?.target;
            return animation.playState === 'running'
              && animation.effect.getComputedTiming().iterations === Infinity
              && !!target && isSeen(target) && !(target.innerText ?? '').trim();
          };

          const isLoading = some(signs, isSeen);
          const isMoving = some(drawings, isSeen) || roots.some(root => root.getAnimations().some(isSpinner));
          const isEmptyApp = all === text && some(appRoots, isBlank);
          const hasContent = some(offers, says) || some(pictures, isLarge);
          const isBare = !hasContent && (all === 0 || isMoving);
          return {
            text: all,
            isUnwritten: isLoading || isEmptyApp || isBare,
            mayBeUnwritten: isMoving || !hasContent
          };
        }
        """;
}
