const API_BASE_URL = "http://localhost:5114";
const GOOGLE_CLIENT_ID = "1064927053587-a2eqbnb79vcuc58eidg1esfr9v57b55b.apps.googleusercontent.com";

const toggles = document.querySelectorAll(".password-toggle");

toggles.forEach((toggle) => {
    toggle.addEventListener("click", () => {
        const input = document.getElementById(toggle.dataset.toggle);

        if (!input) return;

        const isPassword = input.type === "password";
        input.type = isPassword ? "text" : "password";

        toggle.textContent = isPassword ? "Ocultar" : "Mostrar";
        toggle.setAttribute(
            "aria-label",
            isPassword ? "Ocultar contraseña" : "Mostrar contraseña"
        );
    });
});

function showError(input, message) {
    const field = input.closest(".field");
    const existing = field.querySelector(".field-error");

    if (existing) existing.remove();

    const error = document.createElement("p");
    error.className = "field-error";
    error.textContent = message;
    field.appendChild(error);
    input.classList.add("has-error");
}

function clearErrors(form) {
    form.querySelectorAll(".field-error").forEach((el) => el.remove());
    form.querySelectorAll(".has-error").forEach((el) => el.classList.remove("has-error"));
}

function showMessage(form, message, isError) {
    const box = form.querySelector(".form-message");
    box.textContent = message;
    box.classList.toggle("is-error", isError);
    box.hidden = false;
}

function setLoading(button, loading) {
    button.disabled = loading;
    button.textContent = loading ? "Procesando…" : button.dataset.label;
}

const TOAST_KEY = "knovaToast";
const TOAST_DURATION_MS = 5000;

function renderToast(message, remainingMs) {
    if (remainingMs <= 0) return;

    const toast = document.createElement("div");
    toast.className = "auth-toast";
    toast.setAttribute("role", "status");
    toast.setAttribute("aria-live", "polite");
    toast.textContent = message;
    document.body.appendChild(toast);

    requestAnimationFrame(() => toast.classList.add("is-visible"));

    setTimeout(() => {
        toast.classList.remove("is-visible");
        setTimeout(() => toast.remove(), 300);
    }, remainingMs);
}

function showSuccessToast(message) {
    const expiresAt = Date.now() + TOAST_DURATION_MS;
    sessionStorage.setItem(TOAST_KEY, JSON.stringify({ message, expiresAt }));
    renderToast(message, TOAST_DURATION_MS);
}

function restorePendingToast() {
    const raw = sessionStorage.getItem(TOAST_KEY);
    if (!raw) return;

    sessionStorage.removeItem(TOAST_KEY);
    try {
        const { message, expiresAt } = JSON.parse(raw);
        renderToast(message, expiresAt - Date.now());
    } catch { }
}

restorePendingToast();

const registerForm = document.getElementById("register-form");

