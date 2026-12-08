import { apiRequest } from './api.js';
import { createArticleCard } from './articles.js';
import { createElement, showMessage, hideMessage } from './dom.js';
import { initHeader, isAdmin } from './layout.js';

const MESSAGE_TYPES = {
    Updated: 'success',
    NoNewArticles: 'info',
    RecentlyRefreshed: 'info',
    SourceUnavailable: 'error',
    SourceRateLimited: 'error',
    AnalysisFailed: 'error'
};

const companyId = Number(new URLSearchParams(window.location.search).get('id'));

const companyName = document.getElementById('company-name');
const companyTicker = document.getElementById('company-ticker');
const refreshButton = document.getElementById('refresh-button');
const loading = document.getElementById('loading');
const pageMessage = document.getElementById('page-message');
const articleList = document.getElementById('article-list');
const emptyState = document.getElementById('empty-state');
const competitorsSection = document.getElementById('competitors');
const competitorList = document.getElementById('competitor-list');

let currentUser = null;

async function loadPage() {
    try {
        const [company, articles] = await Promise.all([
            apiRequest(`companies/${companyId}`),
            apiRequest(`companies/${companyId}/articles`)
        ]);

        renderCompany(company);
        renderArticles(articles);
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

function renderCompany(company) {
    companyName.textContent = company.name;
    companyTicker.textContent = company.ticker;
    document.title = `${company.name} – Stocki`;

    // Atnaujinti gali tik administratorius ir tik organizacijos sekamą įmonę (tą patį tikrina serveris)
    refreshButton.hidden = !(isAdmin(currentUser) && company.isFollowed);

    competitorList.replaceChildren(...company.competitors.map(createCompetitorItem));
    competitorsSection.hidden = company.competitors.length === 0;
}

function createCompetitorItem(competitor) {
    const item = createElement('li', { className: 'competitor' }, [
        createElement('a', { attributes: { href: `/company.html?id=${competitor.id}` } }, [
            createElement('span', { text: competitor.name }),
            createElement('span', { className: 'ticker', text: ` ${competitor.ticker}` })
        ])
    ]);

    if (!competitor.isFollowed && isAdmin(currentUser)) {
        const followButton = createElement('button', {
            className: 'link-button',
            text: '+ Sekti',
            attributes: { type: 'button' }
        });
        followButton.addEventListener('click', () => followCompetitor(competitor.id));
        item.append(followButton);
    }

    return item;
}

async function followCompetitor(competitorId) {
    try {
        await apiRequest(`companies/${competitorId}/follow`, { method: 'PUT' });
        renderCompany(await apiRequest(`companies/${companyId}`));
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

async function refreshNews() {
    setLoading(true);
    hideMessage(pageMessage);

    try {
        const result = await apiRequest(`companies/${companyId}/articles/refresh`, { method: 'POST' });
        renderArticles(result.articles);
        showMessage(pageMessage, result.message, MESSAGE_TYPES[result.status] ?? 'info');
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    } finally {
        setLoading(false);
    }
}

async function deleteArticle(article) {
    if (!window.confirm(`Ištrinti naujieną „${article.title}“?`)) {
        return;
    }

    try {
        await apiRequest(`articles/${article.id}`, { method: 'DELETE' });
        renderArticles(await apiRequest(`companies/${companyId}/articles`));
        showMessage(pageMessage, 'Naujiena ištrinta.', 'success');
    } catch (error) {
        showMessage(pageMessage, error.message, 'error');
    }
}

function setLoading(isLoading) {
    refreshButton.disabled = isLoading;
    loading.hidden = !isLoading;
}

function renderArticles(articles) {
    const options = { onDelete: isAdmin(currentUser) ? deleteArticle : undefined };

    articleList.replaceChildren(...articles.map(article => createArticleCard(article, options)));
    emptyState.hidden = articles.length > 0;
}

if (!Number.isInteger(companyId) || companyId <= 0) {
    window.location.href = '/dashboard.html';
} else {
    currentUser = await initHeader();

    if (currentUser) {
        refreshButton.addEventListener('click', refreshNews);
        await loadPage();
    }
}
