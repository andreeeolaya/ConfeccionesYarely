
// ==========================================================
// CONFECCIONES YARELY
// Interacciones visuales del menú lateral
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {

    const app = document.getElementById("yApp");
    const sidebar = document.getElementById("ySidebar");
    const menuButton = document.getElementById("yMenuButton");
    const overlay = document.getElementById("yOverlay");

    if (!app || !sidebar || !menuButton || !overlay) {
        return;
    }

    const mobileQuery = window.matchMedia("(max-width: 991.98px)");

    const isMobile = function () {
        return mobileQuery.matches;
    };

    // Recuperar preferencia del menú en escritorio.

    if (!isMobile()) {
        try {
            if (localStorage.getItem("yarely-sidebar-collapsed") === "true") {
                app.classList.add("sidebar-collapsed");
            }
        } catch {
            // El menú sigue funcionando sin almacenamiento local.
        }
    }

    // Actualizar atributos de accesibilidad.

    function updateMenuState() {

        const expanded = isMobile()
            ? app.classList.contains("sidebar-open")
            : !app.classList.contains("sidebar-collapsed");

        menuButton.setAttribute(
            "aria-expanded",
            String(expanded)
        );

        sidebar.inert = !expanded;
    }

    // Abrir o cerrar menú.

    menuButton.addEventListener("click", function () {

        if (isMobile()) {

            app.classList.toggle("sidebar-open");

        } else {

            app.classList.toggle("sidebar-collapsed");

            try {
                localStorage.setItem(
                    "yarely-sidebar-collapsed",
                    String(app.classList.contains("sidebar-collapsed"))
                );
            } catch {
                // No se requiere almacenamiento para navegar.
            }

        }

        updateMenuState();

        if (isMobile() && app.classList.contains("sidebar-open")) {
            sidebar.querySelector("a")?.focus();
        }

    });

    // Cerrar menú móvil.

    function closeMobileMenu(restoreFocus = false) {

        const wasOpen = app.classList.contains("sidebar-open");

        app.classList.remove("sidebar-open");

        updateMenuState();

        if (restoreFocus && wasOpen) {
            menuButton.focus();
        }

    }

    overlay.addEventListener("click", function () {
        closeMobileMenu(true);
    });

    // Cerrar mediante Escape.

    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape" && isMobile()) {
            closeMobileMenu(true);
        }

    });

    // Cerrar menú móvil al seleccionar una ruta.

    sidebar.querySelectorAll("a[href]").forEach(function (link) {

        link.addEventListener("click", function () {

            if (isMobile()) {
                closeMobileMenu();
            }

        });

    });

    // Adaptar menú al cambiar el tamaño de pantalla.

    mobileQuery.addEventListener("change", function () {

        app.classList.remove("sidebar-open");

        updateMenuState();

    });

    // Identificar visualmente la página activa.

    sidebar.querySelectorAll("a.is-active").forEach(function (link) {

        link.setAttribute("aria-current", "page");

    });

    updateMenuState();

});


// ==========================================================
// CONFECCIONES YARELY
// Visibilidad de contraseña en el inicio de sesión
// ==========================================================

document.addEventListener("DOMContentLoaded", function () {

    const passwordInput =
        document.getElementById("Password");

    const passwordToggle =
        document.getElementById("yPasswordToggle");

    const eyeOpen =
        document.getElementById("yEyeOpen");

    const eyeClosed =
        document.getElementById("yEyeClosed");

    if (!passwordInput || !passwordToggle ||
        !eyeOpen || !eyeClosed) {

        return;
    }

    passwordToggle.addEventListener("click", function () {

        const mostrar =
            passwordInput.type === "password";

        passwordInput.type =
            mostrar ? "text" : "password";

        eyeOpen.hidden = mostrar;

        eyeClosed.hidden = !mostrar;

        passwordToggle.setAttribute(
            "aria-label",
            mostrar
                ? "Ocultar contraseña"
                : "Mostrar contraseña"
        );

        passwordToggle.setAttribute(
            "aria-pressed",
            String(mostrar)
        );

    });

});