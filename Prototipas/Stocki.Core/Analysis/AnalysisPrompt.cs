using Stocki.Core.Models;

namespace Stocki.Core.Analysis;

public static class AnalysisPrompt
{
    public static string Build(NewsItem item, string companyName) =>
        $$"""
        You are a financial news assistant for beginner investors.
        Analyze the news article below about the company "{{companyName}}".

        Rules:
        - Use ONLY the information in the article. Do not invent facts, numbers or quotes.
        - Every number in the summary must appear in the article text. If unsure, write the summary without numbers.
        - "summary": 2-3 short sentences in Lithuanian, understandable for a beginner investor.
        - "sentiment": exactly one of "Positive", "Neutral", "Negative" – the tone of the news for the company's investors.
        - "importance": an integer from {{NewsAnalysis.MinImportanceScore}} to {{NewsAnalysis.MaxImportanceScore}} – how important this news is for a beginner investor in "{{companyName}}".
          If the article is not really about the company as a business, use {{NewsAnalysis.MinImportanceScore}}.

        Respond with JSON only, in exactly this format:
        {"summary": "...", "sentiment": "Positive", "importance": 5}

        Article:
        Title: {{item.Title}}
        Description: {{item.Description}}
        Content: {{item.Content}}
        """;
}