if (registerForm) {
    const submitButton = registerForm.querySelector("button[type=submit]");
    submitButton.dataset.label = submitButton.textContent;

    registerForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        clearErrors(registerForm);

        const rnc = registerForm.rnc.value.trim();
        const nombre = registerForm.nombre.value.trim();
        const sector = registerForm.sector.value;
        const activity = registerForm.actividad.value.trim();
        const email = registerForm.email.value.trim();
        const telefono = registerForm.telefono.value.trim();
        const direccion = registerForm.direccion.value.trim();
        const contacto = registerForm.contacto.value.trim();
        const password = registerForm.password.value;
        const confirmar = registerForm.confirmar.value;
        const fieldInputs = {
            rnc: registerForm.rnc,
            email: registerForm.email,
            sector: registerForm.sector,
            activity: registerForm.actividad
        };

        let valid = true;

        if (!/^\d{9}$|^\d{11}$/.test(rnc)) {
            showError(registerForm.rnc, "El RNC debe tener 9 u 11 dígitos.");
            valid = false;
        }
        if (!nombre) {
            showError(registerForm.nombre, "El nombre de la empresa es obligatorio.");
            valid = false;
        }
        if (!sector) {
            showError(registerForm.sector, "Debes seleccionar un sector.");
            valid = false;
        }

        if (!activity) {
            showError(registerForm.actividad, "La actividad de la empresa es obligatoria.");
            valid = false;
        }

        if (activity.length > 250) {
            showError(registerForm.actividad, "La actividad no puede superar los 250 caracteres.");
            valid = false;
        }
        if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) {
            showError(registerForm.email, "Ingresa un correo válido.");
            valid = false;
        }
        if (!telefono) {
            showError(registerForm.telefono, "El teléfono es obligatorio.");
            valid = false;
        }
        if (!direccion) {
            showError(registerForm.direccion, "La dirección es obligatoria.");
            valid = false;
        }
        if (!contacto) {
            showError(registerForm.contacto, "El contacto principal es obligatorio.");
            valid = false;
        }
        if (password.length < 8 || !/\d/.test(password) || !/[^A-Za-z0-9]/.test(password)) {
            showError(registerForm.password, "Mínimo 8 caracteres, un número y un carácter especial.");
            valid = false;
        }
        if (password !== confirmar) {
            showError(registerForm.confirmar, "Las contraseñas no coinciden.");
            valid = false;
        }

        if (!valid) return;

        setLoading(submitButton, true);

        try {
            const response = await fetch(`${API_BASE_URL}/api/auth/register`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({
                    rnc,
                    companyName: nombre,
                    email,
                    phone: telefono,
                    address: direccion,
                    sector: sector,
                    activity: activity,
                    contactName: contacto,
                    password,
                    confirmPassword: confirmar
                })
            });

            const data = await response.json();

            if (response.ok) {
                showSuccessToast("Cuenta creada exitosamente, ya puede iniciar sesión.");
                setTimeout(() => (window.location.href = "login.html"), 1500);
            } else if ([400, 409].includes(response.status) && fieldInputs[data.field]) {
                showError(fieldInputs[data.field], data.message);
            } else {
                showMessage(registerForm, data.message || "No se pudo registrar la empresa.", true);
            }
        } catch {
            showMessage(registerForm, "No se pudo conectar con el servidor.", true);
        } finally {
            setLoading(submitButton, false);
        }
    });
}

const loginForm = document.getElementById("login-form");


if (loginForm) {
    const parametros = new URLSearchParams(window.location.search);

    if (parametros.get("sesion") === "expirada") {
        showMessage(
            loginForm,
            "Tu sesión ha expirado. Inicia sesión nuevamente.",
            true
        );

        window.history.replaceState(
            null,
            "",
            window.location.pathname
        );
    }
}

if (loginForm) {
    const submitButton = loginForm.querySelector("button[type=submit]");
    submitButton.dataset.label = submitButton.textContent;

    loginForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        clearErrors(loginForm);

        const identificador = loginForm.identificador.value.trim();
        const password = loginForm.password.value;

        let valid = true;

        if (!identificador) {
            showError(loginForm.identificador, "Ingresa tu RNC o correo.");
            valid = false;
        }
        if (!password) {
            showError(loginForm.password, "La contraseña es obligatoria.");
            valid = false;
        }

        if (!valid) return;

        setLoading(submitButton, true);

        try {
            const response = await fetch(`${API_BASE_URL}/api/auth/login`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ identifier: identificador, password })
            });

            const data = await response.json();

            if (response.ok) {
                localStorage.setItem("knovaToken", data.token);
                localStorage.setItem("knovaUser", JSON.stringify(data));

                window.location.href = data.mustChangePassword
                    ? "../dashboard/cambiar-contrasena.html"
                    : "../dashboard/dashboard.html";
            } else {
                showMessage(loginForm, data.message || "Credenciales incorrectas.", true);
            }
        } catch {
            showMessage(loginForm, "No se pudo conectar con el servidor.", true);
        } finally {
            setLoading(submitButton, false);
        }
    });
}

const PASSWORD_RULES = {
    length: (value) => value.length >= 8,
    number: (value) => /\p{Nd}/u.test(value),
    special: (value) => /[^\p{L}\p{Nd}\s\u0085]/u.test(value)
};

function isValidPassword(value) {
    return Object.values(PASSWORD_RULES).every((rule) => rule(value));
}

