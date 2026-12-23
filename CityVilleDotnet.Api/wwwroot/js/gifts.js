document.getElementById('materialSearch').addEventListener('input', function () {
	const query = this.value.trim().toLowerCase();
	const materials = document.querySelectorAll('.cv-material');

	for (let i = 0; i < materials.length; i++) {
		const hidden = query !== '' && materials[i].getAttribute('data-name').indexOf(query) === -1;
		materials[i].style.display = hidden ? 'none' : '';
	}
});
