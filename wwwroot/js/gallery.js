document.addEventListener("DOMContentLoaded", function () {

    const filters = document.querySelectorAll(".gallery-filter");

    const cards = Array.from(
        document.querySelectorAll(".gallery-card")
    );

    const lightbox = document.getElementById("galleryLightbox");

    const lightboxImage = document.getElementById(
        "galleryLightboxImage"
    );

    const lightboxTitle = document.getElementById(
        "galleryLightboxTitle"
    );

    const lightboxDescription = document.getElementById(
        "galleryLightboxDescription"
    );

    const lightboxCategory = document.getElementById(
        "galleryLightboxCategory"
    );

    const lightboxCounter = document.getElementById(
        "galleryLightboxCounter"
    );

    const closeButton = document.getElementById("galleryClose");

    const previousButton = document.getElementById(
        "galleryPrevious"
    );

    const nextButton = document.getElementById("galleryNext");

    let visibleImages = [];

    let currentIndex = 0;

    let lastFocusedElement = null;


    // GET VISIBLE IMAGES

    function updateVisibleImages() {

        visibleImages = cards
            .filter(card => !card.hidden)
            .map(card => card.querySelector(
                ".gallery-image-button"
            ));
    }


    // FILTER GALLERY

    filters.forEach(filter => {

        filter.addEventListener("click", function () {

            const selectedCategory = this.dataset.filter;

            filters.forEach(button => {

                button.classList.remove("active");

                button.setAttribute("aria-pressed", "false");

            });

            this.classList.add("active");

            this.setAttribute("aria-pressed", "true");

            cards.forEach(card => {

                const matches =
                    selectedCategory === "all" ||
                    card.dataset.category === selectedCategory;

                card.hidden = !matches;

                if (matches) {

                    card.classList.remove("gallery-animate");

                    void card.offsetWidth;

                    card.classList.add("gallery-animate");
                }

            });

            updateVisibleImages();

        });

    });


    // SHOW CURRENT IMAGE

    function showImage() {

        const image = visibleImages[currentIndex];

        if (!image) {
            return;
        }

        lightboxImage.src = image.dataset.image;

        lightboxImage.alt = image.dataset.title;

        lightboxTitle.textContent = image.dataset.title;

        lightboxDescription.textContent =
            image.dataset.description || "";

        lightboxCategory.textContent =
            image.dataset.category;

        lightboxCounter.textContent =
            `${currentIndex + 1} / ${visibleImages.length}`;

        previousButton.hidden = visibleImages.length <= 1;

        nextButton.hidden = visibleImages.length <= 1;
    }


    // OPEN LIGHTBOX

    function openLightbox(button) {

        updateVisibleImages();

        currentIndex = visibleImages.indexOf(button);

        if (currentIndex === -1) {
            return;
        }

        lastFocusedElement = button;

        showImage();

        lightbox.showModal();

        document.body.classList.add("gallery-lightbox-open");

        closeButton.focus();
    }


    // CLOSE LIGHTBOX

    function closeLightbox() {

        lightbox.close();
    }

    lightbox.addEventListener("close", function () {

        document.body.classList.remove("gallery-lightbox-open");

        if (lastFocusedElement) {

            lastFocusedElement.focus();
        }

    });


    // NEXT IMAGE

    function nextImage() {

        if (visibleImages.length === 0) {
            return;
        }

        currentIndex =
            (currentIndex + 1) % visibleImages.length;

        showImage();
    }


    // PREVIOUS IMAGE

    function previousImage() {

        if (visibleImages.length === 0) {
            return;
        }

        currentIndex =
            (currentIndex - 1 + visibleImages.length)
            % visibleImages.length;

        showImage();
    }


    // IMAGE CLICK

    cards.forEach(card => {

        const button = card.querySelector(
            ".gallery-image-button"
        );

        button.addEventListener("click", function () {

            openLightbox(this);

        });

    });


    // BUTTON EVENTS

    closeButton.addEventListener("click", closeLightbox);

    nextButton.addEventListener("click", nextImage);

    previousButton.addEventListener("click", previousImage);


    // CLOSE ON BACKDROP CLICK

    lightbox.addEventListener("click", function (event) {

        if (event.target === lightbox) {

            closeLightbox();
        }

    });


    // KEYBOARD NAVIGATION

    document.addEventListener("keydown", function (event) {

        if (!lightbox.open) {
            return;
        }

        if (event.key === "ArrowRight") {

            event.preventDefault();

            nextImage();
        }

        if (event.key === "ArrowLeft") {

            event.preventDefault();

            previousImage();
        }

    });

    updateVisibleImages();

});