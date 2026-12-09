document.addEventListener("DOMContentLoaded", function () {

    const input = document.getElementById("NewImages");
    const preview = document.getElementById("imagePreview");
    const previewSection = document.getElementById("imagePreviewSection");
    const previewCount = document.getElementById("imagePreviewCount");
    const error = document.getElementById("imageUploadError");
    const form = document.getElementById("productForm");

    if (!input || !preview || !previewSection || !error) {
        return;
    }

    const maxImages = 10;
    const maxSize = 5 * 1024 * 1024;

    const existingCount =
        Number(input.dataset.existingCount || 0);

    const allowedExtensions = [
        "jpg",
        "jpeg",
        "png",
        "webp"
    ];

    let selectedFiles = [];
    let previewUrls = [];

    function showError(message) {

        error.textContent = message;
        error.hidden = false;

    }

    function clearError() {

        error.textContent = "";
        error.hidden = true;

    }

    function syncInputFiles() {

        const transfer = new DataTransfer();

        selectedFiles.forEach(function (file) {

            transfer.items.add(file);

        });

        input.files = transfer.files;

    }

    function renderPreview() {

        previewUrls.forEach(function (url) {

            URL.revokeObjectURL(url);

        });

        previewUrls = [];

        preview.replaceChildren();

        previewSection.hidden = selectedFiles.length === 0;

        if (previewCount) {

            previewCount.textContent =
                `${selectedFiles.length} снимки`;

        }

        selectedFiles.forEach(function (file, index) {

            const url = URL.createObjectURL(file);

            previewUrls.push(url);

            const card = document.createElement("div");

            card.className = "admin-preview-card";

            const image = document.createElement("img");

            image.src = url;
            image.alt = file.name;

            const removeButton = document.createElement("button");

            removeButton.type = "button";
            removeButton.className = "admin-preview-remove";
            removeButton.title = "Премахни снимката";

            removeButton.setAttribute(
                "aria-label",
                "Премахни " + file.name
            );

            removeButton.innerHTML =
                '<i class="bi bi-x-lg"></i>';

            removeButton.addEventListener("click", function () {

                selectedFiles.splice(index, 1);

                syncInputFiles();

                clearError();

                renderPreview();

            });

            const fileName = document.createElement("small");

            fileName.textContent = file.name;
            fileName.title = file.name;

            card.appendChild(image);
            card.appendChild(removeButton);
            card.appendChild(fileName);

            preview.appendChild(card);

        });

    }

    input.addEventListener("change", function () {

        clearError();

        const newFiles = Array.from(input.files);

        const messages = [];

        newFiles.forEach(function (file) {

            const extension = file.name
                .split(".")
                .pop()
                .toLowerCase();

            if (!allowedExtensions.includes(extension)) {

                messages.push(
                    `${file.name}: неподдържан формат.`
                );

                return;

            }

            if (file.size === 0 || file.size > maxSize) {

                messages.push(
                    `${file.name}: размерът трябва да бъде до 5 MB.`
                );

                return;

            }

            const alreadySelected = selectedFiles.some(
                function (selected) {

                    return selected.name === file.name &&
                        selected.size === file.size &&
                        selected.lastModified === file.lastModified;

                }
            );

            if (alreadySelected) {
                return;
            }

            if (existingCount + selectedFiles.length >= maxImages) {

                messages.push(
                    "Можете да имате максимум 10 снимки."
                );

                return;

            }

            selectedFiles.push(file);

        });

        syncInputFiles();

        renderPreview();

        if (messages.length > 0) {

            showError(
                [...new Set(messages)].join(" ")
            );

        }

    });

    if (form) {

        form.addEventListener("submit", function (event) {

            if (existingCount + selectedFiles.length > maxImages) {

                event.preventDefault();

                showError(
                    "Можете да имате максимум 10 снимки."
                );

                return;

            }

            syncInputFiles();

        });

    }

    document.querySelectorAll(
        'form[action*="SetMainImage"]'
    ).forEach(function (imageForm) {

        imageForm.addEventListener("submit", function (event) {

            if (!confirm(
                "Промяната на основната снимка ще презареди страницата. Незапазените промени ще бъдат загубени. Продължавате ли?"
            )) {

                event.preventDefault();

            }

        });

    });

});