window.publicSafetyHubAuth = {
    submitAuthorization: async function (url, fields) {
        const response = await fetch(url, {
            method: "POST",
            body: new URLSearchParams(fields),
            credentials: "omit",
            cache: "no-store",
            redirect: "follow"
        });

        return {
            status: response.status,
            redirected: response.redirected,
            url: response.url,
            body: response.redirected ? null : await response.text()
        };
    }
};
