document.getElementById("worldSelect").addEventListener("change", function () {
	this.form.submit();
});

document.querySelectorAll('.cv-edit-object').forEach(button => {
	button.addEventListener('click', () => {
		const data = button.dataset;

		document.getElementById('editObjectTitle').textContent = data.id;
		document.getElementById('editObjectId').value = data.id;
		document.getElementById('editObjectItem').value = data.item;
		document.getElementById('editObjectClass').value = data.class;
		document.getElementById('editObjectState').value = data.state;
		document.getElementById('editObjectX').value = data.x;
		document.getElementById('editObjectY').value = data.y;
		document.getElementById('editObjectZ').value = data.z;
		document.getElementById('editObjectDirection').value = data.direction;
	});
});
