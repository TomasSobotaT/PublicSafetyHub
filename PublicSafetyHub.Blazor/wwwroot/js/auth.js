window.publicSafetyHubAuth = {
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

// Skutečná šířka adresy závisí na písmu i na jednotlivých znacích.
function fitAccountEmail() {
    const email = document.querySelector("#account-menu-panel:popover-open .account-email");
    if (!email) return;

    email.style.removeProperty("--email-size");
    const available = email.clientWidth;
    const required = email.scrollWidth;
    if (available > 0 && required > available) {
        const size = parseFloat(getComputedStyle(email).fontSize);
        email.style.setProperty("--email-size", `${size * (available - 1) / required}px`);
    }
}

document.addEventListener("toggle", event => {
    if (event.target.id === "account-menu-panel" && event.newState === "open") {
        fitAccountEmail();
    }
}, true);
window.addEventListener("resize", fitAccountEmail);
