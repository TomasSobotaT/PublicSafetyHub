(() => {
    const storageKey = "PublicSafetyHub.Theme";
    const root = document.documentElement;
    const themeColor = document.querySelector('meta[name="theme-color"]');

    function apply(useDark)
    {
        root.dataset.bsTheme = useDark ? "dark" : "light";
        themeColor.content = useDark ? "#115a95" : "#0062b5";
    }

    let useDark = false;
    try
    {
        useDark = localStorage.getItem(storageKey) === "dark";
    } catch
    {

    }

    apply(useDark);

    window.publicSafetyHubTheme = {
        isDark()
        {
            return root.dataset.bsTheme === "dark";
        },

        setDark(useDark)
        {
            apply(useDark);

            try
            {
                localStorage.setItem(storageKey, root.dataset.bsTheme);
            } catch
            {

            }
        }
    };
})();
