document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("inquiryStatusForm");

    const statusSelect = document.getElementById("newStatus");

    const warning = document.getElementById("closeInquiryWarning");

    if (!form || !statusSelect || !warning) {
        return;
    }

    function updateWarning() {

        warning.hidden = statusSelect.value !== "Closed";

    }

    statusSelect.addEventListener("change", updateWarning);

    form.addEventListener("submit", function (event) {

        if (!statusSelect.value) {

            event.preventDefault();

            return;
        }

        if (statusSelect.value === "Closed") {

            const confirmed = window.confirm(
                "Сигурни ли сте, че искате да приключите " +
                "запитването? След това статусът няма да може " +
                "да бъде променян."
            );

            if (!confirmed) {

                event.preventDefault();

            }
        }
    });

    updateWarning();

});