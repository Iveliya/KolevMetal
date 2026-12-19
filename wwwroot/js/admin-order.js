document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("orderStatusForm");

    const statusSelect = document.getElementById("newStatus");

    const warning = document.getElementById("cancelOrderWarning");

    if (!form || !statusSelect || !warning) {
        return;
    }

    function updateWarning() {

        warning.hidden =
            statusSelect.value !== "Cancelled";
    }

    statusSelect.addEventListener("change", updateWarning);

    updateWarning();

    form.addEventListener("submit", function (event) {

        if (!statusSelect.value) {

            event.preventDefault();

            return;
        }

        if (statusSelect.value === "Cancelled") {

            const confirmed = window.confirm(
                "Сигурни ли сте, че искате да анулирате поръчката? " +
                "Наличностите ще бъдат възстановени, " +
                "а действието е необратимо."
            );

            if (!confirmed) {

                event.preventDefault();
            }
        }
    });
});