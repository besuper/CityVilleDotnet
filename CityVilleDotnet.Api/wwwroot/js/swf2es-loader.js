if (!cvNativeFlash) {
	const { configure, replaceFlash, scripting } = await import("https://unpkg.com/swf2es@0.1");
	
	configure({ cache: { maxBytes: 256 * 1024 * 1024 } });
	const [player] = replaceFlash();

	await player.ready;
	patchGame(scripting(player));
}

function patchGame(movie) {
	const stopWaiting = movie.onFrame(() => {
		let game;

		try {
			game = movie.getClass("Global");
		} catch {
			return; // Preloader.swf has not loaded Game.swf yet
		}

		if (!game.ui) {
			return;
		}

		stopWaiting();
		
		waitForCatalogAssets(movie);
		fixNeighborSort(movie, game);
		fixSellNearActiveWonder(movie);
		ignoreFailedAssertions(movie);
		openAlpsUnlockDialog(movie);
		skipDisposedPicks(movie);
		showBuildingsWhilePanning(movie);
		keepTexturesBetweenZooms(movie);
		matchBackgroundColor(movie);
		refreshGroundOnNightChange(movie, game);
	});
}

// This fix #1009 spam on early clicks, the client only wait for MarketAssets.swf but not for ASwingAssets.swf
function waitForCatalogAssets(movie) {
	movie.hook("Display.UI", "static resolveIfAssetsHaveNotLoaded", (call) => {
		const assets = call.args[0];

		if (assets.indexOf("assets/dialogs/MarketAssets.swf") !== -1) {
			assets.push("assets/dialogs/ASwingAssets.swf");
		}

		return call.original(...call.args);
	});
}

// This fix the player's card not being on the left of Samantha. the original client as an issue when the position can be random
function fixNeighborSort(movie, game) {
	movie.hook("Display.NeighborUI.helpers.FriendBarSortHelper", "descendingLoginSort", (call) => {
		const [a, b] = call.args;
		const uid = game.player.uid;
		const isLast = (friend) => !friend.empty && (friend.fake || friend.uid === uid);

		if (isLast(a) !== isLast(b)) {
			return isLast(a) ? 1 : -1;
		}

		return isLast(a) ? 0 : a.lastLoginTimestamp - b.lastLoginTimestamp;
	});
}

// This fix #1034 when a building is removed while a wonder is active, the client uses the queue's items as its iterator and stops in the middle of the sell
function fixSellNearActiveWonder(movie) {
	movie.hook("Classes.sim.WonderShockwave", "onResourceChange", (call) => {
		const [building, from, to] = call.args;

		if (!from || to) {
			return call.original(...call.args);
		}

		call.self.ignoreObject(building);
	});
}

// Flash ignores enterDebugger, but swf2es doesn't support it and throws
function ignoreFailedAssertions(movie) {
	const engine = movie.getClass("GlobalEngine");

	movie.hook("GlobalEngine", "static assert", (call) => {
		const [condition, message] = call.args;

		if (!condition) {
			engine.error("Assert", `ASSERTION FAILED - ${message}`);
		}
	});
}

// This fix #1116 when clicking on the locked Alps, the only world with a custom unlock dialog in gameSettings
function openAlpsUnlockDialog(movie) {
	movie.hook("Classes.world.util.Worlds", "static showCustomUnlockDialogForWorld", () => {
		movie.getClass("Display.RAD.Dialogs").open(movie.getClass("Display.alpsUnlock.view.AlpsUnlockDialog"));
	});
}

// This fix #1009 on each frame, which stops the update of the whole city
function skipDisposedPicks(movie) {
	movie.hook("Classes.effects.MultiPickEffect", "viewable", (call) => {
		const container = call.self.brobject;

		if (container && !container.isDisposed) {
			return call.original(...call.args);
		}
	});
}

// Some performance fixes only in swf2es, mostly optimized for the GPU renderer; trying to stabilize the game at 30fps

// With renderer=gpu, the client only shows the buildings entering the screen once the camera stops
function showBuildingsWhilePanning(movie) {
	const renderTarget = movie.getClass("GlobalEngine").viewport.renderTarget;

	for (let i = 0; i < renderTarget.numLayers; i++) {
		renderTarget.getLayerAt(i).delayUpdate = false;
	}
}

// With renderer=gpu, the client drops and uploads again every texture of the city on each zoom, which freezes the game
function keepTexturesBetweenZooms(movie) {
	const renderer = movie.getClass("Bro.BroRenderer").currentRenderer;

	if (!renderer.useGPU) {
		return;
	}

	movie.hook("Bro.Molehill.MolehillRenderer", "computeTextureScaleFactor", () => 1);

	movie.hook("Bro.BroRenderer", "addCachedFrame", (call) => {
		call.original(...call.args);
		call.args[0].refCount++;
	});

	movie.hook("Classes.GameWorld", "cleanUp", (call) => {
		call.original(...call.args);
		renderer.clearFrameCache(true);
	});
}

// With renderer=gpu, the area around the map has the wrong green, separated from the map by a black line
function matchBackgroundColor(movie) {
	const config = movie.getClass("Config");
	const renderTarget = movie.getClass("GlobalEngine").viewport.renderTarget;

	// GameWorld.createTerritoryBG covers everything outside the player's land with 30% black, but the GPU cuts it at the map's edge
	const darken = (color) => [16, 8, 0].reduce((result, shift) => result | (((color >> shift) & 0xff) * 0.7) << shift, 0);

	movie.onFrame(() => {
		renderTarget.backgroundColor = darken(config.VIEWPORT_CLEAR_COLOR);
	});

	movie.hook("Bro.BroCanvas", "setCanvasSource", (call) => {
		call.args[6] = config.VIEWPORT_CLEAR_COLOR;
		return call.original(...call.args);
	});
}

// The client keeps the old color around the map, and keepTexturesBetweenZooms the old ground outside the screen
function refreshGroundOnNightChange(movie, game) {
	const config = movie.getClass("Config");
	const dayColor = movie.getClass("Classes.EmbeddedArt").VIEWPORT_CLEAR_COLOR;
	const viewport = movie.getClass("GlobalEngine").viewport;
	const groundFrames = [];
	let ground;

	movie.hook("Bro.BroCanvas", "setCanvasSource", (call) => {
		ground = call.self;
		return call.original(...call.args);
	});

	movie.hook("Bro.BroRenderer", "addCachedFrame", (call) => {
		call.original(...call.args);

		if (call.args[0].cacheKey.startsWith("canvas_tile_")) {
			groundFrames.push(call.args[0]);
		}
	});

	movie.hook("Classes.featuredata.CityAtNightData", "setActive", (call) => {
		call.original(...call.args);

		const theme = Array.from(game.player.themes).find((theme) => theme.hasClearColor());

		config.VIEWPORT_CLEAR_COLOR = theme ? theme.clearColor : dayColor;
		viewport.setDirty();

		if (ground) {
			const { left, top, width, height } = ground.canvasRect;

			for (const frame of groundFrames.splice(0)) {
				if (frame.isInCache) {
					frame.dispose();
				}
			}

			ground.setCanvasSource(ground.canvasSource, left, top, width, height, ground.transparent, config.VIEWPORT_CLEAR_COLOR, ground.tileSize, 1, 1);
		}
	});
}
