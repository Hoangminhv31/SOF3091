(() => {
    const cartApi = window.MocCart;
    const list = document.getElementById('cart-items');
    if (!cartApi || !list) return;
    const catalog = new Map([...document.querySelectorAll('[data-catalog-item]')].map(el => [Number(el.dataset.id), {
        id: Number(el.dataset.id), name: el.dataset.name, price: Number(el.dataset.price), available: el.dataset.available === 'true'
    }]));
    const countEl = document.getElementById('cart-page-count');
    const totalEl = document.getElementById('cart-total');
    const emptyEl = document.getElementById('cart-empty');
    const submit = document.getElementById('checkout-button');
    const json = document.getElementById('cart-json');
    const form = document.getElementById('cart-order-form');
    const fulfillmentSelect = document.getElementById('FulfillmentType');
    const addressGroup = document.getElementById('delivery-address-group');
    const citySelect = document.getElementById('City');
    const cityWarning = document.getElementById('city-unavailable-warning');
    const addressInput = document.getElementById('DeliveryAddress');
    const tableGroup = document.getElementById('table-number-group');
    const tableInput = document.getElementById('TableNumber');
    const detectLocationBtn = document.getElementById('btn-detect-location');
    const money = new Intl.NumberFormat('vi-VN', { maximumFractionDigits: 0 });
    const supportedCities = new Set(['TP.HCM', 'TP. Hồ Chí Minh', 'Đồng Nai', 'Bình Dương']);

    function syncCityWarning() {
        if (!citySelect || !cityWarning) return true;
        const val = citySelect.value.trim();
        const unsupported = fulfillmentSelect?.value === 'Delivery' && val.length > 0 && !supportedCities.has(val);
        cityWarning.hidden = !unsupported;
        return !unsupported;
    }

    function syncFulfillmentFields() {
        if (!fulfillmentSelect) return;
        const mode = fulfillmentSelect.value;
        if (addressGroup && addressInput) {
            const isDelivery = mode === 'Delivery';
            addressGroup.hidden = !isDelivery;
            addressInput.required = isDelivery;
            if (citySelect) {
                citySelect.required = isDelivery;
                if (!isDelivery) citySelect.setCustomValidity('');
            }
            if (!isDelivery) addressInput.setCustomValidity('');
        }
        if (tableGroup && tableInput) {
            const isDineIn = mode === 'DineIn';
            tableGroup.hidden = !isDineIn;
            tableInput.required = isDineIn;
            if (!isDineIn) tableInput.setCustomValidity('');
        }
        syncCityWarning();
    }
    fulfillmentSelect?.addEventListener('change', syncFulfillmentFields);
    citySelect?.addEventListener('change', () => {
        citySelect.setCustomValidity('');
        syncCityWarning();
    });
    addressInput?.addEventListener('input', () => addressInput.setCustomValidity(''));
    detectLocationBtn?.addEventListener('click', () => {
        if (!navigator.geolocation || !addressInput) {
            alert('Trình duyệt không hỗ trợ định vị GPS.');
            return;
        }
        detectLocationBtn.disabled = true;
        detectLocationBtn.textContent = 'Đang định vị...';
        navigator.geolocation.getCurrentPosition(
            async pos => {
                const { latitude, longitude } = pos.coords;
                try {
                    const res = await fetch(`https://nominatim.openstreetmap.org/reverse?format=jsonv2&lat=${latitude}&lon=${longitude}&accept-language=vi`);
                    if (res.ok) {
                        const data = await res.json();
                        if (data.display_name) {
                            addressInput.value = data.display_name;
                            addressInput.setCustomValidity('');
                            return;
                        }
                    }
                } catch { /* fallback to coordinates */ }
                addressInput.value = `${latitude.toFixed(6)}, ${longitude.toFixed(6)}`;
                addressInput.setCustomValidity('');
            },
            () => alert('Không thể lấy vị trí. Vui lòng bật quyền vị trí hoặc nhập địa chỉ thủ công.'),
            { enableHighAccuracy: true, timeout: 10000 }
        );
        window.setTimeout(() => {
            detectLocationBtn.disabled = false;
            detectLocationBtn.textContent = '📍 Lấy vị trí hiện tại';
        }, 2500);
    });
    syncFulfillmentFields();

    function button(label, cls, click, disabled = false) {
        const el = document.createElement('button'); el.type = 'button'; el.className = cls; el.textContent = label; el.disabled = disabled; el.addEventListener('click', click); return el;
    }
    function remove(id) { cartApi.write(cartApi.read().filter(x => Number(x.productId) !== id)); render(); }
    function render() {
        const cart = cartApi.read(); list.replaceChildren(); let count = 0, sum = 0, invalid = false;
        for (const item of cart) {
            const id = Number(item.productId), product = catalog.get(id), row = document.createElement('li'); row.className = 'cart-page-item';
            if (!product || !product.available) {
                invalid = true; const message = document.createElement('strong'); message.className = 'cart-stale-message'; message.textContent = 'Món này hiện đang tạm hết. Hãy xóa khỏi giỏ.';
                row.append(message, button('Xóa', 'cart-remove-button', () => remove(id))); list.append(row); continue;
            }
            item.quantity = Math.min(Number(item.quantity) || 1, 20); count += item.quantity; sum += product.price * item.quantity;
            const thumb = document.createElement('div'); thumb.className = 'cart-item-thumb'; thumb.textContent = '☕';
            const info = document.createElement('div'); info.className = 'cart-item-details'; const name = document.createElement('strong'); name.textContent = product.name;
            const price = document.createElement('span'); price.textContent = `${money.format(product.price)} ₫ / món`; info.append(name, price);
            const controls = document.createElement('div'); controls.className = 'cart-page-controls';
            controls.append(button('−', 'quantity-button', () => change(id, -1)), document.createTextNode(String(item.quantity)), button('+', 'quantity-button', () => change(id, 1), item.quantity >= 20), button('Xóa', 'cart-remove-button', () => remove(id)));
            const line = document.createElement('strong'); line.className = 'cart-line-total'; line.textContent = `${money.format(product.price * item.quantity)} ₫`;
            row.append(thumb, info, controls, line); list.append(row);
        }
        cartApi.write(cart); countEl.textContent = String(count); totalEl.textContent = `${money.format(sum)} ₫`; emptyEl.hidden = cart.length > 0;
        submit.disabled = count === 0 || invalid;
        json.value = JSON.stringify(cart.map(x => ({ ProductId: Number(x.productId), Quantity: Number(x.quantity) })));
    }
    function change(id, delta) {
        const cart = cartApi.read(), item = cart.find(x => Number(x.productId) === id), product = catalog.get(id); if (!item || !product) return;
        item.quantity += delta;
        if (item.quantity <= 0) cartApi.write(cart.filter(x => x !== item));
        else { item.quantity = Math.min(item.quantity, 20); cartApi.write(cart); }
        render();
    }
    form?.addEventListener('submit', e => {
        render();
        if (fulfillmentSelect?.value === 'Delivery') {
            if (citySelect && !syncCityWarning()) {
                citySelect.setCustomValidity('Khu vực này hiện chưa hỗ trợ giao hàng.');
                citySelect.reportValidity();
                e.preventDefault();
                return;
            }
            if (addressInput) {
                const addr = addressInput.value.trim();
                if (addr.length < 8) {
                    addressInput.setCustomValidity('Vui lòng nhập đầy đủ địa chỉ giao hàng (tối thiểu 8 ký tự).');
                    addressInput.reportValidity();
                    e.preventDefault();
                    return;
                }
                addressInput.value = addr;
            }
        }
        if (submit.disabled) e.preventDefault();
    });
    render();
})();
