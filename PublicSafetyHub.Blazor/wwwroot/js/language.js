(() => {
    const storageKey = "PublicSafetyHub.Language";

    window.publicSafetyHubLanguage = {
        read()
        {
            try
            {
                return localStorage.getItem(storageKey);
            }
            catch
            {
                return null;
            }
        },

        apply(language, persist)
        {
            document.documentElement.lang = language;

            if (persist)
            {
                try
                {
                    localStorage.setItem(storageKey, language);
                }
                catch
                {

                }
            }
        }
    };

    if (window.publicSafetyHubLanguage.read() === "en-GB")
    {
        window.publicSafetyHubLanguage.apply("en-GB", false);

        for (const element of document.querySelectorAll("[data-startup-en]"))
        {
            element.textContent = element.dataset.startupEn;
        }
    }

    Blazor.start({
        configureRuntime: runtime => runtime.withConfig({ loadAllSatelliteResources: true })
    });
})();
