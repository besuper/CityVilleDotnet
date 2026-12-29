const cvGameConfig = JSON.parse(document.getElementById("cvGameConfig").textContent);
const cvFlashPlugin = navigator.plugins && navigator.plugins["Shockwave Flash"];
const cvNativeFlash = !!cvFlashPlugin && cvFlashPlugin.filename !== "ruffle.js";
const cvFlashPlayer = cvNativeFlash ? "native" : cvGameConfig.fallbackPlayer;

document.cookie = "nativeFlash=" + (cvNativeFlash ? "1" : "0") + "; path=/; max-age=31536000; SameSite=Lax";

const cvTouch = matchMedia("(pointer: coarse)").matches;
const cvIos = /iPhone|iPad|iPod/.test(navigator.userAgent) || (navigator.platform === "MacIntel" && navigator.maxTouchPoints > 1);

if (cvTouch) {
	Object.defineProperty(window, "devicePixelRatio", { get: () => 1 });
}

function getUserInfo() {
	console.log("getUserInfo called");

	return {
		"zid": Number(cvGameConfig.uid),
		"uid": cvGameConfig.uid,
		"first_name": cvGameConfig.userName,
		"name": cvGameConfig.userName,
		"sex": "M",
		"pic_square": cvGameConfig.pictureUrl,
		"level": cvGameConfig.level
	};
}

function getFriendData() {
	console.log("getFriendData called");

	return cvGameConfig.friends;
}

function getAppFriendIds() {
	console.log("getAppFriendIds called");
	return [];
}

function onGameLoaded(seen, popp, canvas) {
	console.log("Game is loaded " + seen + ", " + popp + ", " + canvas);
}

function ZStatsCount() {
	console.log("ZStats", Array.prototype.slice.call(arguments));
	recordFlashError(Array.prototype.slice.call(arguments));
}

function ZStatsCountSample() {
	console.log("ZStats", Array.prototype.slice.call(arguments));
	recordFlashError(Array.prototype.slice.call(arguments, 1));
}

const cvLoadSteps = [];
let cvLoadStatsSent = false;

function recordLoadStats(step) {
	console.log("Load step completed: " + step);

	cvLoadSteps.push({ name: String(step).replace(/\W/g, "_").slice(0, 64), ms: Math.round(performance.now()) });
}

function sendLoadStats(completed) {
	if (cvLoadStatsSent) {
		return;
	}

	cvLoadStatsSent = true;
	cvLoadSteps.push({ name: completed ? "ready" : "left", ms: Math.round(performance.now()) });

	const body = JSON.stringify({ flashPlayer: cvFlashPlayer, completed: completed, steps: cvLoadSteps.slice(0, 200) });

	navigator.sendBeacon(cvGameConfig.loadStatsUrl, new Blob([body], { type: "application/json" }));
}

addEventListener("pagehide", function () {
	sendLoadStats(false);
});

function notifyJSClientIsReady() {
	console.log("notifyJSClientIsReady called");

	setTimeout(function () {
		getFlashApp().permissionDialogClosed("publish_stream", true);
		getFlashApp().permissionDialogClosed("publish_actions", true);
	}, 0);

	sendLoadStats(true);
}

function showStreamPermissions(permission) {
	setTimeout(function () {
		getFlashApp().permissionDialogClosed(permission, true);
	}, 0);
}

function getAssetOverrides() {
	console.log("getAssetOverrides called");
	return {};
}

function getRuntimeVars() {
	return cvGameConfig.runtimeVars;
}

function getExperiments() {
	return cvGameConfig.experiments;
}

function getLocaleOverrides() {
	return null;
}

function getFlashApp() {
	return document.getElementById('flashapp');
}

function sendRequest(handler, ids, data) {
	const xhr = new XMLHttpRequest();

	const fail = function () {
		console.warn("sendRequest failed: HTTP " + xhr.status);
		getFlashApp().onRequestSent("error", "", data, []);
	};

	xhr.open("POST", "/social/send-request");
	xhr.setRequestHeader("Content-Type", "application/json");

	xhr.onerror = fail;
	xhr.onload = function () {
		if (xhr.status !== 200) {
			fail();
			return;
		}

		const result = JSON.parse(xhr.responseText);
		getFlashApp().onRequestSent(result.error, result.type, data, result.ids);
	};

	xhr.send(JSON.stringify({ handler: handler, ids: (ids || []).map(String), data: data }));

	return true;
}

