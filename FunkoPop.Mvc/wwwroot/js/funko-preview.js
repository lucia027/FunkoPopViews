// Compartido por las vistas de crear y editar. No envía ni guarda el formulario.
$(function () {
    const nameInput = document.getElementById("Funko_Nombre");
    const categoryInput = document.getElementById("Funko_Categoria");
    const supplierInput = document.getElementById("Funko_Proveedor");
    const priceInput = document.getElementById("Funko_Precio");
    const stockInput = document.getElementById("Funko_Stock");
    const previewName = document.getElementById("preview-name");
    const previewCategory = document.getElementById("preview-category");
    const previewSupplier = document.getElementById("preview-supplier");
    const previewPrice = document.getElementById("preview-price");
    const previewStock = document.getElementById("preview-stock");
    const previewImage = document.getElementById("preview-image");
    const validator = $(nameInput.form).validate();

    function updatePreview(input) {
        // Solo se modifica el dato cuyo campo ha superado las reglas existentes.
        // Si es incorrecto, se conserva su último valor válido en la tarjeta.
        if (input === nameInput) {
            previewName.textContent = input.value;
            previewImage.alt = input.value;
        } else if (input === categoryInput) {
            previewCategory.textContent = input.options[input.selectedIndex].text;
        } else if (input === supplierInput) {
            previewSupplier.textContent = input.options[input.selectedIndex].text;
        } else if (input === priceInput) {
            previewPrice.textContent = parseDecimal(input.value).toLocaleString(input.dataset.culture || undefined, {
                minimumFractionDigits: 2,
                maximumFractionDigits: 2
            }) + " €";
        } else if (input === stockInput) {
            previewStock.textContent = Number(input.value) + " unidades";
        }
    }

    [nameInput, categoryInput, supplierInput, priceInput, stockInput].forEach(function (input) {
        // Lee los valores reales de los controles, también tras un POST con errores.
        // check comprueba el campo sin mostrar errores nada más abrir la página.
        if (validator.check(input)) {
            updatePreview(input);
        }

        function validateAndUpdate() {
            if (validator.element(input)) {
                updatePreview(input);
            }
        }

        input.addEventListener("input", validateAndUpdate);
        input.addEventListener("change", validateAndUpdate);
    });
});
