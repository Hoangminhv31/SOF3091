(() => {
    const host = document.getElementById('pos-lines');
    const form = document.getElementById('sales-form');
    if (!host || !form) return;
    const products = JSON.parse(host.dataset.products || '[]');
    const initial = JSON.parse(host.dataset.initial || '[]');
    const hidden = document.getElementById('LinesJson');
    const total = document.getElementById('pos-total');
    const formatter = new Intl.NumberFormat('vi-VN');

    function addLine(id = '', quantity = 1) {
        const row = document.createElement('div');
        row.className = 'pos-line';
        const select = document.createElement('select');
        select.className = 'form-control pos-product';
        select.required = true;
        select.innerHTML = '<option value="">Chọn đồ uống</option>';
        for (const product of products) {
            const option = document.createElement('option');
            option.value = product.id;
            option.textContent = `${product.name} · ${formatter.format(product.price)} ₫`;
            option.dataset.price = product.price;
            select.append(option);
        }
        select.value = id;
        const qty = document.createElement('input');
        qty.type = 'number'; qty.className = 'form-control pos-quantity'; qty.min = '1'; qty.max = '100'; qty.value = quantity; qty.required = true;
        const remove = document.createElement('button');
        remove.type = 'button'; remove.className = 'small-action danger-action'; remove.textContent = 'Xóa';
        remove.addEventListener('click', () => { row.remove(); update(); });
        select.addEventListener('change', update); qty.addEventListener('input', update);
        row.append(select, qty, remove); host.append(row); update();
    }

    function update() {
        const lines = [...host.querySelectorAll('.pos-line')].map(row => ({
            ProductId: Number(row.querySelector('.pos-product').value),
            Quantity: Number(row.querySelector('.pos-quantity').value)
        })).filter(line => line.ProductId > 0 && line.Quantity > 0);
        hidden.value = JSON.stringify(lines);
        const sum = lines.reduce((acc, line) => {
            const p = products.find(x => x.id === line.ProductId);
            return acc + (p ? p.price * line.Quantity : 0);
        }, 0);
        total.textContent = `${formatter.format(sum)} ₫`;
    }

    document.getElementById('add-line')?.addEventListener('click', () => addLine());
    for (const line of initial) addLine(line.ProductId, line.Quantity);
    if (!initial.length) addLine();
    form.addEventListener('submit', event => {
        update();
        if (!JSON.parse(hidden.value || '[]').length) {
            event.preventDefault();
            alert('Vui lòng chọn ít nhất một món.');
        }
    });
})();
