/*
 * The parts of the navigation that only the browser can do:
 * - the path in the bar at the top, which follows the card in view (~/rf-emc-calc/filters/lc-filter),
 *   and the address in the URL, which follows along (…/#lc-filter),
 * - the keyboard shortcuts,
 * - jumping to a card or a group,
 * - saving the pinned cards and copying the link to a card.
 * The search window, the help and the phone menu are Blazor components in NavigationShell.razor.
 */
window.rfNavigation = (function () {
    const pinsStorageKey = "rf-emc-calc.pinned";

    let shell = null;
    let groups = [];
    let currentCardId = null;

    // After a jump, the smooth scrolling takes a moment. Until then, the path keeps the target
    // of the jump, instead of following the cards that pass by.
    const jumpDurationMs = 1000;
    let jumpEndsAt = 0;

    function slots() {
        return [...document.querySelectorAll(".card-slot")];
    }

    function navBarHeight() {
        return document.querySelector(".nav-bar")?.getBoundingClientRect().height ?? 0;
    }

    // ---------- Jumping ----------

    /**
     * Scrolls to a card and lets its border light up for a moment, so the eye finds it.
     */
    function jumpTo(cardId) {
        const slot = document.getElementById(cardId);

        if (slot === null) {
            return;
        }

        slot.scrollIntoView({ behavior: "smooth", block: "start" });
        showPath(slot);
        jumpEndsAt = Date.now() + jumpDurationMs;

        slot.classList.add("flash");
        setTimeout(() => slot.classList.remove("flash"), 1200);
    }

    /**
     * Jumps to the first card of a group. A pinned card of that group is skipped,
     * because it sits at the top of the page and not in its group.
     */
    function jumpToGroup(group) {
        const inGroup = slots().filter(slot => slot.dataset.group === group);
        const target = inGroup.find(slot => slot.dataset.pinned !== "true") ?? inGroup[0];

        if (target) {
            jumpTo(target.id);
        }
    }

    function jumpBy(step) {
        const all = slots();
        const index = all.findIndex(slot => slot.id === currentCardId);
        const next = all[Math.min(Math.max(index + step, 0), all.length - 1)];

        if (next) {
            jumpTo(next.id);
        }
    }

    // ---------- Path in the bar and address in the URL ----------

    /**
     * The card in view is the one whose top edge is closest below the bar, so the card that was
     * just scrolled to. With several columns, several cards reach the bar at once, and the one
     * that starts lowest is the newest. If two start at the same height, the left one counts.
     */
    function findCardInView() {
        const top = navBarHeight() + 8;
        const candidates = slots().filter(slot => {
            const rect = slot.getBoundingClientRect();
            return rect.top <= top + 60 && rect.bottom > top;
        });

        candidates.sort((a, b) => {
            const rectA = a.getBoundingClientRect();
            const rectB = b.getBoundingClientRect();
            return (rectB.top - rectA.top) || (rectA.left - rectB.left);
        });

        return candidates[0] ?? null;
    }

    /**
     * Shows the path of a card in the bar and puts its address into the URL.
     * Without a card, at the very top of the page, both are plain.
     */
    function showPath(slot) {
        const path = document.getElementById("nav-path");

        if (path === null) {
            return;
        }

        if (slot === null) {
            currentCardId = null;
            path.textContent = "~/rf-emc-calc";
            history.replaceState(null, "", location.pathname + location.search);
            return;
        }

        if (slot.id === currentCardId) {
            return;
        }

        currentCardId = slot.id;
        const group = slot.dataset.group;

        path.replaceChildren(
            "~/rf-emc-calc/",
            pathLink(group, () => jumpToGroup(group)),
            "/",
            pathLink(slot.id, () => jumpTo(slot.id)));

        history.replaceState(null, "", "#" + slot.id);
    }

    function updatePath() {
        // During a jump, the path already shows the target.
        if (Date.now() < jumpEndsAt) {
            return;
        }

        showPath(window.scrollY < 10 ? null : findCardInView());
    }

    /**
     * A part of the path that jumps when clicked. A button instead of a link, so the router of
     * Blazor does not treat the click as a page navigation.
     */
    function pathLink(text, onClick) {
        const button = document.createElement("button");
        button.className = "path-link";
        button.textContent = text;
        button.addEventListener("click", onClick);
        return button;
    }

    // Updates the path at most once per frame while scrolling.
    let isUpdateScheduled = false;

    function schedulePathUpdate() {
        if (isUpdateScheduled) {
            return;
        }

        isUpdateScheduled = true;
        requestAnimationFrame(() => {
            isUpdateScheduled = false;
            updatePath();
        });
    }

    // ---------- Keyboard shortcuts ----------

    function isTyping(event) {
        const tag = event.target.tagName;
        return tag === "INPUT" || tag === "SELECT" || tag === "TEXTAREA";
    }

    function onKeyDown(event) {
        if (event.key === "Escape") {
            shell?.invokeMethodAsync("CloseAll");
            return;
        }

        // Ctrl+K opens the search even from an input field, all other keys only outside of them.
        if ((event.ctrlKey || event.metaKey) && event.key.toLowerCase() === "k") {
            event.preventDefault();
            shell?.invokeMethodAsync("OpenSearch");
            return;
        }

        if (isTyping(event) || event.ctrlKey || event.metaKey || event.altKey) {
            return;
        }

        const groupNumber = Number.parseInt(event.key, 10);

        if (groupNumber >= 1 && groupNumber <= groups.length) {
            jumpToGroup(groups[groupNumber - 1]);
            return;
        }

        switch (event.key) {
            case "/":
                event.preventDefault();
                shell?.invokeMethodAsync("OpenSearch");
                break;

            case "?":
                shell?.invokeMethodAsync("OpenHelp");
                break;

            case "j":
                jumpBy(1);
                break;

            case "k":
                jumpBy(-1);
                break;
        }
    }

    // ---------- Called by Blazor ----------

    function init(shellReference, groupNames) {
        shell = shellReference;
        groups = groupNames;

        document.addEventListener("keydown", onKeyDown);
        window.addEventListener("scroll", schedulePathUpdate, { passive: true });
        window.addEventListener("resize", schedulePathUpdate);
    }

    /**
     * Called once the cards are rendered. A link like …/#lc-filter can only scroll to its card now,
     * because the browser tried that before Blazor had rendered anything.
     */
    function cardsReady() {
        const cardId = decodeURIComponent(location.hash.slice(1));

        if (cardId && document.getElementById(cardId)) {
            // Wait a moment, so the masonry layout has placed the cards.
            setTimeout(() => jumpTo(cardId), 300);
        }

        schedulePathUpdate();
    }

    /**
     * The pinned cards are saved in the browser only. If storage is blocked, for example in a
     * private window, pinning still works until the page is closed.
     */
    function loadPins() {
        try {
            const saved = JSON.parse(localStorage.getItem(pinsStorageKey) ?? "[]");
            return Array.isArray(saved) ? saved.filter(id => typeof id === "string") : [];
        } catch {
            return [];
        }
    }

    function savePins(cardIds) {
        try {
            localStorage.setItem(pinsStorageKey, JSON.stringify(cardIds));
        } catch {
            // Storage is blocked, so the pins are only kept until the page is closed.
        }
    }

    async function copyLink(cardId) {
        const link = location.origin + location.pathname + "#" + cardId;

        try {
            await navigator.clipboard.writeText(link);
            return true;
        } catch {
            // The clipboard is not available, for example on pages without HTTPS.
            return false;
        }
    }

    return { init, cardsReady, jumpTo, jumpToGroup, loadPins, savePins, copyLink };
})();
