/*
 * The parts of the navigation that Blazor cannot do on its own:
 * - finding the card at the top of the view while scrolling,
 * - listening to the keys on the whole page,
 * - scrolling smoothly to a card,
 * - keeping the focus inside an open window and giving it back when the window closes.
 * Everything else, like the path, the shortcuts, the pins and the links, is C# in CardNavigator.cs
 * and NavigationShell.razor. This file only reports to it and scrolls.
 */
window.rfNavigation = (function () {
    let shell = null;
    let reportedCardId = null;

    // After a jump, the smooth scrolling takes a moment. Until then, the cards that pass by are
    // not reported, so the path keeps the target of the jump. A check afterwards catches up.
    const jumpDurationMs = 1000;
    let jumpEndsAt = 0;

    function slots() {
        return [...document.querySelectorAll(".card-slot")];
    }

    function navBarHeight() {
        return document.querySelector(".nav-bar")?.getBoundingClientRect().height ?? 0;
    }

    // ---------- Card in view ----------

    /**
     * The card in view is the one whose top edge is closest below the bar, so the card that was
     * just scrolled to. With several columns, several cards reach the bar at once, and the one
     * that starts lowest is the newest. If two start at the same height, the left one counts.
     *
     * The card that is already shown stays as long as it is one of them. Otherwise, after a jump,
     * the path would switch to a neighbor in another column that starts a little lower.
     */
    function findCardInView() {
        const top = navBarHeight() + 8;
        const candidates = slots().filter(slot => {
            const rect = slot.getBoundingClientRect();
            return rect.top <= top + 60 && rect.bottom > top;
        });

        const shownCard = candidates.find(slot => slot.id === reportedCardId);

        if (shownCard) {
            return shownCard;
        }

        candidates.sort((a, b) => {
            const rectA = a.getBoundingClientRect();
            const rectB = b.getBoundingClientRect();
            return (rectB.top - rectA.top) || (rectA.left - rectB.left);
        });

        return candidates[0] ?? null;
    }

    // After a jump, the card in view is reported once even if it did not change, see scrollToCard.
    let isReportForced = false;

    /**
     * Tells C# which card is in view, but only when it changed. At the very top of the page, there is none.
     */
    function reportCardInView() {
        if (Date.now() < jumpEndsAt) {
            return;
        }

        const cardId = window.scrollY < 10 ? null : (findCardInView()?.id ?? null);

        if (cardId !== reportedCardId || isReportForced) {
            isReportForced = false;
            reportedCardId = cardId;
            shell?.invokeMethodAsync("ShowCardInView", cardId);
        }
    }

    // Checks at most once per frame while scrolling.
    let isCheckScheduled = false;

    function scheduleCheck() {
        if (isCheckScheduled) {
            return;
        }

        isCheckScheduled = true;
        requestAnimationFrame(() => {
            isCheckScheduled = false;
            reportCardInView();
        });
    }

    // ---------- Keys ----------

    /**
     * Whether the key goes into a field. A checkbox takes no text, so the shortcuts still work after clicking one.
     */
    function isTypingIn(element) {
        if (element.tagName === "INPUT") {
            return element.type !== "checkbox" && element.type !== "radio";
        }

        return element.tagName === "SELECT" || element.tagName === "TEXTAREA" || element.isContentEditable;
    }

    /**
     * Keeps the Tab key inside an open window (search or help), so the focus does not move to the
     * page behind it. After the last element, Tab goes back to the first one, and the other way round.
     */
    function keepFocusInWindow(event) {
        const panel = document.querySelector(".overlay-panel");

        if (panel === null) {
            return;
        }

        const focusable = [...panel.querySelectorAll("input, button")];
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        const isLeaving = event.shiftKey ? document.activeElement === first : document.activeElement === last;

        if (isLeaving || !panel.contains(document.activeElement)) {
            event.preventDefault();
            (event.shiftKey ? last : first)?.focus();
        }
    }

    const arrowKeys = ["ArrowLeft", "ArrowRight", "ArrowUp", "ArrowDown"];

    /**
     * Passes every key to C#, which decides what it does. Only the default action of the browser has to
     * be stopped here, because that is not possible later: Ctrl+K and "/" open the own search of some browsers,
     * and the arrow keys would scroll the page by a few lines in addition to the jump.
     */
    function onKeyDown(event) {
        // Picking an autofill entry sends a keydown without a key. While an input method composes
        // a character, for example for Chinese, the keys belong to it.
        if (typeof event.key !== "string" || event.isComposing) {
            return;
        }

        if (event.key === "Tab") {
            keepFocusInWindow(event);
            return;
        }

        const isTyping = isTypingIn(event.target);
        const hasCommandKey = event.ctrlKey || event.metaKey;

        // Ctrl+Shift+K is left to the browser, Firefox opens its console with it.
        const isSearchKey = hasCommandKey
            ? event.key.toLowerCase() === "k" && !event.shiftKey
            : event.key === "/" && !isTyping && !event.altKey;

        // The arrow keys jump between cards, but not in a field, where they move the cursor or change
        // the selection, and not while the search is open, where they move through the results.
        const isJumpArrow = arrowKeys.includes(event.key)
            && !isTyping && !hasCommandKey && !event.altKey && !event.shiftKey
            && document.querySelector(".overlay") === null;

        // In the search field, up and down move through the results. Some browsers would also move
        // the cursor to the start or the end of the text.
        const isResultArrow = (event.key === "ArrowUp" || event.key === "ArrowDown")
            && event.target instanceof Element && event.target.closest(".search-field") !== null;

        if (isSearchKey || isJumpArrow || isResultArrow) {
            event.preventDefault();
        }

        shell?.invokeMethodAsync("OnKeyDown", event.key, hasCommandKey, event.altKey, event.shiftKey, isTyping, event.repeat);
    }

    // ---------- Called by C# ----------

    // The element that had the focus before a window opened, so closing the window gives it back.
    let focusBeforeWindow = null;

    function rememberFocus() {
        focusBeforeWindow = document.activeElement;
    }

    function restoreFocus() {
        if (focusBeforeWindow instanceof HTMLElement && document.contains(focusBeforeWindow)) {
            focusBeforeWindow.focus({ preventScroll: true });
        }

        focusBeforeWindow = null;
    }

    function init(shellReference) {
        shell = shellReference;

        document.addEventListener("keydown", onKeyDown);
        window.addEventListener("scroll", scheduleCheck, { passive: true });
        window.addEventListener("resize", scheduleCheck);

        // After a reload, the browser may already be scrolled down.
        scheduleCheck();
    }

    /**
     * Scrolls to a card. Its green border as the selected card comes from Home.razor.
     * The card also gets the focus, so the Tab key continues in this card and not at the old place.
     * With "reduce motion" set in the system, the page jumps instead of scrolling smoothly.
     */
    function scrollToCard(cardId) {
        const slot = document.getElementById(cardId);

        if (slot === null) {
            return;
        }

        const reduceMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
        slot.scrollIntoView({ behavior: reduceMotion ? "auto" : "smooth", block: "start" });
        slot.focus({ preventScroll: true });

        reportedCardId = cardId;
        jumpEndsAt = Date.now() + jumpDurationMs;

        // After the jump, the card in view is reported again, even if it did not change. If the user
        // scrolled on during the jump, or a report came in between, C# gets the right card this way.
        setTimeout(() => {
            isReportForced = true;
            scheduleCheck();
        }, jumpDurationMs + 50);

    }

    /**
     * A card was selected by a click into it, so the path shows it. It stays there while it is at the top.
     */
    function markShown(cardId) {
        reportedCardId = cardId;
    }

    return { init, scrollToCard, markShown, rememberFocus, restoreFocus };
})();
