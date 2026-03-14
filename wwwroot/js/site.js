// Site-wide JavaScript functionality

// Auto-hide alerts after 5 seconds
$(document).ready(function() {
    setTimeout(function() {
        $('.alert').fadeOut('slow');
    }, 5000);
});

// Confirm delete actions
function confirmDelete(message) {
    return confirm(message || 'Are you sure you want to delete this item?');
}

// Format currency
function formatCurrency(amount) {
    return '₹' + parseFloat(amount).toFixed(2);
}

// Validate form before submission
function validateForm(formId) {
    const form = document.getElementById(formId);
    if (form) {
        return form.checkValidity();
    }
    return true;
}

// Show loading spinner on form submission
$(document).on('submit', 'form', function() {
    const submitBtn = $(this).find('button[type="submit"]');
    if (submitBtn.length) {
        const originalText = submitBtn.html();
        submitBtn.prop('disabled', true)
                .html('<i class="fas fa-spinner fa-spin"></i> Processing...');
        
        // Re-enable button after 10 seconds as fallback
        setTimeout(function() {
            submitBtn.prop('disabled', false).html(originalText);
        }, 10000);
    }
});

// Barcode scanner simulation (for testing)
function simulateBarcodeScan(barcode) {
    $('#barcodeInput').val(barcode).trigger('change');
}

// Print functionality
function printInvoice() {
    window.print();
}

// Number formatting
function formatNumber(num, decimals = 2) {
    return parseFloat(num).toFixed(decimals);
}

// Date formatting
function formatDate(date) {
    return new Date(date).toLocaleDateString('en-IN');
}

// Debounce function for search
function debounce(func, wait, immediate) {
    let timeout;
    return function executedFunction() {
        const context = this;
        const args = arguments;
        const later = function() {
            timeout = null;
            if (!immediate) func.apply(context, args);
        };
        const callNow = immediate && !timeout;
        clearTimeout(timeout);
        timeout = setTimeout(later, wait);
        if (callNow) func.apply(context, args);
    };
}

// Show/hide loading overlay
function showLoading() {
    $('body').append('<div id="loadingOverlay" class="position-fixed top-0 start-0 w-100 h-100 d-flex justify-content-center align-items-center" style="background: rgba(0,0,0,0.5); z-index: 9999;"><div class="spinner-border text-light" role="status"><span class="visually-hidden">Loading...</span></div></div>');
}

function hideLoading() {
    $('#loadingOverlay').remove();
}

// Notification system
function showNotification(message, type = 'info') {
    const alertClass = `alert-${type}`;
    const notification = $(`
        <div class="alert ${alertClass} alert-dismissible fade show position-fixed" 
             style="top: 20px; right: 20px; z-index: 1050; min-width: 300px;">
            ${message}
            <button type="button" class="btn-close" data-bs-dismiss="alert"></button>
        </div>
    `);
    
    $('body').append(notification);
    
    // Auto-hide after 5 seconds
    setTimeout(function() {
        notification.fadeOut();
    }, 5000);
}

// Local storage helpers
function saveToLocalStorage(key, data) {
    try {
        localStorage.setItem(key, JSON.stringify(data));
        return true;
    } catch (e) {
        console.error('Failed to save to localStorage:', e);
        return false;
    }
}

function getFromLocalStorage(key) {
    try {
        const data = localStorage.getItem(key);
        return data ? JSON.parse(data) : null;
    } catch (e) {
        console.error('Failed to get from localStorage:', e);
        return null;
    }
}

// Form validation helpers
function validateEmail(email) {
    const re = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
    return re.test(email);
}

function validatePhone(phone) {
    const re = /^[6-9]\d{9}$/;
    return re.test(phone);
}

// Medicine search functionality (if not already defined in specific pages)
if (typeof searchMedicines === 'undefined') {
    function searchMedicines(term, callback) {
        if (term.length < 2) {
            callback([]);
            return;
        }
        
        $.get('/Medicines/SearchMedicines', { term: term })
            .done(function(data) {
                callback(data);
            })
            .fail(function() {
                callback([]);
            });
    }
}

// Initialize tooltips and popovers
$(document).ready(function() {
    // Initialize Bootstrap tooltips
    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl);
    });
    
    // Initialize Bootstrap popovers
    var popoverTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="popover"]'));
    var popoverList = popoverTriggerList.map(function (popoverTriggerEl) {
        return new bootstrap.Popover(popoverTriggerEl);
    });
});

// Keyboard shortcuts
$(document).keydown(function(e) {
    // Ctrl+N for new bill (only on billing pages)
    if (e.ctrlKey && e.which === 78 && window.location.pathname.includes('Billing')) {
        e.preventDefault();
        window.location.href = '/Billing/CreateBill';
    }
    
    // Ctrl+P for print (only on invoice pages)
    if (e.ctrlKey && e.which === 80 && window.location.pathname.includes('Invoice')) {
        e.preventDefault();
        window.print();
    }
    
    // Escape to clear search
    if (e.which === 27) {
        $('input[type="search"], input[placeholder*="search"]').val('').trigger('input');
    }
});

// Auto-focus on search inputs
$(document).ready(function() {
    const searchInput = $('input[type="search"], input[placeholder*="search"]').first();
    if (searchInput.length && !$('input:focus').length) {
        setTimeout(() => searchInput.focus(), 100);
    }
});

// Table row click handlers
$(document).on('click', '.table-hover tbody tr[data-href]', function() {
    window.location.href = $(this).data('href');
});

// Confirmation dialogs for dangerous actions
$(document).on('click', '.btn-danger, .text-danger', function(e) {
    if ($(this).hasClass('confirm-action')) {
        if (!confirm('Are you sure you want to perform this action?')) {
            e.preventDefault();
            return false;
        }
    }
});

// Auto-save form data (for long forms)
function enableAutoSave(formId, storageKey) {
    const form = $(`#${formId}`);
    if (form.length) {
        // Load saved data
        const savedData = getFromLocalStorage(storageKey);
        if (savedData) {
            Object.keys(savedData).forEach(key => {
                const input = form.find(`[name="${key}"]`);
                if (input.length) {
                    input.val(savedData[key]);
                }
            });
        }
        
        // Save on input change
        form.on('input change', 'input, select, textarea', debounce(function() {
            const formData = {};
            form.find('input, select, textarea').each(function() {
                if ($(this).attr('name')) {
                    formData[$(this).attr('name')] = $(this).val();
                }
            });
            saveToLocalStorage(storageKey, formData);
        }, 1000));
        
        // Clear saved data on successful submit
        form.on('submit', function() {
            localStorage.removeItem(storageKey);
        });
    }
}