(() => {
    const badge = document.getElementById("qr-order-count");
    const link = document.getElementById("qr-orders-link");
    const toast = document.getElementById("staff-order-toast");
    if (!badge || !link) return;

    let previousCount = null;
    let toastTimer;

    async function refreshCount() {
        try {
            const response = await fetch("/Orders/PendingQrCount", {
                credentials: "same-origin",
                cache: "no-store",
                headers: { Accept: "application/json" }
            });
            if (!response.ok) return;
            const data = await response.json();
            const count = Number(data.count) || 0;
            badge.textContent = String(count);
            badge.hidden = count === 0;

            if (previousCount !== null && count > previousCount && toast) {
                toast.hidden = false;
                clearTimeout(toastTimer);
                toastTimer = setTimeout(() => { toast.hidden = true; }, 6000);
            }
            previousCount = count;
        } catch {
            // A temporary network failure should not interrupt the page.
        }
    }

    refreshCount();
    window.setInterval(refreshCount, 15000);
})();
