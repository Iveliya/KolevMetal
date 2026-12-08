document.addEventListener("DOMContentLoaded", function () {

    const toggle = document.getElementById("adminMenuToggle");

    const sidebar = document.getElementById("adminSidebar");

    if (!toggle || !sidebar) {
        return;
    }

    function closeSidebar() {

        sidebar.classList.remove("open");

        toggle.setAttribute("aria-expanded", "false");
    }

    toggle.addEventListener("click", function () {

        const isOpen = sidebar.classList.toggle("open");

        toggle.setAttribute("aria-expanded", String(isOpen));
    });

    document.addEventListener("click", function (event) {

        if (window.innerWidth <= 900 &&
            sidebar.classList.contains("open") &&
            !sidebar.contains(event.target) &&
            !toggle.contains(event.target)) {

            closeSidebar();
        }
    });

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {

            closeSidebar();
        }
    });
});