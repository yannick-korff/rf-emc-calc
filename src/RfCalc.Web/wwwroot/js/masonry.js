/*
 * Masonry layout for the calculator cards: every card moves up directly below the card above it,
 * so there are no gaps between cards of different heights.
 *
 * The grid in app.css gets rows of 1 px, and every card spans as many rows as it is high.
 * The cards keep their order from left to right, and a card stays in its column when its
 * height changes, for example when results appear. Without JavaScript, the normal grid is used.
 */
(function () {
    // The same gap as between the columns in app.css.
    const gapPixel = 8;

    function updateRowSpan(card) {
        const heightPixel = card.getBoundingClientRect().height;
        card.style.gridRowEnd = `span ${Math.ceil(heightPixel + gapPixel)}`;
    }

    // Measures a card again whenever its height changes, also when the window gets narrower.
    const resizeObserver = new ResizeObserver(entries => {
        for (const entry of entries) {
            updateRowSpan(entry.target);
        }
    });

    // Blazor renders the cards after the page has loaded, so new cards are picked up as they appear.
    function watchNewCards() {
        const container = document.querySelector(".calculators");

        if (container === null) {
            return;
        }

        container.classList.add("masonry");

        for (const card of container.querySelectorAll(":scope > .card:not([data-masonry])")) {
            card.dataset.masonry = "";
            resizeObserver.observe(card);
        }
    }

    new MutationObserver(watchNewCards).observe(document.body, { childList: true, subtree: true });
})();
