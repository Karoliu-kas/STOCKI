/**
 * Sukuria HTML elementą. Tekstas visada nustatomas per textContent,
 * todėl iš išorės gautas turinys negali įterpti HTML (apsauga nuo XSS).
 */
export function createElement(tag, { className, text, attributes = {} } = {}, children = []) {
    const element = document.createElement(tag);

    if (className) {
        element.className = className;
    }

    if (text !== undefined) {
        element.textContent = text;
    }

    for (const [name, value] of Object.entries(attributes)) {
        element.setAttribute(name, value);
    }

    element.append(...children);
    return element;
}

export function showMessage(element, text, type = 'info') {
    element.textContent = text;
    element.className = `message message--${type}`;
    element.hidden = false;
}

export function hideMessage(element) {
    element.hidden = true;
}
