function waitForElementById(id, timeoutMs = 30000) {
	return new Promise((resolve, reject) => {
		const existing = document.getElementById(id);
		if (existing) {
			resolve(existing);
			return;
		}

		const observer = new MutationObserver(() => {
			const element = document.getElementById(id);
			if (element) {
				observer.disconnect();
				clearTimeout(timer);
				resolve(element);
			}
		});

		observer.observe(document.documentElement, {
			childList: true,
			subtree: true,
		});

		const timer = setTimeout(() => {
			observer.disconnect();
			reject(new Error(`Timed out waiting for element with id "${id}".`));
		}, timeoutMs);
	});
}