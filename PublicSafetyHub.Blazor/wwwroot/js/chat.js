(() => {
    const mobileQuery = window.matchMedia("(max-width: 600px), (max-height: 500px)");
    const maxComposerHeight = 116;
    const imeCompositionKeyCode = 229;

    function resizeTextarea(element) {
        if (!element) {
            return;
        }

        element.style.height = "auto";

        if (element.scrollHeight === 0) {
            element.style.removeProperty("height");
            element.style.overflowY = "hidden";
            return;
        }

        const height = Math.min(element.scrollHeight, maxComposerHeight);
        element.style.height = `${height}px`;
        element.style.overflowY = element.scrollHeight > maxComposerHeight ? "auto" : "hidden";
    }

    window.publicSafetyHubChat = {
        attachDialog(dialog, closeButton, dotNetRef) {
            if (!dialog) {
                return null;
            }

            let isDialogOpen = false;
            let previousBodyOverflow = null;

            const applyViewportHeight = () => {
                if (!isDialogOpen || !mobileQuery.matches || !window.visualViewport) {
                    dialog.style.removeProperty("--chat-vv-height");
                    return;
                }

                dialog.style.setProperty("--chat-vv-height", `${window.visualViewport.height}px`);
            };

            const unlockBodyScroll = () => {
                if (previousBodyOverflow !== null) {
                    document.body.style.overflow = previousBodyOverflow;
                    previousBodyOverflow = null;
                }
            };

            const lockBodyScroll = () => {
                if (previousBodyOverflow === null) {
                    previousBodyOverflow = document.body.style.overflow;
                    document.body.style.overflow = "hidden";
                }
            };

            const openDialog = (moveFocus) => {
                const useModal = mobileQuery.matches;

                if (dialog.open) {
                    dialog.close();
                }

                if (useModal) {
                    dialog.showModal();
                    lockBodyScroll();
                } else {
                    dialog.show();
                    unlockBodyScroll();
                }

                applyViewportHeight();
                resizeTextarea(dialog.querySelector("textarea"));

                if (moveFocus) {
                    if (useModal) {
                        closeButton?.focus();
                    } else {
                        const textarea = dialog.querySelector("textarea");
                        (textarea ?? closeButton)?.focus();
                    }
                }
            };

            const closeDialog = () => {
                if (dialog.open) {
                    dialog.close();
                }

                unlockBodyScroll();
                dialog.style.removeProperty("--chat-vv-height");
            };

            const onCancel = (event) => {
                event.preventDefault();
                dotNetRef.invokeMethodAsync("CloseFromDialogAsync");
            };

            const onMediaChange = () => {
                if (isDialogOpen) {
                    openDialog(false);
                }
            };

            dialog.addEventListener("cancel", onCancel);
            mobileQuery.addEventListener("change", onMediaChange);

            if (window.visualViewport) {
                window.visualViewport.addEventListener("resize", applyViewportHeight);
                window.visualViewport.addEventListener("scroll", applyViewportHeight);
            }

            return {
                setOpen(open) {
                    if (open === isDialogOpen) {
                        return;
                    }

                    isDialogOpen = open;

                    if (open) {
                        openDialog(true);
                    } else {
                        closeDialog();
                    }
                },

                dispose() {
                    dialog.removeEventListener("cancel", onCancel);
                    mobileQuery.removeEventListener("change", onMediaChange);

                    if (window.visualViewport) {
                        window.visualViewport.removeEventListener("resize", applyViewportHeight);
                        window.visualViewport.removeEventListener("scroll", applyViewportHeight);
                    }

                    closeDialog();
                }
            };
        },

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
