if (!(navigator.plugins && navigator.plugins["Shockwave Flash"])) {
	const { configure, replaceFlash } = await import("https://unpkg.com/swf2es@0.1");
	configure({ cache: true });
	replaceFlash();
}
