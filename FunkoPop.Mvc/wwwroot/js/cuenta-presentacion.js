// Solo presentación: visibilidad de contraseñas. No envía ni guarda datos.
(() => {
    document.querySelectorAll('[data-password-target]').forEach((button) => {
        const input = document.getElementById(button.dataset.passwordTarget);
        if (!input) return;

        const label = input.labels[0].textContent.trim().toLowerCase();
        button.addEventListener('click', () => {
            const visible = input.type === 'password';
            input.type = visible ? 'text' : 'password';
            button.textContent = visible ? 'Ocultar' : 'Mostrar';
            button.setAttribute('aria-pressed', String(visible));
            button.setAttribute('aria-label', `${visible ? 'Ocultar' : 'Mostrar'} ${label}`);
        });
    });
})();
