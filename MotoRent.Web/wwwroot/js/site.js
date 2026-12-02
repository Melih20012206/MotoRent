// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

const searchInput = document.getElementById("home-search");
const suggestionsList = document.getElementById("home-search-suggestions");

if (searchInput && suggestionsList) {
    const autocomplete = searchInput.closest(".moto-autocomplete");
    let timerId;
    let activeRequest;

    function closeSuggestions() {
        window.clearTimeout(timerId);
        activeRequest?.abort();
        suggestionsList.hidden = true;
        suggestionsList.replaceChildren();
    }

    searchInput.addEventListener("input", () => {
        closeSuggestions();

        const term = searchInput.value.trim();

        if (!term) {
            return;
        }

        timerId = window.setTimeout(async () => {
            const request = new AbortController();
            activeRequest = request;

            const url = new URL(searchInput.dataset.suggestionsUrl, window.location.origin);
            url.searchParams.set("term", term);

            try {
                const response = await fetch(url, { signal: request.signal });

                if (!response.ok) {
                    console.warn("Грешка при зареждане на предложенията:", response.status);
                    return;
                }

                const values = await response.json();

                if (request.signal.aborted || searchInput.value.trim() !== term) {
                    return;
                }

                for (const value of values) {
                    const item = document.createElement("li");
                    const button = document.createElement("button");

                    button.type = "button";
                    button.textContent = value;

                    button.addEventListener("click", () => {
                        searchInput.value = value;
                        closeSuggestions();
                        searchInput.focus();
                    });

                    item.append(button);
                    suggestionsList.append(item);
                }

                suggestionsList.hidden = values.length === 0;
            } catch (error) {
                if (error.name !== "AbortError") {
                    console.warn("Предложенията за търсене не можаха да се заредят.", error);
                }
            }
        }, 150);
    });

    autocomplete.addEventListener("keydown", event => {
        if (suggestionsList.hidden) {
            return;
        }

        if (event.key === "Escape") {
            event.preventDefault();
            closeSuggestions();
            searchInput.focus();
            return;
        }

        if (event.key !== "ArrowDown" && event.key !== "ArrowUp") {
            return;
        }

        const buttons = Array.from(suggestionsList.querySelectorAll("button"));
        const currentIndex = buttons.indexOf(document.activeElement);
        const nextIndex = event.key === "ArrowDown"
            ? Math.min(currentIndex + 1, buttons.length - 1)
            : currentIndex - 1;

        event.preventDefault();

        if (nextIndex < 0) {
            searchInput.focus();
        } else {
            buttons[nextIndex]?.focus();
        }
    });

    autocomplete.addEventListener("focusout", event => {
        if (!autocomplete.contains(event.relatedTarget)) {
            closeSuggestions();
        }
    });
}