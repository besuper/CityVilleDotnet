const cvClientErrorsUrl = document.currentScript.dataset.url;

let cvClientErrorsSent = 0;

function recordClientError(type, details) {
	if (cvClientErrorsSent >= 50) {
		return;
	}

	cvClientErrorsSent++;

	const body = JSON.stringify({ flashPlayer: cvFlashPlayer, type: type, details: details.slice(0, 6).map(x => String((x && x.stack) || x).slice(0, 2000)) });

	navigator.sendBeacon(cvClientErrorsUrl, new Blob([body], { type: "application/json" }));
}

function recordFlashError(args) {
	const type = String(args[0]);

	if (type.startsWith("flash_error")) {
		recordClientError(type.slice(0, 64), args.slice(1));
	}
}

const cvConsoleError = console.error;

console.error = function () {
	recordClientError("console_error", Array.prototype.slice.call(arguments));
	cvConsoleError.apply(console, arguments);
};

const cvConsoleLog = console.log;

function isAbortedLoad(message) {
	return /Error during (URLLoader load|movie loading) of/.test(message) && message.includes("FetchError(");
}

console.log = function (message) {
	if (typeof message === "string" && message.startsWith("%cERROR") && !isAbortedLoad(message)) {
		recordClientError("ruffle_error", [message.replace(/%c/g, "")]);
	}

	cvConsoleLog.apply(console, arguments);
};

addEventListener("error", function (e) {
	recordClientError("js_error", [e.message, e.filename + ":" + e.lineno + ":" + e.colno, (e.error && e.error.stack) || ""]);
});

addEventListener("unhandledrejection", function (e) {
	recordClientError("js_unhandled_rejection", [e.reason]);
});
