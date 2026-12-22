document.addEventListener("DOMContentLoaded", function () {

    const forms = document.querySelectorAll(
        ".admin-user-confirm-form"
    );

    forms.forEach(function (form) {

        form.addEventListener("submit", function (event) {

            const message = form.dataset.confirm;

            if (!window.confirm(message)) {

                event.preventDefault();

            }

        });

    });

});