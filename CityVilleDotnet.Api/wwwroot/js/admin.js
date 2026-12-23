document.addEventListener("submit", e => {
    const message = e.target.dataset.confirm;

    if (message && !confirm(message)) e.preventDefault();
});
