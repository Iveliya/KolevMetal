document.addEventListener("DOMContentLoaded", function () {

    const input = document.getElementById("inquiryFiles");

    const container = document.getElementById("selectedFiles");

    if (!input || !container) {
        return;
    }

    const maxFiles = 5;

    const maxSize = 20 * 1024 * 1024;

    const allowedExtensions = [
        ".pdf",
        ".dxf",
        ".dwg",
        ".jpg",
        ".jpeg",
        ".png"
    ];

    let selectedFiles = [];

    function updateInput() {

        const dataTransfer = new DataTransfer();

        selectedFiles.forEach(file => {
            dataTransfer.items.add(file);
        });

        input.files = dataTransfer.files;
    }

    function renderFiles() {

        container.replaceChildren();

        selectedFiles.forEach((file, index) => {

            const row = document.createElement("div");

            row.className = "inquiry-selected-file";

            const info = document.createElement("div");

            const name = document.createElement("strong");

            name.textContent = file.name;

            const size = document.createElement("span");

            size.textContent =
                file.size >= 1024 * 1024
                    ? (file.size / (1024 * 1024)).toFixed(2) + " MB"
                    : (file.size / 1024).toFixed(1) + " KB";

            info.append(name, size);

            const remove = document.createElement("button");

            remove.type = "button";

            remove.className = "inquiry-remove-file";

            remove.textContent = "Премахни ×";

            remove.addEventListener("click", function () {

                selectedFiles.splice(index, 1);

                updateInput();

                renderFiles();
            });

            row.append(info, remove);

            container.appendChild(row);
        });
    }

    input.addEventListener("change", function () {

        const newFiles = Array.from(input.files);

        const errors = [];

        for (const file of newFiles) {

            const extension = file.name
                .substring(file.name.lastIndexOf("."))
                .toLowerCase();

            if (!allowedExtensions.includes(extension)) {

                errors.push(
                    file.name + ": неподдържан формат."
                );

                continue;
            }

            if (file.size === 0 || file.size > maxSize) {

                errors.push(
                    file.name + ": невалиден размер."
                );

                continue;
            }

            const alreadyExists = selectedFiles.some(f =>
                f.name === file.name &&
                f.size === file.size &&
                f.lastModified === file.lastModified
            );

            if (alreadyExists) {
                continue;
            }

            if (selectedFiles.length >= maxFiles) {

                errors.push("Можете да прикачите максимум 5 файла.");

                break;
            }

            selectedFiles.push(file);
        }

        updateInput();

        renderFiles();

        if (errors.length > 0) {

            alert(errors.join("\n"));
        }
    });
});