function showSuccess(form, message) {
    showMessage(form, message, false);
    form.querySelector(".form-message").classList.add("is-success");
}

function hideMessage(form) {
    const box = form.querySelector(".form-message");
    box.hidden = true;
    box.classList.remove("is-error", "is-success");
}

async function readJson(response) {
    try {
        return await response.json();
    } catch {
        return {};
    }
}

const GENERIC_FORGOT_MESSAGE =
    "Si el correo pertenece a un administrador de empresa, recibirás un enlace para " +
    "restablecer tu contraseña. Si eres Supervisor o Usuario, solicita el " +
    "restablecimiento al administrador de tu empresa.";

const TOO_MANY_REQUESTS_MESSAGE =
    "Demasiados intentos. Espera unos minutos e inténtalo de nuevo.";

const forgotForm = document.getElementById("forgot-form");

if (forgotForm) {
    const submitButton = forgotForm.querySelector("button[type=submit]");
    submitButton.dataset.label = submitButton.textContent;

    forgotForm.addEventListener("submit", async (event) => {
        event.preventDefault();
        clearErrors(forgotForm);
        hideMessage(forgotForm);

        const email = forgotForm.email.value.trim();

        if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email)) {
            showError(forgotForm.email, "Ingresa un correo válido.");
            return;
        }

        setLoading(submitButton, true);

        try {
            const response = await fetch(`${API_BASE_URL}/api/auth/forgot-password`, {
                method: "POST",
                headers: { "Content-Type": "application/json" },
                body: JSON.stringify({ email })
            });

            if (response.ok) {
                showSuccess(forgotForm, GENERIC_FORGOT_MESSAGE);
                forgotForm.reset();
            } else if (response.status === 429) {
                showMessage(forgotForm, TOO_MANY_REQUESTS_MESSAGE, true);
            } else {
                const data = await readJson(response);
                showMessage(forgotForm, data.message || "No se pudo procesar la solicitud.", true);
            }
        } catch {
            showMessage(forgotForm, "No se pudo conectar con el servidor.", true);
        } finally {
            setLoading(submitButton, false);
        }
    });
}

const resetForm = document.getElementById("reset-form");

if (resetForm) {
    const submitButton = resetForm.querySelector("button[type=submit]");
    submitButton.dataset.label = submitButton.textContent;

    const expiredBox = document.getElementById("reset-expired");
    const rulesList = document.getElementById("password-rules");

    const token = new URLSearchParams(
        window.location.search
    ).get("token");

    // Retirar el token de la URL por seguridad.
    if (token) {
        window.history.replaceState(
            null,
            "",
            window.location.pathname
        );
    }

    // Mostrar la pantalla de enlace inválido o expirado.
    function showExpired(message) {
        resetForm.hidden = true;

        expiredBox.querySelector(".form-message").textContent =
            message || "El enlace no es válido o ya expiró. Solicita uno nuevo.";

        expiredBox.hidden = false;
    }

    // Comprobar que el enlace contiene un token.
    if (!token || !token.trim()) {
        showExpired("El enlace no es válido. Solicita uno nuevo.");
    }

    // Actualizar los requisitos de contraseña en tiempo real.
    resetForm.password.addEventListener("input", () => {
        const value = resetForm.password.value;

        rulesList.querySelectorAll("[data-rule]").forEach((item) => {
            item.classList.toggle(
                "is-met",
                PASSWORD_RULES[item.dataset.rule](value)
            );
        });
    });

    resetForm.addEventListener("submit", async (event) => {
        event.preventDefault();

        if (!token || !token.trim()) return;

        clearErrors(resetForm);
        hideMessage(resetForm);

        const password = resetForm.password.value;
        const confirmar = resetForm.confirmar.value;

        let valid = true;

        // Validar la política de contraseña.
        if (!isValidPassword(password)) {
            showError(
                resetForm.password,
                "Mínimo 8 caracteres, un número y un carácter especial."
            );

            valid = false;
        }

        // Validar la confirmación.
        if (password !== confirmar) {
            showError(
                resetForm.confirmar,
                "Las contraseñas no coinciden."
            );

            valid = false;
        }

        if (!valid) return;

        setLoading(submitButton, true);

        let completed = false;

        try {
            const response = await fetch(
                `${API_BASE_URL}/api/auth/reset-password`,
                {
                    method: "POST",
                    headers: {
                        "Content-Type": "application/json"
                    },
                    body: JSON.stringify({
                        token,
                        newPassword: password
                    })
                }
            );

            const data = await readJson(response);

            // Restablecimiento exitoso.
            if (response.ok) {
                completed = true;

                resetForm.reset();

                showSuccessToast(
                    "Contraseña actualizada. Ya puedes iniciar sesión."
                );

                setTimeout(() => {
                    window.location.href = "login.html";
                }, 1500);

                return;
            }

            // Límite de solicitudes.
            if (response.status === 429) {
                showMessage(
                    resetForm,
                    TOO_MANY_REQUESTS_MESSAGE,
                    true
                );

                return;
            }

            // Errores de validación del DTO.
            const passwordErrors =
                data.errors?.NewPassword ||
                data.errors?.newPassword;

            if (passwordErrors?.length) {
                showError(
                    resetForm.password,
                    passwordErrors[0]
                );

                return;
            }

            // Token inválido, utilizado o expirado.
            if (
                response.status === 400 &&
                data.code === "INVALID_TOKEN"
            ) {
                showExpired(data.message);
                return;
            }

            // Otros errores devueltos por el backend.
            showMessage(
                resetForm,
                data.message ||
                "No se pudo restablecer la contraseña.",
                true
            );

        } catch {
            showMessage(
                resetForm,
                "No se pudo conectar con el servidor.",
                true
            );
        } finally {
            if (!completed) {
                setLoading(submitButton, false);
            }
        }
    });
}

