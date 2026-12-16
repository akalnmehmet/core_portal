// Eksik veya yüklenemeyen görsel/afiş kapsayıcılarını gizleyerek sayfa düzeninin bozulmasını önler.
document.addEventListener("DOMContentLoaded", () => {
    document.querySelectorAll("img[data-portal-media]").forEach((img) => {
        const hideBrokenContainer = () => {
            const container = img.closest(".media-banner, .media-banner-detail, .media-poster-thumb");
            if (container) {
                container.classList.add("d-none");
            } else {
                img.classList.add("d-none");
            }
        };

        if (img.complete && img.naturalWidth === 0) {
            hideBrokenContainer();
        } else {
            img.addEventListener("error", hideBrokenContainer, { once: true });
        }
    });
});
