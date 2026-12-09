// RutaFácil: comportamientos mínimos de la interfaz
(function () {
    // Cerrar avisos a mano y ocultarlos solos después de unos segundos
    document.querySelectorAll('.aviso').forEach(function (aviso) {
        var cerrar = function () {
            aviso.classList.add('aviso--oculto');
            setTimeout(function () { aviso.remove(); }, 300);
        };
        var boton = aviso.querySelector('[data-cerrar]');
        if (boton) boton.addEventListener('click', cerrar);
        if (aviso.classList.contains('aviso--ok')) setTimeout(cerrar, 6000);
    });

    // Evitar doble clic en los botones de envío
    document.querySelectorAll('form').forEach(function (formulario) {
        formulario.addEventListener('submit', function () {
            var boton = formulario.querySelector('button[type="submit"]');
            if (boton) setTimeout(function () { boton.disabled = true; }, 0);
        });
    });
})();
