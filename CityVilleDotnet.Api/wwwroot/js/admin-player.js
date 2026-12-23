const tab = location.hash && document.querySelector('.nav-tabs a[href="' + location.hash + '"]');

if (tab) {
	bootstrap.Tab.getOrCreateInstance(tab).show();
}

document.querySelector('.nav-tabs').addEventListener('shown.bs.tab', e => history.replaceState(null, '', e.target.hash));
