const storageKey = "psh.cookie-consent";

export function readConsent() {
    return localStorage.getItem(storageKey);
}

export function writeConsent(value) {
    try {
        localStorage.setItem(storageKey, value);
        return true;
    } catch {
        return false;
    }
}

export function subscribeStorage(dotNetRef) {
    let expiryTimer;
    const refresh = () => dotNetRef.invokeMethodAsync("HandleStorageChangedAsync", false);
    const setExpiry = (expiresAt) => {

        clearTimeout(expiryTimer);

        if (expiresAt == null) {
            return;
        }

        const remaining = expiresAt - Date.now();

        if (remaining <= 0) {
            expiryTimer = setTimeout(refresh, 0);
            return;
        }

        expiryTimer = setTimeout(() => setExpiry(expiresAt), Math.min(remaining, 2147483647));
    };

    const onStorage = (event) => {
        if ((event.key === storageKey || event.key === null) && event.storageArea === localStorage) {
            dotNetRef.invokeMethodAsync("HandleStorageChangedAsync", true);
        }
    };

    const onVisible = () => {
        if (document.visibilityState === "visible") {
            refresh();
        }
    };
    const onPageShow = (event) => {
        if (event.persisted) {
            refresh();
        }
    };

    window.addEventListener("storage", onStorage);
    document.addEventListener("visibilitychange", onVisible);
    window.addEventListener("pageshow", onPageShow);

    return {
        setExpiry,
        dispose() {
            clearTimeout(expiryTimer);
            window.removeEventListener("storage", onStorage);
            document.removeEventListener("visibilitychange", onVisible);
            window.removeEventListener("pageshow", onPageShow);
        }
    };
}

export function observeBannerOffset(element) {
    const root = document.documentElement;

    const update = () => {
        if (!element) {
            root.removeAttribute("data-cookie-banner-open");
            root.style.removeProperty("--cookie-banner-height");
            return;
        }

        const rect = element.getBoundingClientRect();
        const bottomGap = Math.max(0, window.innerHeight - rect.bottom);
        const totalHeight = Math.ceil(rect.height + bottomGap);
        root.setAttribute("data-cookie-banner-open", "true");
        root.style.setProperty("--cookie-banner-height", `${totalHeight}px`);
    };

    update();

    let resizeObserver = null;
    if (typeof ResizeObserver !== "undefined" && element) {
        resizeObserver = new ResizeObserver(update);
        resizeObserver.observe(element);
    }

    window.addEventListener("resize", update);

    return {
        dispose() {
            resizeObserver?.disconnect();
            window.removeEventListener("resize", update);
            root.removeAttribute("data-cookie-banner-open");
            root.style.removeProperty("--cookie-banner-height");
        }
    };
}
