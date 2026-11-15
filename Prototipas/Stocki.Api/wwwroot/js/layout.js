import { apiRequest } from './api.js';

/**
 * Užpildo puslapio antraštę (vartotojo vardas, atsijungimas).
 * Grąžina false ir nukreipia į prisijungimo puslapį, jei vartotojas neprisijungęs.
 */
export async function initHeader() {
    let user;

    try {
        user = await apiRequest('auth/me');
    } catch {
        window.location.href = '/';
        return false;
    }

    document.getElementById('username').textContent = user.username;
    document.getElementById('logout-button').addEventListener('click', logout);
    return true;
}

async function logout() {
    await apiRequest('auth/logout', { method: 'POST' });
    window.location.href = '/';
}
