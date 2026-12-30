// KidsLearn MVC - Main JavaScript

$(document).ready(function() {
    console.log('KidsLearn MVC loaded successfully!');
    
    // Auto-hide alerts after 5 seconds
    setTimeout(function() {
        $('.alert').fadeOut('slow');
    }, 5000);
});

// Toggle favorite
function toggleFavorite(gameId, button) {
    const isFavorited = $(button).hasClass('favorited');
    const url = isFavorited ? '/Home/RemoveFavorite' : '/Home/AddFavorite';
    
    $.post(url, { gameId: gameId }, function(response) {
        if (response.success) {
            $(button).toggleClass('favorited');
            $(button).find('i').toggleClass('fas far');
            showAlert(response.message, 'success');
        } else {
            showAlert(response.message, 'danger');
        }
    });
}

// Rate game
function rateGame(gameId, stars) {
    const comment = $('#ratingComment').val();
    
    $.post('/Home/RateGame', { 
        gameId: gameId, 
        stars: stars,
        comment: comment 
    }, function(response) {
        if (response.success) {
            showAlert(response.message, 'success');
            location.reload();
        } else {
            showAlert(response.message, 'danger');
        }
    });
}

// Show alert message
function showAlert(message, type) {
    const alertHtml = `
        <div class="alert alert-${type}" style="position: fixed; top: 20px; right: 20px; z-index: 9999;">
            <i class="fas fa-${type === 'success' ? 'check' : 'exclamation'}-circle"></i> ${message}
        </div>
    `;
    $('body').append(alertHtml);
    
    setTimeout(function() {
        $('.alert').fadeOut('slow', function() { $(this).remove(); });
    }, 3000);
}

// Confirm delete
function confirmDelete(message) {
    return confirm(message || 'Are you sure you want to delete this?');
}

