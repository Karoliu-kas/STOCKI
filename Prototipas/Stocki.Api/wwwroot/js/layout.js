import { apiRequest } from './api.js';

const ROLE_LABELS = {
    Admin: 'administratorius',
    Viewer: 'skaitytojas'
};

/**
 * Užpildo puslapio antraštę (vartotojas, organizacija, rolė, atsijungimas) ir grąžina prisijungusį vartotoją.
 * Grąžina null ir nukreipia į prisijungimo puslapį, jei vartotojas neprisijungęs.
 */
export async function initHeader() {
    let user;

    try {
        user = await apiRequest('auth/me');
    } catch {
        window.location.href = '/';
        return null;
    }

    document.getElementById('username').textContent =
        `${user.username} · ${user.organizationName} (${ROLE_LABELS[user.role] ?? user.role})`;
    document.getElementById('logout-button').addEventListener('click', logout);
    return user;
}

/**
 * Ar vartotojui rodyti keitimo mygtukus. Tai tik patogumas – teises vis tiek tikrina serveris.
 */
export function isAdmin(user) {
    return user?.role === 'Admin';
}

async function logout() {
    await apiRequest('auth/logout', { method: 'POST' });
    window.location.href = '/';
}