// ==========================================
// Autenticación con Google - AdminPlataforma
// ==========================================

let googleLoginInProgress = false;

async function handleGoogleCredential(response) {
    if (!loginForm || googleLoginInProgress) return;

    clearErrors(loginForm);
    hideMessage(loginForm);

    if (!response.credential) {
        showMessage(
            loginForm,
            "No se pudo obtener la identidad de Google.",
            true
        );

        return;
    }

    googleLoginInProgress = true;

    try {
        const result = await fetch(
            `${API_BASE_URL}/api/auth/google`,
            {
                method: "POST",
                headers: {
                    "Content-Type": "application/json"
                },
                body: JSON.stringify({
                    idToken: response.credential
                })
            }
        );

        const data = await readJson(result);

        if (!result.ok) {
            showMessage(
                loginForm,
                data.message ||
                "No se pudo iniciar sesión con Google.",
                true
            );

            return;
        }

        // Comprobación adicional en el frontend.
        if (!data.token || data.role !== "AdminPlataforma") {
            showMessage(
                loginForm,
                "No tienes autorización para acceder a la plataforma.",
                true
            );

            return;
        }

        // Reutilizar el sistema de sesión existente.
        localStorage.setItem("knovaToken", data.token);
        localStorage.setItem("knovaUser", JSON.stringify(data));

        // Redirigir al panel exclusivo del Superadmin.
        window.location.href = "../dashboard/superadmin.html";

    } catch {
        showMessage(
            loginForm,
            "No se pudo conectar con el servidor.",
            true
        );
    } finally {
        googleLoginInProgress = false;
    }
}

function initializeGoogleLogin() {
    const container = document.getElementById(
        "google-login-button"
    );

    if (!loginForm || !container) return;

    if (!window.google?.accounts?.id) {
        container.textContent =
            "El inicio de sesión con Google no está disponible.";

        return;
    }

    google.accounts.id.initialize({
        client_id: GOOGLE_CLIENT_ID,
        callback: handleGoogleCredential,
        auto_select: false
    });

    google.accounts.id.renderButton(container, {
        theme: "outline",
        size: "large",
        type: "standard",
        text: "signin_with",
        shape: "rectangular",
        logo_alignment: "left",
        locale: "es",
        width: Math.min(container.clientWidth, 400)
    });
}

if (loginForm) {
    window.addEventListener("load", initializeGoogleLogin);
}