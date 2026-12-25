let tagStarted = false;
let allowed = false;
let measurementId = null;

export function start(id) {
    if (!id) {
        return false;
    }

    if (tagStarted) {
        return allowed && id === measurementId;
    }

    measurementId = id;
    allowed = true;
    window[`ga-disable-${id}`] = false;
    window.dataLayer = window.dataLayer || [];
    window.gtag = window.gtag || function () {
        window.dataLayer.push(arguments);
    };

    window.gtag("consent", "default", {
        analytics_storage: "denied",
        ad_storage: "denied",
        ad_user_data: "denied",
        ad_personalization: "denied"
    });
    window.gtag("consent", "update", {
        analytics_storage: "granted"
    });
    window.gtag("js", new Date());
    window.gtag("config", id, {
        send_page_view: true,
        allow_google_signals: false,
        allow_ad_personalization_signals: false,
        page_location: `${location.origin}/`,
        page_referrer: ""
    });

    const script = document.createElement("script");
    script.async = true;
    script.src = `https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(id)}`;
    script.onerror = () => {
        allowed = false;
        window[`ga-disable-${id}`] = true;
    };

    tagStarted = true;
    document.head.appendChild(script);
    return true;
}

export function stop() {
    allowed = false;

    if (!measurementId) {
        return;
    }

    window[`ga-disable-${measurementId}`] = true;

    if (typeof window.gtag === "function") {
        window.gtag("consent", "update", {
            analytics_storage: "denied",
            ad_storage: "denied",
            ad_user_data: "denied",
            ad_personalization: "denied"
        });
    }
}

export function clearAnalyticsCookies() {
    const cookieEntries = document.cookie ? document.cookie.split(";") : [];
    const analyticsCookieNames = [];

    for (const entry of cookieEntries) {
        const equalsIndex = entry.indexOf("=");
        const name = (equalsIndex >= 0 ? entry.slice(0, equalsIndex) : entry).trim();

        if (name === "_ga" || name.startsWith("_ga_")) {
            analyticsCookieNames.push(name);
        }
    }

    if (analyticsCookieNames.length === 0) {
        return;
    }

    const hostnameParts = location.hostname.split(".");
    const domainCandidates = [null, location.hostname];

    for (let i = 0; i < hostnameParts.length - 1; i++) {
        const parentDomain = hostnameParts.slice(i).join(".");
        domainCandidates.push(parentDomain);
        domainCandidates.push(`.${parentDomain}`);
    }

    const uniqueDomains = [...new Set(domainCandidates)];
    const expired = "expires=Thu, 01 Jan 1970 00:00:00 GMT; max-age=0";

    for (const name of analyticsCookieNames) {
        for (const domain of uniqueDomains) {
            const domainAttribute = domain ? `; domain=${domain}` : "";
            document.cookie = `${name}=; ${expired}; path=/${domainAttribute}`;
        }
    }
}

export function isTagStarted() {
    return tagStarted;
}

export function reload() {
    location.reload();
}
