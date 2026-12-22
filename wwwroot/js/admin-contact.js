document.addEventListener("DOMContentLoaded", function () {

    const deleteForms = document.querySelectorAll(
        ".admin-contact-delete-form"
    );

    deleteForms.forEach(function (form) {

        form.addEventListener("submit", function (event) {

            const confirmed = window.confirm(
                "Сигурни ли сте, че искате да изтриете това съобщение? " +
                "Действието е необратимо."
            );

            if (!confirmed) {

                event.preventDefault();

            }

        });

    });

});