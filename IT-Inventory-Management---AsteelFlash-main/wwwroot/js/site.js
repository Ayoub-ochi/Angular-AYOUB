



window.scrollToElement = function (elementId) {
    var element = document.getElementById(elementId);
    if (element) {
        element.scrollIntoView({ behavior: 'smooth', block: 'start' });
        return true;
    }
    return false;
};



window.preventEnterKeyFormSubmission = function () {
    document.addEventListener('keydown', function (event) {
        if (event.key === 'Enter' && event.target.tagName.toLowerCase() !== 'textarea') {
            event.preventDefault();
            return false;
        }
    });
};

window.AfCharts = {
    _donutInstance: null,
    renderStockDonut: function (canvasId, it, pdr, repair, irreparable) {
        const canvas = document.getElementById(canvasId);
        if (!canvas) return;
        if (this._donutInstance) { this._donutInstance.destroy(); }
        this._donutInstance = new Chart(canvas.getContext('2d'), {
            type: 'doughnut',
            data: {
                labels: ['Stock IT', 'Stock PDR', 'En réparation', 'Irréparable'],
                datasets: [{
                    data: [it, pdr, repair, irreparable],
                    backgroundColor: ['#1A2D5A', '#2A4080', '#C07A10', '#C0152A'],
                    borderWidth: 2,
                    borderColor: '#fff'
                }]
            },
            options: {
                cutout: '70%',
                plugins: { legend: { display: false }, tooltip: { enabled: true } },
                animation: { animateRotate: true, duration: 500 }
            }
        });
    }
};