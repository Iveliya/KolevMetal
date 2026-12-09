document.addEventListener("DOMContentLoaded", function () {

    const galleries =
        document.querySelectorAll(".km-product-gallery");

    const lightbox =
        document.getElementById("kmProductLightbox");

    const lightboxImage =
        document.getElementById("kmLightboxImage");

    const lightboxCounter =
        document.getElementById("kmLightboxCounter");

    if (!lightbox || !lightboxImage || !lightboxCounter) {
        return;
    }

    const lightboxPrev =
        lightbox.querySelector(".km-lightbox-prev");

    const lightboxNext =
        lightbox.querySelector(".km-lightbox-next");

    const lightboxClose =
        lightbox.querySelector(".km-lightbox-close");

    let activeGallery = null;
    let previousFocus = null;
    let previousOverflow = "";


    // ========================================
    // PRODUCT GALLERIES
    // ========================================

    galleries.forEach(function (gallery) {

        const slides =
            Array.from(
                gallery.querySelectorAll(".km-product-slide")
            );

        if (slides.length === 0) {
            return;
        }

        const dots =
            gallery.querySelectorAll(".km-gallery-dot");

        const counter =
            gallery.querySelector(".km-gallery-current");

        const prev =
            gallery.querySelector(".km-gallery-prev");

        const next =
            gallery.querySelector(".km-gallery-next");

        const expand =
            gallery.querySelector(".km-gallery-expand");

        let currentIndex = 0;

        let touchStartX = 0;
        let touchStartY = 0;
        let lastSwipe = 0;


        function showImage(index) {

            currentIndex =
                (index + slides.length) % slides.length;

            slides.forEach(function (slide, i) {

                slide.classList.toggle(
                    "active",
                    i === currentIndex
                );

            });

            dots.forEach(function (dot, i) {

                dot.classList.toggle(
                    "active",
                    i === currentIndex
                );

                dot.setAttribute(
                    "aria-pressed",
                    String(i === currentIndex)
                );

            });

            if (counter) {
                counter.textContent = currentIndex + 1;
            }
        }


        const galleryState = {

            slides: slides,

            getIndex: function () {
                return currentIndex;
            },

            showImage: showImage
        };


        // Previous image

        prev?.addEventListener("click", function () {

            showImage(currentIndex - 1);

        });


        // Next image

        next?.addEventListener("click", function () {

            showImage(currentIndex + 1);

        });


        // Navigation dots

        dots.forEach(function (dot) {

            dot.addEventListener("click", function () {

                showImage(Number(dot.dataset.index));

            });

        });


        // Open fullscreen

        expand?.addEventListener("click", function () {

            openLightbox(galleryState);

        });

        slides.forEach(function (slide) {

            slide.addEventListener("click", function () {

                if (Date.now() - lastSwipe > 350) {
                    openLightbox(galleryState);
                }

            });

        });


        // Mobile swipe

        gallery.addEventListener("touchstart", function (event) {

            touchStartX = event.changedTouches[0].clientX;
            touchStartY = event.changedTouches[0].clientY;

        }, { passive: true });


        gallery.addEventListener("touchend", function (event) {

            const differenceX =
                touchStartX - event.changedTouches[0].clientX;

            const differenceY =
                touchStartY - event.changedTouches[0].clientY;

            if (Math.abs(differenceX) > 50 &&
                Math.abs(differenceX) > Math.abs(differenceY)) {

                lastSwipe = Date.now();

                if (slides.length > 1) {

                    showImage(
                        currentIndex + (differenceX > 0 ? 1 : -1)
                    );
                }
            }

        }, { passive: true });

        showImage(0);

    });


    // ========================================
    // FULLSCREEN LIGHTBOX
    // ========================================

    function openLightbox(galleryState) {

        activeGallery = galleryState;

        previousFocus = document.activeElement;
        previousOverflow = document.body.style.overflow;

        lightbox.hidden = false;

        document.body.style.overflow = "hidden";

        updateLightbox();

        lightboxClose.focus();
    }


    function updateLightbox() {

        if (!activeGallery) {
            return;
        }

        const index = activeGallery.getIndex();

        const slide = activeGallery.slides[index];

        lightboxImage.src = slide.src;

        lightboxImage.alt = slide.alt;

        lightboxCounter.textContent =
            (index + 1) + " / " + activeGallery.slides.length;

        const hasMultipleImages =
            activeGallery.slides.length > 1;

        lightboxPrev.hidden = !hasMultipleImages;

        lightboxNext.hidden = !hasMultipleImages;
    }


    function changeLightboxImage(direction) {

        if (!activeGallery) {
            return;
        }

        activeGallery.showImage(
            activeGallery.getIndex() + direction
        );

        updateLightbox();
    }


    function closeLightbox() {

        lightbox.hidden = true;

        document.body.style.overflow = previousOverflow;

        activeGallery = null;

        previousFocus?.focus();
    }


    lightboxClose.addEventListener("click", closeLightbox);


    lightboxPrev.addEventListener("click", function () {

        changeLightboxImage(-1);

    });


    lightboxNext.addEventListener("click", function () {

        changeLightboxImage(1);

    });


    lightbox.addEventListener("click", function (event) {

        if (event.target === lightbox) {

            closeLightbox();

        }

    });


    // Keyboard navigation

    document.addEventListener("keydown", function (event) {

        if (lightbox.hidden) {
            return;
        }

        if (event.key === "Escape") {

            closeLightbox();

        }

        if (event.key === "ArrowLeft") {

            event.preventDefault();

            changeLightboxImage(-1);

        }

        if (event.key === "ArrowRight") {

            event.preventDefault();

            changeLightboxImage(1);

        }

        if (event.key === "Tab") {

            const buttons = Array.from(
                lightbox.querySelectorAll("button:not([hidden])")
            );

            const first = buttons[0];
            const last = buttons[buttons.length - 1];

            if (event.shiftKey &&
                document.activeElement === first) {

                event.preventDefault();
                last.focus();

            } else if (!event.shiftKey &&
                document.activeElement === last) {

                event.preventDefault();
                first.focus();

            }
        }

    });


    // Fullscreen mobile swipe

    let lightboxTouchX = 0;
    let lightboxTouchY = 0;

    lightbox.addEventListener("touchstart", function (event) {

        lightboxTouchX = event.changedTouches[0].clientX;
        lightboxTouchY = event.changedTouches[0].clientY;

    }, { passive: true });


    lightbox.addEventListener("touchend", function (event) {

        const differenceX =
            lightboxTouchX - event.changedTouches[0].clientX;

        const differenceY =
            lightboxTouchY - event.changedTouches[0].clientY;

        if (Math.abs(differenceX) > 50 &&
            Math.abs(differenceX) > Math.abs(differenceY)) {

            changeLightboxImage(differenceX > 0 ? 1 : -1);

        }

    }, { passive: true });

});