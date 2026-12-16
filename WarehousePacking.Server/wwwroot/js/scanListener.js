// Barcode scanner working as a keyboard (HID keyboard wedge), listened to in
// the background — the page shows no scan field.
//
// The scanner "types" very fast and ends with Enter; that is how a scan is told
// apart from a person typing. A finished scan goes to .NET whatever holds the
// focus, except while a dialog is open: modals that expect a scan (the label
// check after shipping, picking a kuweta...) have their own field and keep
// receiving it as before.
window.scanListener = (function () {
    const MAX_INTERVAL_MS = 45;   // max. gap between two scanner keystrokes
    const MAX_ENTER_GAP_MS = 150; // max. gap between the last character and Enter
    const NEW_SEQUENCE_MS = 120;  // a longer pause starts a new sequence
    const MIN_LENGTH = 3;

    let state = null;
    let handle = 0;

    function dialogOpen() {
        return !!document.querySelector('dialog[open]');
    }

    function reset(now) {
        state.buffer = '';
        state.intervals = [];
        state.target = null;
        state.targetValue = null;
        state.last = now;
    }

    function onKeyDown(e) {
        if (!state || e.ctrlKey || e.altKey || e.metaKey) return;

        // A modal owns the scanner while it is open.
        if (dialogOpen()) {
            reset(performance.now());
            return;
        }

        const now = performance.now();
        const gap = now - state.last;

        if (e.key === 'Enter') {
            const code = state.buffer;
            const fast = state.intervals.length >= MIN_LENGTH - 1 &&
                state.intervals.every(function (i) { return i < MAX_INTERVAL_MS; });

            if (code.length >= MIN_LENGTH && fast && gap < MAX_ENTER_GAP_MS) {
                e.preventDefault();
                e.stopPropagation();

                // Undo what the scanner typed into a field that happened to have focus.
                if (state.target && state.targetValue !== null) {
                    state.target.value = state.targetValue;
                    state.target.dispatchEvent(new Event('input', { bubbles: true }));
                }

                state.dotNetRef.invokeMethodAsync('OnScanned', code);
            }

            reset(now);
            return;
        }

        if (e.key.length !== 1) return; // special keys

        if (gap > NEW_SEQUENCE_MS) {
            state.buffer = '';
            state.intervals = [];
            const el = document.activeElement;
            state.target = el && (el.tagName === 'INPUT' || el.tagName === 'TEXTAREA') ? el : null;
            state.targetValue = state.target ? state.target.value : null;
        } else {
            state.intervals.push(gap);
        }

        state.buffer += e.key;
        state.last = now;
    }

    return {
        /**
         * Starts listening and reports each scan to dotNetRef.OnScanned(code).
         * Returns a handle for detach() — a page being torn down must not stop
         * the listener a newly opened page has already started.
         */
        attach: function (dotNetRef) {
            state = { dotNetRef: dotNetRef, buffer: '', last: 0, target: null, targetValue: null, intervals: [] };
            document.addEventListener('keydown', onKeyDown, true);
            return ++handle;
        },

        detach: function (id) {
            if (id !== handle) return;
            document.removeEventListener('keydown', onKeyDown, true);
            state = null;
        }
    };
})();