function completeSendRequest(b) {
	console.log("completeSendRequest called:", b)
}

function getFacebookId(uid, snid, callback) {
	setTimeout(function () {
		callback({ [uid]: uid });
	}, 0);
}

FB = {
	"ui": function (options, callback) {
		if (options.method === "friends.add") {
			window.open("/Friends/List", "_blank");
		}

		setTimeout(function () {
			callback(null);
		}, 0);
	}
};

ZYFrameManager = {
	"reloadApp": function () {
		console.log("Reload App");
		window.location.reload();
	},
	"navigateTo": function (url, silentLoad) {
		console.log("Navigate To " + url + " - " + silentLoad);

		if (/^gifts\.php/i.test(url)) {
			const queryIndex = url.indexOf("?");
			window.open("/Social/Gifts" + (queryIndex >= 0 ? url.substring(queryIndex) : ""), "_blank");
		}

		if (/^invite\.php/i.test(url)) {
			window.location.href = "/Friends/List";
		}

		if (/^crew\.php/i.test(url)) {
			const objectId = /[?&]mId=(\d+)/.exec(url);
			const gateName = /[?&]gname=([^&]*)/.exec(url);

			if (objectId) {
				const xhr = new XMLHttpRequest();
				xhr.open("POST", "/social/crew-request");
				xhr.setRequestHeader("Content-Type", "application/json");
				xhr.send(JSON.stringify({ objectId: parseInt(objectId[1], 10), gateName: gateName ? decodeURIComponent(gateName[1]) : null }));
			}
		}

		if (/^hotel\.php\?action=requestVIP/i.test(url)) {
			const hotelId = /[?&]hid=(\d+)/.exec(url);
			const ownerId = /[?&]uid=(\d+)/.exec(url);

			if (hotelId && ownerId) {
				const xhr = new XMLHttpRequest();
				xhr.open("POST", "/social/hotel-vip-request");
				xhr.setRequestHeader("Content-Type", "application/json");
				xhr.send(JSON.stringify({ hotelId: parseInt(hotelId[1], 10), ownerId: parseInt(ownerId[1], 10) }));
			}
		}
	},
	"openTab": function (a, b, c) {
		console.log("Open Tab" + a + " - " + b + " - " + c);
	},
	"switchToTab": function (a) {
		console.log("Switch To Tab" + a);
	}
}

window.RufflePlayer = window.RufflePlayer || {};
window.RufflePlayer.config = {
	allowScriptAccess: true,
	autoplay: "on",
	unmuteOverlay: "hidden",
	logLevel: "warn",
	polyfills: cvFlashPlayer !== "swf2es",
	allowFullscreen: true,
	wmode: "window",
	deviceFontRenderer: "canvas",
	maxExecutionDuration: 360,
	quality: cvTouch ? "low" : "high",
	preferredRenderer: cvIos ? "wgpu-webgl" : null
};

// Resize the game for mobile clients
if (cvTouch) {
	const fitGame = function () {
		const scale = Math.min(1, innerWidth / 960, innerHeight / 756);
		const container = document.getElementById("flashOuterContainer");
		container.style.width = (innerWidth / scale) + "px";
		container.style.height = (innerHeight / scale) + "px";
		container.style.transform = "scale(" + scale + ")";
	};

	addEventListener("resize", fitGame);
	document.addEventListener("DOMContentLoaded", fitGame);
}

function bindOverlayToggle(buttonId, bodyClass, icons) {
	const button = document.getElementById(buttonId);

	if (!button) {
		return;
	}

	button.addEventListener("click", function () {
		document.body.classList.toggle(bodyClass);
		icons.forEach(icon => button.firstElementChild.classList.toggle(icon));
	});
}

document.addEventListener("DOMContentLoaded", function () {
	bindOverlayToggle("cvMenuToggle", "cv-menu-open", ["bi-x-lg", "bi-list"]);
	bindOverlayToggle("cvCheatToggle", "cv-cheat-open", ["bi-chevron-up", "bi-chevron-down"]);

	document.getElementById("gameLocale").addEventListener("change", function () {
		document.cookie = "gameLocale=" + this.value + "; path=/; max-age=31536000; SameSite=Lax";
		window.location.reload();
	});
});
