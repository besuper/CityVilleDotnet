function showCheatAlert(message, type) {
	const alert = document.getElementById('cheatAlert');
	alert.textContent = message;
	alert.className = 'alert alert-' + type;
	setTimeout(function () {
		alert.className = 'alert d-none';
	}, 3000);
}

function updateResources() {
	const body = {};
	const gold = document.getElementById('cheatGold').value;
	const cash = document.getElementById('cheatCash').value;
	const xp = document.getElementById('cheatXp').value;
	const level = document.getElementById('cheatLevel').value;
	const goods = document.getElementById('cheatGoods').value;
	const premiumGoods = document.getElementById('cheatPremiumGoods').value;

	if (gold !== '') body.gold = parseInt(gold);
	if (cash !== '') body.cash = parseInt(cash);
	if (xp !== '') body.xp = parseInt(xp);
	if (level !== '') body.level = parseInt(level);
	if (goods !== '') body.goods = parseInt(goods);
	if (premiumGoods !== '') body.premiumGoods = parseInt(premiumGoods);

	if (Object.keys(body).length === 0) {
		showCheatAlert('Fill in at least one field', 'warning');
		return;
	}

	fetch('/api/cheat/resources', {
		method: 'POST',
		headers: {'Content-Type': 'application/json'},
		body: JSON.stringify(body)
	}).then(function (r) {
		if (r.ok) showCheatAlert('Resources updated! Reload the game to see changes.', 'success');
		else showCheatAlert('Error updating resources', 'danger');
	}).catch(function () {
		showCheatAlert('Request failed', 'danger');
	});
}

function addInventoryItem() {
	const itemName = document.getElementById('cheatItemName').value.trim();
	const amount = parseInt(document.getElementById('cheatItemAmount').value) || 1;
	const button = document.getElementById('cheatAddItem');

	if (!itemName) {
		showCheatAlert('Enter an item name', 'warning');
		return;
	}

	button.disabled = true;

	fetch('/api/cheat/inventory', {
		method: 'POST',
		headers: {'Content-Type': 'application/json'},
		body: JSON.stringify({itemName: itemName, amount: amount})
	}).then(function (r) {
		if (r.ok) showCheatAlert('Item added! Reload the game to see changes.', 'success');
		else showCheatAlert('Error adding item', 'danger');
	}).catch(function () {
		showCheatAlert('Request failed', 'danger');
	}).then(function () {
		button.disabled = false;
	});
}

document.getElementById("cheatUpdateResources").addEventListener("click", updateResources);
document.getElementById("cheatAddItem").addEventListener("click", addInventoryItem);
