/*
 * Přehled Seznam Webmaster: graf vývoje počtu dokumentů (Chart.js).
 * Data (popisky, řady a barvy) vkládá view Admin/Index.cshtml do <script type="application/json" id="pv-seznam-history-data">.
 */
(function () {
    'use strict';

    function init() {
        var canvas = document.getElementById('pv-seznam-history-chart');
        var dataElement = document.getElementById('pv-seznam-history-data');

        if (!canvas || !dataElement || typeof Chart === 'undefined') {
            return;
        }

        var data = JSON.parse(dataElement.textContent);

        new Chart(canvas.getContext('2d'), {
            type: 'line',
            data: {
                labels: data.labels,
                datasets: data.datasets.map(function (series) {
                    return {
                        label: series.label,
                        data: series.data,
                        borderColor: series.color,
                        backgroundColor: series.color,
                        borderWidth: 2,
                        pointRadius: 0,
                        tension: 0,
                        fill: false
                    };
                })
            },
            options: {
                responsive: true,
                maintainAspectRatio: false,
                interaction: { mode: 'index', intersect: false },
                scales: {
                    y: { beginAtZero: false },
                    x: { grid: { display: false } }
                },
                plugins: {
                    legend: { position: 'bottom' }
                }
            }
        });
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
