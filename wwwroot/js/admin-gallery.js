document.addEventListener("DOMContentLoaded", function () {

    const deleteForms = document.querySelectorAll(
        ".admin-gallery-delete-form"
    );

    deleteForms.forEach(function (form) {

        form.addEventListener("submit", function (event) {

            const confirmed = window.confirm(
                "Сигурни ли сте, че искате да изтриете тази снимка?"
            );

            if (!confirmed) {
                event.preventDefault();
            }

        });

    });

    const input = document.getElementById("galleryFiles");

    const preview = document.getElementById("galleryPreview");

    const error = document.getElementById("galleryFileError");

    if (!input || !preview || !error) {
        return;
    }

    const maxFiles = Number(input.dataset.maxFiles || 10);

    const maxSize = 5 * 1024 * 1024;

    const allowedExtensions = [
        "jpg",
        "jpeg",
        "png",
        "webp"
    ];

    let selectedFiles = [];

    let previewUrls = [];

    function clearPreviewUrls() {

        previewUrls.forEach(function (url) {
            URL.revokeObjectURL(url);
        });

        previewUrls = [];

    }

    function syncFiles() {

        const transfer = new DataTransfer();

        selectedFiles.forEach(function (file) {

            transfer.items.add(file);

        });

        input.files = transfer.files;

    }

    function renderPreview() {

        clearPreviewUrls();

        preview.replaceChildren();

        selectedFiles.forEach(function (file, index) {

            const card = document.createElement("div");

            card.className = "admin-gallery-preview-card";

            const image = document.createElement("img");

            const url = URL.createObjectURL(file);

            previewUrls.push(url);

            image.src = url;

            image.alt = file.name;

            const name = document.createElement("span");

            name.className = "admin-gallery-preview-name";

            name.textContent = file.name;

            const removeButton = document.createElement("button");

            removeButton.type = "button";

            removeButton.className = "admin-gallery-preview-remove";

            removeButton.textContent = "×";

            removeButton.setAttribute(
                "aria-label",
                "Премахни " + file.name
            );

            removeButton.addEventListener("click", function () {

                selectedFiles.splice(index, 1);

                syncFiles();

                renderPreview();

                error.textContent = "";

            });

            card.appendChild(image);

            card.appendChild(name);

            card.appendChild(removeButton);

            preview.appendChild(card);

        });

    }

    input.addEventListener("change", function () {

        error.textContent = "";

        const incomingFiles = Array.from(input.files);

        const messages = [];

        if (maxFiles === 1) {
            selectedFiles = [];
        }

        incomingFiles.forEach(function (file) {

            const extension = file.name
                .split(".")
                .pop()
                .toLowerCase();

            if (!allowedExtensions.includes(extension)) {

                messages.push(
                    "Неподдържан формат: " + file.name
                );

                return;
            }

            if (file.size === 0 || file.size > maxSize) {

                messages.push(
                    "Невалиден размер: " + file.name
                );

                return;
            }

            const alreadySelected = selectedFiles.some(
                function (existing) {

                    return existing.name === file.name &&
                        existing.size === file.size &&
                        existing.lastModified === file.lastModified;

                }
            );

            if (alreadySelected) {
                return;
            }

            if (selectedFiles.length >= maxFiles) {

                messages.push(
                    "Максимален брой снимки: " + maxFiles
                );

                return;
            }

            selectedFiles.push(file);

        });

        error.textContent = [...new Set(messages)].join(" ");

        syncFiles();

        renderPreview();

    });

    window.addEventListener("pagehide", clearPreviewUrls);

    window.addEventListener("pageshow", function (event) {

        if (event.persisted) {
            renderPreview();
        }

    });

});