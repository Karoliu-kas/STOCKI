import { createElement } from './dom.js';

const SENTIMENT_LABELS = {
    Positive: 'Teigiama',
    Neutral: 'Neutrali',
    Negative: 'Neigiama'
};

export function createArticleCard(article, { showCompany = false, onDelete } = {}) {
    const sentimentClass = `badge badge--${article.sentiment.toLowerCase()}`;
    const meta = [
        showCompany ? article.companyName : null,
        article.sourceName,
        formatDate(article.publishedAt)
    ].filter(Boolean).join(' · ');

    const badges = createElement('div', { className: 'article__badges' }, [
        createElement('span', { className: sentimentClass, text: SENTIMENT_LABELS[article.sentiment] }),
        createElement('span', { className: 'badge', text: `Svarba: ${article.importanceScore}/10` })
    ]);

    if (onDelete) {
        const deleteButton = createElement('button', {
            className: 'link-button article__delete',
            text: 'Ištrinti',
            attributes: { type: 'button' }
        });
        deleteButton.addEventListener('click', () => onDelete(article));
        badges.append(deleteButton);
    }

    return createElement('li', { className: 'card article' }, [
        createElement('h3', { className: 'article__title' }, [createSourceLink(article)]),
        createElement('p', { className: 'muted article__meta', text: meta }),
        createElement('p', { className: 'article__summary', text: article.summary }),
        badges
    ]);
}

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
