window.scrollToSection = (sectionId) => {
    const el = document.getElementById(sectionId);
    if (el) {
        el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    }
};

window.renderPyramidChart = (canvasId, labels, values, isShort) => {
    const ctx = document.getElementById(canvasId);
    if (!ctx) return;

    if (window._pyramidChart) {
        window._pyramidChart.destroy();
    }

    const longGradient = ctx.getContext('2d').createLinearGradient(0, 0, 0, ctx.height);
    longGradient.addColorStop(0, 'rgba(34, 197, 94, 0.8)');
    longGradient.addColorStop(1, 'rgba(34, 211, 238, 0.4)');

    const shortGradient = ctx.getContext('2d').createLinearGradient(0, 0, 0, ctx.height);
    shortGradient.addColorStop(0, 'rgba(239, 68, 68, 0.8)');
    shortGradient.addColorStop(1, 'rgba(251, 146, 60, 0.4)');

    const gradient = isShort ? shortGradient : longGradient;

    const borderColor = isShort
        ? 'rgba(239, 68, 68, 1)'
        : 'rgba(34, 197, 94, 1)';

    window._pyramidChart = new Chart(ctx, {
        type: 'bar',
        data: {
            labels: labels,
            datasets: [{
                label: 'Order Size (Fiat)',
                data: values,
                backgroundColor: gradient,
                borderColor: borderColor,
                borderWidth: 1,
                borderRadius: 6,
                borderSkipped: false,
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            plugins: {
                legend: { display: false },
                tooltip: {
                    backgroundColor: 'rgba(15, 17, 23, 0.95)',
                    titleFont: { family: 'DM Sans', size: 13 },
                    bodyFont: { family: 'JetBrains Mono', size: 12 },
                    padding: 12,
                    cornerRadius: 8,
                    borderColor: 'rgba(99, 102, 241, 0.3)',
                    borderWidth: 1,
                    callbacks: {
                        label: function(context) {
                            return ' $' + context.parsed.y.toLocaleString('en-US', { minimumFractionDigits: 2 });
                        }
                    }
                }
            },
            scales: {
                x: {
                    grid: { display: false },
                    ticks: {
                        color: 'rgba(139, 144, 165, 0.7)',
                        font: { family: 'DM Sans', size: 11 }
                    },
                    border: { display: false }
                },
                y: {
                    grid: {
                        color: 'rgba(45, 49, 72, 0.5)',
                        drawBorder: false
                    },
                    ticks: {
                        color: 'rgba(139, 144, 165, 0.7)',
                        font: { family: 'JetBrains Mono', size: 11 },
                        callback: function(val) { return '$' + val.toLocaleString(); }
                    },
                    border: { display: false }
                }
            },
            animation: {
                duration: 800,
                easing: 'easeOutQuart'
            }
        }
    });
};
