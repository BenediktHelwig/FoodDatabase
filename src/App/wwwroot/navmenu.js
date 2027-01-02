// Schliesst das mobile Off-Canvas-Menue beim Klick auf einen Menuelink.
// data-bs-dismiss ginge nicht: Bootstrap bricht damit den Klick ab und Blazor navigiert nicht.
// Der Listener haengt an document, damit er ein Neurendern durch Blazor uebersteht.
document.addEventListener('click', (event) => {
    if (!event.target.closest('#navbarOffcanvas a.nav-link')) {
        return;
    }

    // getInstance statt getOrCreateInstance: Auf dem Desktop wurde das Menue nie geoeffnet.
    const panel = document.getElementById('navbarOffcanvas');
    bootstrap.Offcanvas.getInstance(panel)?.hide();
});
