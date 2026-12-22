document.addEventListener("DOMContentLoaded", function () {

    const forms = document.querySelectorAll(
        ".admin-review-delete-form"
    );

    forms.forEach(function (form) {

        form.addEventListener("submit", function (event) {

            if (!window.confirm(
                "Сигурни ли сте, че искате да изтриете този отзив?"
            )) {

                event.preventDefault();

            }

        });

    });

});