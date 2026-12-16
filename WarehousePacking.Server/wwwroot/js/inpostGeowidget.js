// InPost Geowidget v5 — a map of parcel lockers to pick from.
//
// The widget's script and stylesheet are loaded on first use only, so pages
// that never open the map do not pay for it. The widget reports a selection
// by dispatching the event named in its `onpoint` attribute on document; the
// point arrives in `detail` (documented as `details` in places, so both are read).
window.inpostGeowidget = (function () {
    const EVENT_NAME = 'kpInpostPointSelected';
    let loading = null;
    let active = null; // { container, handler }

    function loadAssets(baseUrl) {
        if (loading) return loading;

        const base = baseUrl.replace(/\/+$/, '');
        loading = new Promise(function (resolve, reject) {
            const css = document.createElement('link');
            css.rel = 'stylesheet';
            css.href = base + '/inpost-geowidget.css';
            document.head.appendChild(css);

            const script = document.createElement('script');
            script.src = base + '/inpost-geowidget.js';
            script.defer = true;
            script.onload = function () { resolve(); };
            script.onerror = function () {
                loading = null; // allow a retry once the network is back
                reject(new Error('Nie udało się załadować mapy InPost.'));
            };
            document.head.appendChild(script);
        });

        return loading;
    }

    // The modal opens just after its content renders, and a map created in a
    // hidden container measures itself as 0x0.
    async function whenVisible(el) {
        while (el.isConnected && el.clientHeight === 0) {
            await new Promise(function (resolve) { setTimeout(resolve, 16); });
        }
        return el.isConnected;
    }

    function describe(point) {
        const address = point.address || {};
        const lines = [address.line1, address.line2].filter(Boolean).join(', ');
        return lines || point.location_description || '';
    }

    function close() {
        if (!active) return;
        document.removeEventListener(EVENT_NAME, active.handler);
        active.container.innerHTML = '';
        active = null;
    }

    return {
        /**
         * Renders the map into `container` and reports the chosen point to
         * `dotNetRef.OnPointSelected(name, address)`.
         */
        open: async function (container, baseUrl, token, dotNetRef) {
            close();
            await loadAssets(baseUrl);
            if (!await whenVisible(container)) return; // dismissed in the meantime

            const widget = document.createElement('inpost-geowidget');
            widget.setAttribute('token', token);
            widget.setAttribute('language', 'pl');
            widget.setAttribute('config', 'parcelCollect');
            widget.setAttribute('onpoint', EVENT_NAME);

            const handler = function (event) {
                const point = event.detail || event.details;
                if (!point || !point.name) return;
                dotNetRef.invokeMethodAsync('OnPointSelected', point.name, describe(point));
            };

            document.addEventListener(EVENT_NAME, handler);
            container.innerHTML = '';
            container.appendChild(widget);
            active = { container: container, handler: handler };
        },

        close: close
    };
})();
