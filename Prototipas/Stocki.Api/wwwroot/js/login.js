import { apiRequest } from './api.js';
import { showMessage, hideMessage } from './dom.js';

const MODES = {
    login: {
        endpoint: 'auth/login',
        title: 'Prisijungimas',
        submitText: 'Prisijungti',
        switchQuestion: 'Neturite paskyros?',
        switchText: 'Registruotis'
    },
    register: {
        endpoint: 'auth/register',
        title: 'Registracija',
        submitText: 'Registruotis',
        switchQuestion: 'Jau turite paskyrą?',
        switchText: 'Prisijungti'
    }
};

const form = document.getElementById('auth-form');
const title = document.getElementById('auth-title');
const submitButton = document.getElementById('submit-button');
const switchQuestion = document.getElementById('switch-question');
const switchButton = document.getElementById('switch-button');
const errorMessage = document.getElementById('error-message');

let currentMode = 'login';

function setMode(mode) {
    const config = MODES[mode];
    currentMode = mode;

    title.textContent = config.title;
    submitButton.textContent = config.submitText;
    switchQuestion.textContent = config.switchQuestion;
    switchButton.textContent = config.switchText;
    form.password.autocomplete = mode === 'login' ? 'current-password' : 'new-password';
    hideMessage(errorMessage);
}

async function handleSubmit(event) {
    event.preventDefault();
    hideMessage(errorMessage);
    submitButton.disabled = true;

    try {
        await apiRequest(MODES[currentMode].endpoint, {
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
        // Vartotojas neprisijungęs – lieka prisijungimo puslapyje
    }
}

form.addEventListener('submit', handleSubmit);
switchButton.addEventListener('click', () => setMode(currentMode === 'login' ? 'register' : 'login'));

setMode('login');
redirectIfLoggedIn();
