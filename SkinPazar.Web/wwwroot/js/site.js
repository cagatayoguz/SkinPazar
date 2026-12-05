document.addEventListener("change", event => {
    const select = event.target.closest("select[data-auto-submit]");
    if (select?.form) {
        select.form.requestSubmit();
    }
});

document.addEventListener("submit", event => {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) {
        event.preventDefault();
    }
});
