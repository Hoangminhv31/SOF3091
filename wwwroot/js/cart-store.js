(() => {
    const storageKey = "moc-market-cart-v1";

    function read() {
        try {
            const value = JSON.parse(localStorage.getItem(storageKey) || "[]");
            return Array.isArray(value) ? value.filter(x => Number(x.productId) > 0 && Number(x.quantity) > 0) : [];
        } catch {
            return [];
        }
    }

    function write(items) {
        localStorage.setItem(storageKey, JSON.stringify(items));
        window.dispatchEvent(new Event("moc-cart-updated"));
    }

    function updateBadges() {
        const count = read().reduce((sum, item) => sum + Number(item.quantity || 0), 0);
        document.querySelectorAll("[data-cart-count]").forEach(element => {
            element.textContent = String(count);
            element.hidden = count === 0;
        });
    }

    window.MocCart = { read, write };
    window.addEventListener("moc-cart-updated", updateBadges);
    window.addEventListener("storage", updateBadges);
    updateBadges();
})();
