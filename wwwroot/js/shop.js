(() => {
    const cartApi = window.MocCart;
    if (!cartApi) return;

    const toast = document.getElementById("cart-toast");
    let toastTimer;
    document.querySelectorAll("[data-add-product]").forEach(button => {
        button.addEventListener("click", () => {
            const id = Number(button.dataset.id);
            const available = button.dataset.available === "true";
            if (!available) return;
            const cart = cartApi.read();
            let item = cart.find(x => Number(x.productId) === id);
            if (!item) {
                item = { productId: id, quantity: 0 };
                cart.push(item);
            }

            if (item.quantity >= 20) {
                if (toast) toast.textContent = "Mỗi món chỉ đặt tối đa 20 phần.";
            } else {
                item.quantity += 1;
                cartApi.write(cart);
                if (toast) toast.textContent = "Đã thêm " + button.dataset.name + " vào giỏ hàng.";
            }
            if (toast) {
                toast.hidden = false;
                clearTimeout(toastTimer);
                toastTimer = setTimeout(() => { toast.hidden = true; }, 2400);
            }
        });
    });

    let selectedCategory = "all";
    const search = document.getElementById("menu-search");
    const cards = Array.from(document.querySelectorAll("[data-product-card]"));
    const searchEmpty = document.getElementById("search-empty");

    function filterProducts() {
        const query = (search?.value || "").trim().toLocaleLowerCase("vi");
        let visible = 0;
        for (const card of cards) {
            const matchesCategory = selectedCategory === "all" || card.dataset.category === selectedCategory;
            const matchesSearch = !query || card.dataset.search.includes(query);
            card.hidden = !(matchesCategory && matchesSearch);
            if (!card.hidden) visible += 1;
        }
        if (searchEmpty) searchEmpty.hidden = visible > 0;
    }

    document.querySelectorAll("[data-category].filter-chip").forEach(button => {
        button.addEventListener("click", () => {
            selectedCategory = button.dataset.category;
            document.querySelectorAll(".filter-chip").forEach(chip => chip.classList.toggle("active", chip === button));
            filterProducts();
        });
    });
    search?.addEventListener("input", filterProducts);
})();
