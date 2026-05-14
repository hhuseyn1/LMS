window.dashboardCharts = (function () {
    const charts = {};

    function destroyChart(id) {
        if (charts[id]) {
            charts[id].destroy();
            charts[id] = null;
        }
    }

    function initLineChart(canvasId, label, labels, data, color) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        destroyChart(canvasId);

        charts[canvasId] = new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: [{
                    label: label,
                    data: data,
                    borderColor: color,
                    backgroundColor: color.replace('1)', '0.08)'),
                    borderWidth: 2,
                    pointRadius: 3,
                    pointHoverRadius: 5,
                    tension: 0.35,
                    fill: true
                }]
            },
            options: {
                responsive: true,
                animation: { duration: 800, easing: 'easeOutCubic' },
                plugins: {
                    legend: { display: false },
                    tooltip: { enabled: true }
                },
                scales: {
                    x: {
                        grid: { color: 'rgba(0,0,0,0.04)' },
                        ticks: { maxRotation: 0, color: '#64748b', font: { size: 11 } }
                    },
                    y: {
                        beginAtZero: true,
                        grid: { color: 'rgba(0,0,0,0.04)' },
                        ticks: { precision: 0, color: '#64748b', font: { size: 11 } }
                    }
                }
            }
        });
    }

    /* Multi-dataset line chart — used by Admin/Manager Dashboard */
    function initMultiLineChart(canvasId, labels, datasets) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        destroyChart(canvasId);

        charts[canvasId] = new Chart(ctx, {
            type: 'line',
            data: {
                labels: labels,
                datasets: datasets.map(function (ds) {
                    return {
                        label: ds.label,
                        data: ds.data,
                        borderColor: ds.color,
                        backgroundColor: ds.color.replace('1)', '0.06)'),
                        borderWidth: 2,
                        pointRadius: 3,
                        pointHoverRadius: 5,
                        tension: 0.35,
                        fill: false
                    };
                })
            },
            options: {
                responsive: true,
                animation: { duration: 800, easing: 'easeOutCubic' },
                interaction: { mode: 'index', intersect: false },
                plugins: {
                    legend: {
                        display: true,
                        position: 'top',
                        labels: { boxWidth: 12, font: { size: 12 }, color: '#0f172a' }
                    },
                    tooltip: { enabled: true }
                },
                scales: {
                    x: {
                        grid: { color: 'rgba(0,0,0,0.04)' },
                        ticks: { maxRotation: 0, color: '#64748b', font: { size: 11 } }
                    },
                    y: {
                        beginAtZero: true,
                        grid: { color: 'rgba(0,0,0,0.04)' },
                        ticks: { precision: 0, color: '#64748b', font: { size: 11 } }
                    }
                }
            }
        });
    }

    function initPieChart(canvasId, labels, data) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        destroyChart(canvasId);

        charts[canvasId] = new Chart(ctx, {
            type: 'pie',
            data: {
                labels: labels,
                datasets: [{
                    data: data,
                    backgroundColor: [
                        'rgba(124, 58, 237, 0.75)',
                        'rgba(22, 163, 74,  0.75)',
                        'rgba(217, 119, 6,  0.75)',
                        'rgba(37, 99, 235,  0.75)'
                    ],
                    borderColor: [
                        'rgba(124, 58, 237, 1)',
                        'rgba(22, 163, 74,  1)',
                        'rgba(217, 119, 6,  1)',
                        'rgba(37, 99, 235,  1)'
                    ],
                    borderWidth: 1
                }]
            },
            options: {
                responsive: true,
                animation: { duration: 800, easing: 'easeOutCubic' },
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: { boxWidth: 12, font: { size: 12 }, color: '#0f172a' }
                    },
                    tooltip: { enabled: true }
                }
            }
        });
    }

    /* Doughnut chart — used by Support Analytics for status breakdown */
    function initDoughnutChart(canvasId, labels, data, colors) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        destroyChart(canvasId);

        charts[canvasId] = new Chart(ctx, {
            type: 'doughnut',
            data: {
                labels: labels,
                datasets: [{
                    data: data,
                    backgroundColor: colors,
                    borderColor: '#ffffff',
                    borderWidth: 2,
                    hoverOffset: 6
                }]
            },
            options: {
                responsive: true,
                cutout: '62%',
                animation: { duration: 800, easing: 'easeOutCubic' },
                plugins: {
                    legend: {
                        position: 'bottom',
                        labels: { boxWidth: 12, font: { size: 12 }, color: '#0f172a', padding: 16 }
                    },
                    tooltip: { enabled: true }
                }
            }
        });
    }

    /* Horizontal bar chart — used by Support Analytics for category breakdown */
    function initHorizontalBarChart(canvasId, labels, data, colors) {
        const ctx = document.getElementById(canvasId);
        if (!ctx) return;

        destroyChart(canvasId);

        charts[canvasId] = new Chart(ctx, {
            type: 'bar',
            data: {
                labels: labels,
                datasets: [{
                    data: data,
                    backgroundColor: colors,
                    borderRadius: 4,
                    borderSkipped: false
                }]
            },
            options: {
                indexAxis: 'y',
                responsive: true,
                animation: { duration: 800, easing: 'easeOutCubic' },
                plugins: {
                    legend: { display: false },
                    tooltip: { enabled: true }
                },
                scales: {
                    x: {
                        beginAtZero: true,
                        grid: { color: 'rgba(0,0,0,0.04)' },
                        ticks: { precision: 0, color: '#64748b', font: { size: 11 } }
                    },
                    y: {
                        grid: { display: false },
                        ticks: { color: '#0f172a', font: { size: 12 } }
                    }
                }
            }
        });
    }

    return {
        initLineChart,
        initMultiLineChart,
        initPieChart,
        initDoughnutChart,
        initHorizontalBarChart
    };
})();
