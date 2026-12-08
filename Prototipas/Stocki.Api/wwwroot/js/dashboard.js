import { apiRequest } from './api.js';
import { createElement, showMessage } from './dom.js';
import { initHeader, isAdmin } from './layout.js';

const followedList = document.getElementById('followed-list');
const emptyState = document.getElementById('empty-state');
const pageMessage = document.getElementById('page-message');
const addDialog = document.getElementById('add-dialog');
const availableList = document.getElementById('available-list');
const openAddDialogButton = document.getElementById('open-add-dialog');

let currentUser = null;

async function loadCompanies() {
    try {
        const companies = await apiRequest('companies');
        renderFollowed(companies.filter(company => company.isFollowed));
        renderAvailable(companies.filter(company => !company.isFollowed));
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

function renderFollowed(companies) {
    followedList.replaceChildren(...companies.map(createCompanyCard));
    emptyState.hidden = companies.length > 0;
}

function renderAvailable(companies) {
    if (companies.length === 0) {
        availableList.replaceChildren(
            createElement('li', { className: 'muted', text: 'Jau sekate visas įmones.' }));
        return;
    }

    availableList.replaceChildren(...companies.map(createAvailableItem));
}

function createCompanyCard(company) {
    const card = createElement('li', { className: 'card company-card' }, [
        createElement('a', { className: 'company-card__link', attributes: { href: `/company.html?id=${company.id}` } }, [
            createElement('span', { className: 'company-card__name', text: company.name }),
            createElement('span', { className: 'ticker', text: company.ticker })
        ])
    ]);

    // Nebesekti gali tik administratorius
    if (isAdmin(currentUser)) {
        const removeButton = createElement('button', {
            className: 'button button--ghost',
            text: 'Nebesekti',
            attributes: { type: 'button' }
        });
        removeButton.addEventListener('click', () => changeFollow(company.id, 'DELETE'));
        card.append(removeButton);
    }

    return card;
}

function createAvailableItem(company) {
    const addButton = createElement('button', {
        className: 'button button--small',
        text: 'Pridėti',
        attributes: { type: 'button' }
    });
    addButton.addEventListener('click', () => changeFollow(company.id, 'PUT'));

    return createElement('li', { className: 'available-item' }, [
        createElement('span', { text: company.name }),
        createElement('span', { className: 'ticker', text: company.ticker }),
        addButton
    ]);
}

async function changeFollow(companyId, method) {
    try {
        await apiRequest(`companies/${companyId}/follow`, { method });
        await loadCompanies();
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

openAddDialogButton.addEventListener('click', () => addDialog.showModal());
document.getElementById('close-add-dialog').addEventListener('click', () => addDialog.close());

currentUser = await initHeader();

if (currentUser) {
    openAddDialogButton.hidden = !isAdmin(currentUser);
    await loadCompanies();
}
