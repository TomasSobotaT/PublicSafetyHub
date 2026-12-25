window.publicSafetyHubAuth = {
    isGoogleAvailable() {
        return document.documentElement.dataset.googleLogin === "true";
    },

    submitPostForm(actionUrl, fields) {
        const form = document.createElement("form");
        form.method = "POST";
        form.action = actionUrl;
        form.style.display = "none";

        for (const [name, value] of Object.entries(fields)) {
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = name;
            input.value = value;
            form.appendChild(input);
        }

        document.body.appendChild(form);
        form.submit();
        form.remove();
    }
};
