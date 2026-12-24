/*
 * PV.SeznamWebmaster – editor nastavení (Nastavení → Seznam Webmaster).
 * Tlačítko „Vygenerovat“ vyplní pole Klíč IndexNow náhodným klíčem: 32 hexadecimálních znaků
 * (128 bitů z crypto.getRandomValues), což splňuje validaci ^[a-zA-Z0-9-]{8,128}$.
 * Klíč se uloží až tlačítkem Uložit. Přepsání vyplněného klíče se potvrzuje modálním oknem administrace
 * (confirmDialog), protože Seznam pak ověřuje nový klíč a starý odmítne.
 */
(function () {
    'use strict';

    /**
     * Vytvoří náhodný klíč IndexNow.
     * @returns {string} 32 malých hexadecimálních znaků.
     */
    function generateKey() {
        var bytes = new Uint8Array(16);
        window.crypto.getRandomValues(bytes);
        return Array.prototype.map.call(bytes, function (b) {
            return b.toString(16).padStart(2, '0');
        }).join('');
    }

    /**
     * Napojí tlačítka s atributem data-pv-generate-key na jejich cílová pole.
     */
    function init() {
        document.querySelectorAll('[data-pv-generate-key]').forEach(function (button) {
            button.addEventListener('click', function () {
                var input = document.getElementById(button.getAttribute('data-pv-generate-key'));
                if (!input) {
                    return;
                }

                var fill = function () {
                    input.value = generateKey();
                    input.dispatchEvent(new Event('input', { bubbles: true }));
                    input.dispatchEvent(new Event('change', { bubbles: true }));
                    input.focus();
                };

                var message = button.getAttribute('data-pv-confirm');
                if (input.value.trim() === '' || !message) {
                    fill();
                    return;
                }

                confirm(button, message, function (confirmed) {
                    if (confirmed) {
                        fill();
                    }
                });
            });
        });
    }

    /**
     * Zeptá se na potvrzení modálním oknem administrace OrchardCore (globální confirmDialog z tématu TheAdmin).
     * Když funkce není k dispozici (jiné téma administrace), použije dialog prohlížeče.
     * @param {HTMLElement} button Tlačítko s texty v atributech data-pv-confirm-*.
     * @param {string} message Text dotazu.
     * @param {function(boolean): void} callback Volá se s výsledkem.
     */
    function confirm(button, message, callback) {
        if (typeof window.confirmDialog !== 'function') {
            callback(window.confirm(message));
            return;
        }

        // confirmDialog vkládá texty jako HTML: proto se escapují
        window.confirmDialog({
            title: escapeHtml(button.getAttribute('data-pv-confirm-title') || ''),
            message: escapeHtml(message),
            okText: escapeHtml(button.getAttribute('data-pv-confirm-ok') || 'OK'),
            cancelText: escapeHtml(button.getAttribute('data-pv-confirm-cancel') || 'Cancel'),
            okClass: 'btn-primary',
            cancelClass: 'btn-secondary',
            callback: callback
        });
    }

    /**
     * Převede text na bezpečný HTML.
     * @param {string} text Prostý text.
     * @returns {string} Text s escapovanými znaky &lt; &gt; &amp; a uvozovkami.
     */
    function escapeHtml(text) {
        var div = document.createElement('div');
        div.textContent = text;
        return div.innerHTML.replace(/"/g, '&quot;');
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
