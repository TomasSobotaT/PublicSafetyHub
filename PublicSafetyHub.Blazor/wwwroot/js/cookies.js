const storageKey = "psh.cookie-consent";

export function readConsent() {
    try {
        return localStorage.getItem(storageKey);
    } catch {
        return null;
    }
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
    const onStorage = (event) => {
        if (event.storageArea !== localStorage) {
            return;
        }

        if (event.key !== storageKey && event.key !== null) {
            return;
        }

        dotNetRef.invokeMethodAsync("HandleStorageChangedAsync", event.newValue);
    };

    window.addEventListener("storage", onStorage);

    return {
        dispose() {
            window.removeEventListener("storage", onStorage);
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
