import { apiRequest } from './api.js';
import { showMessage, hideMessage } from './dom.js';

const form = document.getElementById('auth-form');
const submitButton = document.getElementById('submit-button');
const errorMessage = document.getElementById('error-message');

async function handleSubmit(event) {
    event.preventDefault();
    hideMessage(errorMessage);
    submitButton.disabled = true;

    try {
        await apiRequest('auth/login', {
            method: 'POST',
            body: { username: form.username.value, password: form.password.value }
        });
        window.location.href = '/dashboard.html';
    } catch (error) {
        showMessage(errorMessage, error.message, 'error');
    } finally {
        submitButton.disabled = false;
    }
}

async function redirectIfLoggedIn() {
    try {
        await apiRequest('auth/me');
        window.location.href = '/dashboard.html';
    } catch {
    }
}

form.addEventListener('submit', handleSubmit);
redirectIfLoggedIn();
