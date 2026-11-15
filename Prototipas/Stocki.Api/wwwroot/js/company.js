import { apiRequest } from './api.js';
import { createElement, showMessage, hideMessage } from './dom.js';
import { initHeader } from './layout.js';

const SENTIMENT_LABELS = {
    Positive: 'Teigiama',
    Neutral: 'Neutrali',
    Negative: 'Neigiama'
};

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

    if (!competitor.isFollowed) {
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

function setLoading(isLoading) {
    refreshButton.disabled = isLoading;
    loading.hidden = !isLoading;
}

function renderArticles(articles) {
    articleList.replaceChildren(...articles.map(createArticleCard));
    emptyState.hidden = articles.length > 0;
}

function createArticleCard(article) {
    const sentimentClass = `badge badge--${article.sentiment.toLowerCase()}`;
    const meta = [article.sourceName, formatDate(article.publishedAt)].filter(Boolean).join(' · ');

    return createElement('li', { className: 'card article' }, [
        createElement('h3', { className: 'article__title' }, [createSourceLink(article)]),
        createElement('p', { className: 'muted article__meta', text: meta }),
        createElement('p', { className: 'article__summary', text: article.summary }),
        createElement('div', { className: 'article__badges' }, [
            createElement('span', { className: sentimentClass, text: SENTIMENT_LABELS[article.sentiment] }),
            createElement('span', { className: 'badge', text: `Svarba: ${article.importanceScore}/10` })
        ])
    ]);
}

// Nuoroda kuriama tik http(s) adresams, kad nebūtų galima įterpti "javascript:" nuorodos
function createSourceLink(article) {
    const isSafeUrl = /^https?:\/\//i.test(article.url);

    return isSafeUrl
        ? createElement('a', {
            text: article.title,
            attributes: { href: article.url, target: '_blank', rel: 'noopener noreferrer' }
        })
        : createElement('span', { text: article.title });
}

function formatDate(isoDate) {
    return new Date(isoDate).toLocaleString('lt-LT', { dateStyle: 'medium', timeStyle: 'short' });
}

if (!Number.isInteger(companyId) || companyId <= 0) {
    window.location.href = '/dashboard.html';
} else if (await initHeader()) {
    refreshButton.addEventListener('click', refreshNews);
    await loadPage();
}
