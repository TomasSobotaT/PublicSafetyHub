(() => {
    const storageKey = "PublicSafetyHub.Language";

    window.publicSafetyHubLanguage = {
        read() {
            try {
                return localStorage.getItem(storageKey);
            } catch {
                return null;
            }
        },

        apply(language, persist) {
            document.documentElement.lang = language;

            if (persist) {
                try {
                    localStorage.setItem(storageKey, language);
                } catch {

                }
            }
        }
    };

    Blazor.start({
        configureRuntime: runtime => runtime.withConfig({ loadAllSatelliteResources: true })
    });
})();
