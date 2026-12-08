import { apiRequest } from './api.js';
import { createArticleCard } from './articles.js';
import { createElement, showMessage, hideMessage } from './dom.js';
import { initHeader, isAdmin } from './layout.js';

const followedList = document.getElementById('followed-list');
const emptyState = document.getElementById('empty-state');
const pageMessage = document.getElementById('page-message');
const addDialog = document.getElementById('add-dialog');
const availableList = document.getElementById('available-list');
const openAddDialogButton = document.getElementById('open-add-dialog');
const feedList = document.getElementById('feed-list');
const feedEmpty = document.getElementById('feed-empty');
const settingsForm = document.getElementById('settings-form');
const minImportanceInput = document.getElementById('min-importance');
const settingsSubmit = document.getElementById('settings-submit');
const settingsMessage = document.getElementById('settings-message');

let currentUser = null;

// ---------- Sekamos įmonės ----------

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
        await Promise.all([loadCompanies(), loadFeed()]);
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

// ---------- Naujienų juosta ----------

async function loadFeed() {
    try {
        const articles = await apiRequest('feed');
        const options = { showCompany: true, onDelete: isAdmin(currentUser) ? deleteArticle : undefined };

        feedList.replaceChildren(...articles.map(article => createArticleCard(article, options)));
        feedEmpty.hidden = articles.length > 0;
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

async function deleteArticle(article) {
    if (!window.confirm(`Ištrinti naujieną „${article.title}“?`)) {
        return;
    }

    try {
        await apiRequest(`articles/${article.id}`, { method: 'DELETE' });
        await loadFeed();
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

// ---------- Organizacijos nustatymai ----------

async function loadSettings() {
    try {
        const settings = await apiRequest('organization/settings');
        minImportanceInput.value = settings.minImportanceScore;
    } catch (error) {
        showMessage(settingsMessage, error.message, 'error');
    }
}

async function saveSettings(event) {
    event.preventDefault();
    hideMessage(settingsMessage);

    try {
        // Ribas (1–10) tikrina serveris ir grąžina lietuvišką pranešimą; čia tik atmetami ne sveikieji skaičiai
        const value = Number(minImportanceInput.value);
        await apiRequest('organization/settings', {
            method: 'PUT',
            body: { minImportanceScore: Number.isInteger(value) ? value : 0 }
        });
        showMessage(settingsMessage, 'Nustatymas išsaugotas.', 'success');

        // Juosta perkraunama, kad iš karto būtų matyti nustatymo poveikis
        await loadFeed();
    } catch (error) {
        showMessage(settingsMessage, error.message, 'error');
    }
}

openAddDialogButton.addEventListener('click', () => addDialog.showModal());
document.getElementById('close-add-dialog').addEventListener('click', () => addDialog.close());
settingsForm.addEventListener('submit', saveSettings);

currentUser = await initHeader();

if (currentUser) {
    // Mygtukai slepiami tik patogumui – teises vis tiek tikrina serveris
    const admin = isAdmin(currentUser);
    openAddDialogButton.hidden = !admin;
    settingsSubmit.hidden = !admin;
    minImportanceInput.disabled = !admin;

    await Promise.all([loadCompanies(), loadSettings(), loadFeed()]);
}
