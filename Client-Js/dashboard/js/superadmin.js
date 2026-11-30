
// Administración de plataforma - Knova Hub

(function () {
    const session = App.setupShell();

    if (!session) return;

    if (session.user.role !== "AdminPlataforma") {
        window.location.replace("dashboard.html");
        return;
    }

    const ENDPOINT = "/api/platform/companies";

    let empresas = [];
    let cargando = false;
    let listadoDisponible = false;
    let solicitudDetalle = 0;
    let empresaDetalleId = null;
    let cambiandoEstado = false;

    // Elementos de la interfaz.
    const cuerpo = document.getElementById("cuerpo-empresas");
    const buscador = document.getElementById("buscar-empresa");
    const filtroEstado = document.getElementById("filtro-estado");
    const subtitulo = document.getElementById("list-subtitle");
    const btnActualizar = document.getElementById("btn-actualizar");
    const cardDetalle = document.getElementById("card-detalle");
    const btnCerrarDetalle = document.getElementById("btn-cerrar-detalle");

    // ==========================================
    // UTILIDADES
    // ==========================================

    function formatearFecha(valor) {
        if (!valor) return "—";

        const fecha = new Date(valor);

        if (Number.isNaN(fecha.getTime())) return "—";

        return fecha.toLocaleDateString("es-DO", {
            day: "2-digit",
            month: "2-digit",
            year: "numeric"
        });
    }

    function asignarTexto(id, valor) {
        document.getElementById(id).textContent =
            valor ?? "—";
    }

    // ==========================================
    // INDICADORES
    // ==========================================

    function actualizarIndicadores() {
        const activas = empresas.filter(
            empresa => empresa.isActive
        ).length;

        asignarTexto("total-empresas", empresas.length);
        asignarTexto("empresas-activas", activas);
        asignarTexto(
            "empresas-inactivas",
            empresas.length - activas
        );
    }

    // ==========================================
    // FILTROS
    // ==========================================

    function obtenerEmpresasFiltradas() {
        const texto = buscador.value.trim().toLowerCase();
        const estado = filtroEstado.value;

        return empresas.filter(empresa => {
            const nombre = (empresa.name || "").toLowerCase();
            const rnc = (empresa.rnc || "").toLowerCase();

            const coincideTexto =
                nombre.includes(texto) ||
                rnc.includes(texto);

            const coincideEstado =
                estado === "todos" ||
                (estado === "activas" && empresa.isActive) ||
                (estado === "inactivas" && !empresa.isActive);

            return coincideTexto && coincideEstado;
        });
    }

    // ==========================================
    // RENDERIZAR TABLA
    // ==========================================

    function renderizarEmpresas() {
        if (cargando || !listadoDisponible) return;

        const resultados = obtenerEmpresasFiltradas();

        subtitulo.textContent =
            `Mostrando ${resultados.length} de ${empresas.length} empresas.`;

        if (resultados.length === 0) {
            UI.filaMensaje(
                cuerpo,
                "No se encontraron empresas.",
                "vacio"
            );
            return;
        }

        cuerpo.innerHTML = resultados.map(empresa => `
            <tr>
                <td>
                    <strong>${App.esc(empresa.name || "—")}</strong>
                </td>

                <td>${App.esc(empresa.rnc || "—")}</td>

                <td>${App.esc(empresa.sector || "—")}</td>

                <td>${formatearFecha(empresa.createdAt)}</td>

                <td>
                    <span class="platform-status ${empresa.isActive
                ? "is-active"
                : "is-inactive"
            }">
                        ${empresa.isActive ? "Activa" : "Inactiva"}
                    </span>
                </td>

                <td>
                    <div class="row-actions">
                        <button
                            type="button"
                            class="btn btn-sm"
                            data-action="detalle"
                            data-id="${Number(empresa.id)}">
                            Ver detalle
                        </button>

                        <button
                            type="button"
                            class="btn btn-sm ${empresa.isActive
                                    ? "btn-desactivar"
                                    : "btn-activar"
                                }"
                            data-action="estado"
                            data-id="${Number(empresa.id)}">
                            ${empresa.isActive ? "Desactivar" : "Activar"}
                        </button>
                    </div>
                </td>
            </tr>
        `).join("");
    }

    // ==========================================
    // CARGAR EMPRESAS DESDE LA API
    // ==========================================

    async function cargarEmpresas() {
        if (cargando) return;

        cargando = true;
        listadoDisponible = false;

        UI.ocupado(btnActualizar, true, "Actualizando...");

        subtitulo.textContent = "Cargando empresas...";

        UI.filaMensaje(
            cuerpo,
            "Cargando empresas...",
            "cargando"
        );

        try {
            const respuesta = await App.api(ENDPOINT);

            if (!Array.isArray(respuesta)) {
                throw new Error(
                    "La respuesta del servidor no es válida."
                );
            }

            empresas = respuesta;
            listadoDisponible = true;

            actualizarIndicadores();

        } catch (error) {
            empresas = [];

            asignarTexto("total-empresas", "—");
            asignarTexto("empresas-activas", "—");
            asignarTexto("empresas-inactivas", "—");

            subtitulo.textContent =
                "No se pudieron cargar las empresas.";

            UI.filaMensaje(
                cuerpo,
                error.message,
                "error",
                cargarEmpresas
            );

        } finally {
            cargando = false;

            UI.ocupado(btnActualizar, false);

            if (listadoDisponible) {
                renderizarEmpresas();
            }
        }
    }

    // ==========================================
    // CONSULTAR DETALLES
    // ==========================================

    async function verDetalle(id, boton) {
        const solicitudActual = ++solicitudDetalle;

        cardDetalle.hidden = true;
        empresaDetalleId = null;

        UI.ocupado(boton, true, "Cargando...");

        try {
            const empresa = await App.api(`${ENDPOINT}/${id}`);

            // Evitar mostrar una respuesta anterior.
            if (solicitudActual !== solicitudDetalle) return;

            asignarTexto("detalle-nombre", empresa.name);
            asignarTexto("detalle-rnc", empresa.rnc);
            asignarTexto("detalle-email", empresa.email);
            asignarTexto("detalle-telefono", empresa.phone);
            asignarTexto("detalle-sector", empresa.sector);
            asignarTexto("detalle-actividad", empresa.activity);
            asignarTexto("detalle-direccion", empresa.address);

            asignarTexto(
                "detalle-fecha",
                formatearFecha(empresa.createdAt)
            );

            asignarTexto(
                "detalle-estado",
                empresa.isActive ? "Activa" : "Inactiva"
            );

            asignarTexto(
                "detalle-propietario",
                empresa.ownerName
            );

            asignarTexto(
                "detalle-propietario-email",
                empresa.ownerEmail
            );

            cardDetalle.hidden = false;
            empresaDetalleId = id;

            cardDetalle.scrollIntoView({
                behavior: "smooth",
                block: "start"
            });

        } catch (error) {
            if (solicitudActual !== solicitudDetalle) return;

            UI.aviso(
                error.message,
                "error",
                "No se pudo consultar la empresa"
            );

        } finally {
            UI.ocupado(boton, false);
        }
    }


    // ==========================================
    // ACTIVAR Y DESACTIVAR EMPRESAS
    // ==========================================

    async function cambiarEstado(id, boton) {
        if (cambiandoEstado || cargando) return;

        const empresa = empresas.find(e => e.id === id);

        if (!empresa) return;

        const nuevoEstado = !empresa.isActive;
        const accion = nuevoEstado ? "Activar" : "Desactivar";

        cambiandoEstado = true;

        try {
            const confirmado = await UI.confirmar({
                titulo: `${accion} empresa`,

                mensaje: nuevoEstado
                    ? `¿Deseas activar la empresa "${empresa.name}"? Sus usuarios activos podrán acceder nuevamente a Knova Hub.`
                    : `¿Deseas desactivar la empresa "${empresa.name}"? Sus usuarios no podrán acceder a Knova Hub mientras permanezca desactivada.`,

                aceptar: accion,
                cancelar: "Cancelar",
                peligro: !nuevoEstado
            });

            if (!confirmado) return;

            UI.ocupado(boton, true, "Procesando...");

            const respuesta = await App.api(
                `${ENDPOINT}/${id}/status`,
                {
                    method: "PATCH",
                    body: {
                        isActive: nuevoEstado
                    }
                }
            );

            // Actualizar el estado local.
            empresa.isActive = nuevoEstado;

            // Actualizar el detalle si está abierto.
            if (empresaDetalleId === id && !cardDetalle.hidden) {
                asignarTexto(
                    "detalle-estado",
                    nuevoEstado ? "Activa" : "Inactiva"
                );
            }

            actualizarIndicadores();
            renderizarEmpresas();

            UI.aviso(
                respuesta?.message ||
                `Empresa ${nuevoEstado ? "activada" : "desactivada"} correctamente.`,
                "ok",
                "Estado actualizado"
            );

            // Sincronizar nuevamente con la base de datos.
            await cargarEmpresas();

        } catch (error) {
            UI.aviso(
                error.message,
                "error",
                "No se pudo cambiar el estado"
            );

        } finally {
            cambiandoEstado = false;

            if (boton.dataset.etiqueta !== undefined) {
                UI.ocupado(boton, false);
            }
        }
    }


    // ==========================================
    // EVENTOS
    // ==========================================

    buscador.addEventListener("input", renderizarEmpresas);

    filtroEstado.addEventListener(
        "change",
        renderizarEmpresas
    );

    btnActualizar.addEventListener("click", () => {
        if (!cambiandoEstado) {
            cargarEmpresas();
        }
    });

    btnCerrarDetalle.addEventListener("click", () => {
        solicitudDetalle++;
        empresaDetalleId = null;
        cardDetalle.hidden = true;
    });

    cuerpo.addEventListener("click", evento => {
        const boton = evento.target.closest(
            "button[data-action]"
        );

        if (!boton || cambiandoEstado) return;

        const id = Number(boton.dataset.id);

        if (!Number.isInteger(id) || id <= 0) return;

        switch (boton.dataset.action) {
            case "detalle":
                verDetalle(id, boton);
                break;

            case "estado":
                cambiarEstado(id, boton);
                break;
        }
    });

    // Carga inicial del panel.
    cargarEmpresas();

})();
