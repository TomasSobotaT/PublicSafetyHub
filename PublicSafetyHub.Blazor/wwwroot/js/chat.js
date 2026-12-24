(() => {
    const mobileQuery = window.matchMedia("(max-width: 600px), (max-height: 500px)");
    const maxComposerHeight = 116;
    const imeCompositionKeyCode = 229;

    function resizeTextarea(element) {
        if (!element) {
            return;
        }

        element.style.height = "auto";
        element.style.height = `${Math.min(element.scrollHeight, maxComposerHeight)}px`;
    }

    window.publicSafetyHubChat = {
        attachComposer(textarea, dotNetRef) {
            if (!textarea) {
                return null;
            }

            const onKeyDown = (event) => {
                if (event.isComposing || event.keyCode === imeCompositionKeyCode) {
                    return;
                }

                if (event.key === "Enter" && !event.shiftKey && !mobileQuery.matches) {
                    event.preventDefault();
                    dotNetRef.invokeMethodAsync("SubmitFromKeyboardAsync");
                }
            };

            const onInput = () => resizeTextarea(textarea);

            textarea.addEventListener("keydown", onKeyDown);
            textarea.addEventListener("input", onInput);
            resizeTextarea(textarea);

            return {
                dispose() {
                    textarea.removeEventListener("keydown", onKeyDown);
                    textarea.removeEventListener("input", onInput);
                }
            };
        },

        resizeComposer(textarea) {
            resizeTextarea(textarea);
        },

        isNearBottom(element, threshold = 50) {
            if (!element) {
                return true;
            }

            return element.scrollHeight - element.scrollTop - element.clientHeight <= threshold;
        },

        scrollToBottom(element) {
            if (!element) {
                return;
            }

            element.scrollTop = element.scrollHeight;
        }
    };
})();
