document.querySelectorAll("[data-submit-once]").forEach(form => {
	form.addEventListener("submit", () => {
		form.querySelector("[type=submit]").disabled = true;
	});
});
