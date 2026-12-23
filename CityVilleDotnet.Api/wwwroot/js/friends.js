document.querySelectorAll('.cv-remove-friend').forEach(function (btn) {
	btn.addEventListener('click', function () {
		var userName = this.dataset.username;
		document.getElementById('removeFriendName').textContent = userName;
		document.getElementById('removeFriendConfirm').href = '?handler=Remove&userName=' + encodeURIComponent(userName);
	});
});
