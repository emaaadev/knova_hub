// Inicializar el panel de administración de plataforma.

(function () {
    const session = App.setupShell();

    if (!session) return;

    if (session.user.role !== "AdminPlataforma") {
        window.location.replace("dashboard.html");
        return;
    }
})();