/*
 * Masonry layout for the calculator cards: every card moves up directly below the card above it,
 * so there are no gaps between cards of different heights. Each card sits in a .card-slot,
 * which also holds its link and pin buttons, so the slots are the items of the grid.
 *
 * The grid in app.css gets rows of 2 px, and every card spans as many rows as it is high.
 * The browser places each card into the column that ends highest, in the order of the page.
 * So when a card changes its height, for example when its results disappear during typing,
 * the cards after it can move to another column. Without JavaScript, the normal grid is used.
 *
 * With only one column, for example on a phone, masonry is switched off. The cards are below
 * each other anyway, and browsers limit the number of grid rows (Firefox to 10 000). A long page
 * in one column would exceed that limit, and the last cards would overlap.
 */
(function () {
    // Must match grid-auto-rows of .calculators.masonry in app.css.
    const rowHeightPixel = 2;

    // The same gap as between the columns in app.css.
    const gapPixel = 8;

    function container() {
        return document.querySelector(".calculators");
    }

    function columnCount(grid) {
        return getComputedStyle(grid).gridTemplateColumns.split(" ").length;
    }

    function updateRowSpan(card) {
        if (!container()?.classList.contains("masonry")) {
            return;
        }

        const heightPixel = card.getBoundingClientRect().height;
        card.style.gridRowEnd = `span ${Math.ceil((heightPixel + gapPixel) / rowHeightPixel)}`;
    }

    /**
     * Switches masonry on for several columns and off for one, and measures all cards again.
     */
    function updateLayout() {
        const grid = container();

        if (grid === null) {
            return;
        }

        const useMasonry = columnCount(grid) > 1;
        grid.classList.toggle("masonry", useMasonry);

        for (const card of grid.querySelectorAll(":scope > .card-slot")) {
            if (useMasonry) {
                updateRowSpan(card);
            } else {
                card.style.gridRowEnd = "";
            }
        }
    }

    // Measures a card again whenever its height changes, also when the window gets narrower.
    // The border box is watched, so a change of the padding or the border counts too.
    const resizeObserver = new ResizeObserver(entries => {
        for (const entry of entries) {
            updateRowSpan(entry.target);
        }
    });

    // Blazor renders the cards after the page has loaded, so new cards are picked up as they appear.
    function watchNewCards() {
        const grid = container();

        if (grid === null) {
            return;
        }

        const newCards = grid.querySelectorAll(":scope > .card-slot:not([data-masonry])");

        for (const card of newCards) {
            card.dataset.masonry = "";
            resizeObserver.observe(card, { box: "border-box" });
        }

        if (newCards.length > 0) {
            updateLayout();
        }
    }

    new MutationObserver(watchNewCards).observe(document.body, { childList: true, subtree: true });

    // The number of columns changes with the window width. As a safety net, all cards are also
    // measured again after loading and after the fonts, in case a height change was missed.
    window.addEventListener("resize", updateLayout);
    window.addEventListener("load", updateLayout);
    document.fonts?.ready.then(updateLayout);
})();
