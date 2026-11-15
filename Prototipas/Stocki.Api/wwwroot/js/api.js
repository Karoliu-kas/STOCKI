const DEFAULT_ERROR_MESSAGE = 'Įvyko klaida. Bandykite dar kartą.';

export class ApiError extends Error {
    constructor(message, status) {
        super(message);
        this.status = status;
    }
}

/**
 * Siunčia užklausą į serverio API ir grąžina atsakymo JSON.
 * Jei sesija pasibaigė (401), vartotojas nukreipiamas į prisijungimo puslapį.
 */
export async function apiRequest(path, { method = 'GET', body } = {}) {
    const response = await fetch(`/api/${path}`, {
        method,
        headers: body ? { 'Content-Type': 'application/json' } : undefined,
        body: body ? JSON.stringify(body) : undefined
    });

    if (response.status === 401 && !path.startsWith('auth/')) {
        window.location.href = '/';
        throw new ApiError('Prisijunkite iš naujo.', response.status);
    }

    if (!response.ok) {
        throw new ApiError(await readErrorMessage(response), response.status);
    }

    return response.status === 204 ? null : response.json();
}

async function readErrorMessage(response) {
    try {
        const problem = await response.json();
        const validationErrors = problem.errors ? Object.values(problem.errors).flat() : [];

        return validationErrors[0] ?? problem.detail ?? DEFAULT_ERROR_MESSAGE;
    } catch {
        return DEFAULT_ERROR_MESSAGE;
    }
}
