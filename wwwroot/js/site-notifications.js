(() => {
    document.querySelectorAll("[data-site-toast]").forEach(toast => {
        const closeButton = toast.querySelector(".site-toast-close");
        closeButton?.addEventListener("click", () => toast.remove());
        window.setTimeout(() => toast.remove(), 7000);
    });

    const toast = document.getElementById("customer-order-toast");
    const message = toast?.querySelector("span");
    const closeButton = toast?.querySelector("button");
    if (!toast || !message || !closeButton) return;

    const storageKey = "moc-order-watch";
    let toastTimer;

    function showToast(text) {
        message.textContent = text;
        toast.hidden = false;
        window.clearTimeout(toastTimer);
        toastTimer = window.setTimeout(() => { toast.hidden = true; }, 8000);
    }

    closeButton.addEventListener("click", () => {
        window.clearTimeout(toastTimer);
        toast.hidden = true;
    });

    function readWatch() {
        try {
            const value = JSON.parse(sessionStorage.getItem(storageKey) || "null");
            if (value && typeof value.code === "string" && typeof value.phone === "string"
                && typeof value.status === "string" && typeof value.paymentStatus === "string") {
                return value;
            }
        } catch (error) {
            console.warn("Không thể đọc thông tin theo dõi đơn hàng.", error);
        }
        return null;
    }

    function saveWatch(watch) {
        try {
            sessionStorage.setItem(storageKey, JSON.stringify(watch));
        } catch (error) {
            console.warn("Không thể lưu thông tin theo dõi đơn hàng.", error);
        }
    }

    const orderElement = document.querySelector("[data-order-code][data-order-phone]");
    const pageOrder = orderElement?.dataset.orderCode && orderElement.dataset.orderPhone
        ? {
            code: orderElement.dataset.orderCode,
            phone: orderElement.dataset.orderPhone,
            status: orderElement.dataset.orderStatus || "",
            statusLabel: orderElement.dataset.orderStatusLabel || orderElement.dataset.orderStatus || "",
            paymentStatus: orderElement.dataset.orderPaymentStatus || "",
            paymentStatusLabel: orderElement.dataset.orderPaymentStatusLabel || orderElement.dataset.orderPaymentStatus || "",
            cancellationReason: orderElement.dataset.orderCancellationReason || "",
            deliveryStatus: orderElement.dataset.orderDeliveryStatus || "",
            deliveryStatusLabel: orderElement.dataset.orderDeliveryStatusLabel || "",
            trackingNumber: orderElement.dataset.orderTrackingNumber || ""
        }
        : null;
    let watch = readWatch();

    if (pageOrder) {
        if (watch?.code === pageOrder.code && watch.phone === pageOrder.phone
            && (watch.status !== pageOrder.status || watch.paymentStatus !== pageOrder.paymentStatus || watch.deliveryStatus !== pageOrder.deliveryStatus)) {
            const changes = [];
            if (watch.status !== pageOrder.status) changes.push(`Đơn hàng ${pageOrder.code}: ${pageOrder.statusLabel}.`);
            if (watch.paymentStatus !== pageOrder.paymentStatus) changes.push(`Trạng thái thanh toán: ${pageOrder.paymentStatusLabel}.`);
            if (watch.deliveryStatus !== pageOrder.deliveryStatus && pageOrder.deliveryStatusLabel) changes.push(`Giao hàng: ${pageOrder.deliveryStatusLabel}.`);
            showToast(changes.join(" "));
        }
        watch = pageOrder;
        saveWatch(watch);
    }

    if (!watch) return;

    function updateOrderView() {
        if (!orderElement || orderElement.dataset.orderCode !== watch.code || orderElement.dataset.orderPhone !== watch.phone)
            return;

        orderElement.dataset.orderStatus = watch.status;
        orderElement.dataset.orderStatusLabel = watch.statusLabel;
        orderElement.dataset.orderPaymentStatus = watch.paymentStatus;
        orderElement.dataset.orderPaymentStatusLabel = watch.paymentStatusLabel;
        orderElement.dataset.orderCancellationReason = watch.cancellationReason;
        orderElement.dataset.orderDeliveryStatus = watch.deliveryStatus || "";
        orderElement.dataset.orderDeliveryStatusLabel = watch.deliveryStatusLabel || "";
        orderElement.dataset.orderTrackingNumber = watch.trackingNumber || "";

        const statusDisplay = orderElement.querySelector("[data-order-status-display]");
        if (statusDisplay) {
            statusDisplay.textContent = watch.statusLabel;
            statusDisplay.className = `status status-${watch.status.toLowerCase()}`;
        }

        const paymentDisplay = orderElement.querySelector("[data-order-payment-status-display]");
        if (paymentDisplay) paymentDisplay.textContent = watch.paymentStatusLabel;

        const trackingRow = orderElement.querySelector("[data-order-tracking-row]");
        const trackingDisplay = orderElement.querySelector("[data-order-tracking-number-display]");
        if (trackingRow && trackingDisplay) {
            trackingRow.hidden = !watch.trackingNumber;
            trackingDisplay.textContent = watch.trackingNumber || "";
        }

        const deliveryDisplay = orderElement.querySelector("[data-order-delivery-status-display]");
        if (deliveryDisplay && watch.deliveryStatusLabel) {
            deliveryDisplay.textContent = watch.deliveryStatusLabel;
        }

        const timeline = orderElement.querySelector("[data-delivery-timeline]");
        if (timeline) {
            const stepOrder = ["AwaitingPickup", "PickedUp", "InTransit", "Delivered"];
            const currentIndex = stepOrder.indexOf(watch.deliveryStatus || "");
            timeline.querySelectorAll("[data-step]").forEach(el => {
                const idx = stepOrder.indexOf(el.getAttribute("data-step") || "");
                el.classList.remove("is-done", "is-active");
                if (currentIndex >= 0 && idx >= 0) {
                    if (idx < currentIndex || (idx === currentIndex && watch.deliveryStatus === "Delivered")) {
                        el.classList.add("is-done");
                    } else if (idx === currentIndex) {
                        el.classList.add("is-active");
                    }
                }
            });
        }

        const cancellationDisplay = orderElement.querySelector("[data-order-cancellation-reason]");
        if (cancellationDisplay) {
            cancellationDisplay.hidden = !watch.cancellationReason;
            cancellationDisplay.textContent = watch.cancellationReason ? `Lý do hủy: ${watch.cancellationReason}` : "";
        }
    }

    function applyUpdate(data) {
        if (!data || typeof data.status !== "string" || typeof data.paymentStatus !== "string") return;

        const nextDeliveryStatus = data.deliveryStatus || "";
        const nextDeliveryLabel = data.deliveryStatusLabel || "";
        const nextTrackingNumber = data.trackingNumber || "";

        const changes = [];
        if (watch.status !== data.status) changes.push(`Đơn hàng ${watch.code}: ${data.statusLabel || data.status}.`);
        if (watch.paymentStatus !== data.paymentStatus) changes.push(`Trạng thái thanh toán: ${data.paymentStatusLabel || data.paymentStatus}.`);
        if ((watch.deliveryStatus || "") !== nextDeliveryStatus && nextDeliveryLabel) {
            changes.push(`Giao hàng: ${nextDeliveryLabel}.`);
        }
        if (changes.length) showToast(changes.join(" "));

        watch = {
            ...watch,
            status: data.status,
            statusLabel: data.statusLabel || data.status,
            paymentStatus: data.paymentStatus,
            paymentStatusLabel: data.paymentStatusLabel || data.paymentStatus,
            cancellationReason: data.cancellationReason || "",
            deliveryStatus: nextDeliveryStatus,
            deliveryStatusLabel: nextDeliveryLabel,
            trackingNumber: nextTrackingNumber
        };
        saveWatch(watch);
        updateOrderView();
        if (typeof data.shipperLat === "number" && typeof data.shipperLng === "number") {
            window.MocDeliveryMap?.updateShipper(data.shipperLat, data.shipperLng);
        }
    }

    let requestInProgress = false;
    let pollingTimer;

    async function refreshOrderStatus() {
        if (requestInProgress || !watch) return;
        requestInProgress = true;
        try {
            const query = new URLSearchParams({ code: watch.code, phone: watch.phone });
            const response = await fetch(`/track-order/status?${query}`, {
                credentials: "same-origin",
                cache: "no-store",
                headers: { Accept: "application/json" }
            });
            if (response.status === 404) {
                sessionStorage.removeItem(storageKey);
                watch = null;
                return;
            }
            if (!response.ok) {
                console.warn(`Không thể kiểm tra trạng thái đơn hàng (HTTP ${response.status}).`);
                return;
            }

            applyUpdate(await response.json());
        } catch (error) {
            console.warn("Không thể kiểm tra trạng thái đơn hàng.", error);
        } finally {
            requestInProgress = false;
        }
    }

    function startPolling() {
        if (pollingTimer) return;
        refreshOrderStatus();
        pollingTimer = window.setInterval(refreshOrderStatus, 15000);
    }

    function stopPolling() {
        window.clearInterval(pollingTimer);
        pollingTimer = undefined;
    }

    if (!window.signalR) {
        startPolling();
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/order-status")
        .withAutomaticReconnect()
        .build();

    async function watchCurrentOrder() {
        if (!watch) return;
        const current = await connection.invoke("WatchOrder", watch.code, watch.phone);
        if (!current) {
            sessionStorage.removeItem(storageKey);
            watch = null;
            stopPolling();
            return;
        }
        applyUpdate(current);
    }

    connection.on("OrderUpdated", applyUpdate);
    connection.on("ShipperLocationUpdated", loc => {
        if (loc && typeof loc.lat === "number" && typeof loc.lng === "number") {
            window.MocDeliveryMap?.updateShipper(loc.lat, loc.lng);
        }
    });
    connection.onreconnecting(startPolling);
    connection.onreconnected(async () => {
        try {
            await watchCurrentOrder();
            stopPolling();
        } catch (error) {
            console.warn("Không thể đăng ký lại theo dõi đơn hàng.", error);
            startPolling();
        }
    });
    connection.onclose(startPolling);

    connection.start()
        .then(async () => {
            try {
                await watchCurrentOrder();
                stopPolling();
            } catch (error) {
                console.warn("Không thể kết nối theo dõi đơn hàng real-time.", error);
                startPolling();
            }
        })
        .catch(error => {
            console.warn("Không thể kết nối SignalR để theo dõi đơn hàng.", error);
            startPolling();
        });
})();
