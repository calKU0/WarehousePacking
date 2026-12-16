window.userSession = {
    // Trades a one-minute login ticket for the HttpOnly login cookie.
    start: async function (ticket) {
        const response = await fetch('/auth/session', {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({ ticket: ticket })
        });
        return response.ok;
    }
};
