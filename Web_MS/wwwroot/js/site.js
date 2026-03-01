// Please see documentation at https://docs.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

// Toggle sidebar
document.addEventListener('DOMContentLoaded', function() {
    // Initialize tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'))
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl)
    });

    // Initialize popovers
    var popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'))
    var popoverList = popoverTriggerList.map(function (popoverTriggerEl) {
        return new bootstrap.Popover(popoverTriggerEl)
    });

    // Auto-hide alerts
    setTimeout(function() {
        var alerts = document.querySelectorAll('.alert.fade');
        alerts.forEach(function(alert) {
            var bsAlert = new bootstrap.Alert(alert);
            bsAlert.close();
        });
    }, 5000);

    // Form validation enhancements
    var forms = document.querySelectorAll('form');
    forms.forEach(function(form) {
        form.addEventListener('submit', function(event) {
            if (!form.checkValidity()) {
                event.preventDefault();
                event.stopPropagation();
            }
            form.classList.add('was-validated');
        });
    });

    // Table sorting and filtering
    var tables = document.querySelectorAll('.table');
    tables.forEach(function(table) {
        // Add sorting functionality if needed
        if (table.id === 'dataTable') {
            // DataTables initialization would go here
            // For now, we'll just add basic styling
            table.classList.add('table-hover');
        }
    });

    // Dynamic status updates
    function updateAnomalieStatus(anomalieId, newStatus) {
        fetch(`/Anomalie/UpdateStatus/${anomalieId}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
            },
            body: JSON.stringify({ statusId: newStatus })
        })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                location.reload();
            } else {
                alert('Erreur lors de la mise à jour du statut');
            }
        })
        .catch(error => {
            console.error('Error:', error);
            alert('Erreur lors de la mise à jour du statut');
        });
    }

    // Comment submission
    function submitComment(anomalieId, commentText) {
        fetch(`/Anomalie/AddComment/${anomalieId}`, {
            method: 'POST',
            headers: {
                'Content-Type': 'application/json',
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
            },
            body: JSON.stringify({ comment: commentText })
        })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                location.reload();
            } else {
                alert('Erreur lors de l\'ajout du commentaire');
            }
        })
        .catch(error => {
            console.error('Error:', error);
            alert('Erreur lors de l\'ajout du commentaire');
        });
    }

    // File upload handling
    function handleFileUpload(anomalieId, fileInput) {
        const formData = new FormData();
        formData.append('file', fileInput.files[0]);
        formData.append('anomalieId', anomalieId);

        fetch(`/Anomalie/UploadFile/${anomalieId}`, {
            method: 'POST',
            headers: {
                'RequestVerificationToken': document.querySelector('input[name="__RequestVerificationToken"]')?.value
            },
            body: formData
        })
        .then(response => response.json())
        .then(data => {
            if (data.success) {
                location.reload();
            } else {
                alert('Erreur lors du téléchargement du fichier');
            }
        })
        .catch(error => {
            console.error('Error:', error);
            alert('Erreur lors du téléchargement du fichier');
        });
    }

    // Make functions globally available
    window.updateAnomalieStatus = updateAnomalieStatus;
    window.submitComment = submitComment;
    window.handleFileUpload = handleFileUpload;
});

// Utility functions
function showLoadingSpinner(button) {
    const originalText = button.innerHTML;
    button.innerHTML = '<span class="spinner-border spinner-border-sm" role="status" aria-hidden="true"></span> Chargement...';
    button.disabled = true;
    return originalText;
}

function hideLoadingSpinner(button, originalText) {
    button.innerHTML = originalText;
    button.disabled = false;
}

function formatDateTime(dateString) {
    const date = new Date(dateString);
    return date.toLocaleDateString('fr-FR', {
        year: 'numeric',
        month: '2-digit',
        day: '2-digit',
        hour: '2-digit',
        minute: '2-digit'
    });
}

function confirmAction(message) {
    return confirm(message);
}

// Chart configuration defaults
if (typeof Chart !== 'undefined') {
    Chart.defaults.font.family = "'Nunito', -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, 'Helvetica Neue', Arial, sans-serif";
    Chart.defaults.color = '#858796';
    Chart.defaults.borderColor = '#e3e6f0';
}
