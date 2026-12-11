(() => {
    document.querySelectorAll(".product-art img").forEach(image => {
        const showUnavailable = () => {
            image.hidden = true;
            const message = image.parentElement.querySelector(".broken-image-label");
            if (message) message.hidden = false;
        };
        image.addEventListener("error", showUnavailable, { once: true });
        if (image.complete && image.naturalWidth === 0) showUnavailable();
    });

    const urlInput = document.getElementById("ImageUrl");
    const fileInput = document.getElementById("ImageFile");
    const fileName = document.getElementById("image-file-name");
    const image = document.getElementById("image-preview-img");
    const message = document.getElementById("image-preview-message");
    if (!urlInput || !image || !message) return;

    let objectUrl;
    const showMessage = text => {
        image.hidden = true;
        message.textContent = text;
        message.hidden = false;
    };

    function previewUrl(value) {
        const url = value.trim();
        if (!url) {
            image.removeAttribute("src");
            showMessage("Chọn ảnh hoặc dán đường dẫn để xem trước");
            return;
        }
        if (url.startsWith("/uploads/") || url.startsWith("/images/")) {
            message.hidden = true;
            image.hidden = false;
            image.src = url;
            return;
        }
        try {
            const parsed = new URL(url);
            if (parsed.protocol !== "https:" && parsed.protocol !== "http:") throw new Error();
        } catch {
            showMessage("Đường dẫn ảnh cần bắt đầu bằng http:// hoặc https://");
            return;
        }
        message.hidden = true;
        image.hidden = false;
        image.src = url;
    }

    urlInput.addEventListener("input", () => {
        if (fileInput) fileInput.value = "";
        if (fileName) fileName.textContent = "Chưa chọn ảnh";
        previewUrl(urlInput.value);
    });
    fileInput?.addEventListener("change", () => {
        const file = fileInput.files?.[0];
        if (!file) {
            if (fileName) fileName.textContent = "Chưa chọn ảnh";
            return;
        }
        if (fileName) fileName.textContent = file.name;
        if (objectUrl) URL.revokeObjectURL(objectUrl);
        objectUrl = URL.createObjectURL(file);
        message.hidden = true;
        image.hidden = false;
        image.src = objectUrl;
    });
    image.addEventListener("error", () => showMessage("Không tải được ảnh. Hãy kiểm tra ảnh hoặc đường dẫn."));
})();
