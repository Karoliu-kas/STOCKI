namespace Stocki.Services.SampleData;

/// <summary>
/// Išgalvotos naujienos demonstracijai. Jos neatspindi realių įvykių.
/// </summary>
internal static class SampleArticles
{
    public static readonly IReadOnlyList<SampleArticle> All =
    [
        new("Apple", "apple-services-growth",
            "Apple shares edge higher as services revenue keeps growing",
            "Apple's services business, including the App Store and subscriptions, continued to grow in the latest quarter, helping to offset slower hardware sales.",
            "Analysts said the steady growth of recurring services revenue makes the company less dependent on iPhone sales cycles.",
            HoursAgo: 2),
        new("Apple", "apple-short-note",
            "Apple stock: quick note",
            "Apple shares were flat.",
            null,
            HoursAgo: 3),
        new("Apple", "apple-supply-chain",
            "Apple faces supply chain questions ahead of holiday season",
            "Reports suggest Apple is working with suppliers to secure enough components for the holiday quarter, as investors watch for possible delays.",
            "Some analysts warned that any shortage could shift sales into the following quarter, while others expect only a minor impact.",
            HoursAgo: 20),

        new("Microsoft", "microsoft-cloud-demand",
            "Microsoft cloud demand stays strong as AI spending rises",
            "Microsoft reported continued demand for its Azure cloud platform, driven by companies investing in artificial intelligence tools.",
            "Investors are watching whether the high spending on data centers will translate into long-term profit growth.",
            HoursAgo: 4),
        new("Microsoft", "microsoft-gaming-update",
            "Microsoft shares little changed after gaming division update",
            "Microsoft gave an update on its gaming division, saying subscription numbers were stable but hardware sales declined.",
            "The gaming segment is a small part of total revenue, so analysts expect a limited effect on the stock.",
            HoursAgo: 30),

        new("Nvidia", "nvidia-chip-demand",
            "Nvidia stock rises on continued demand for AI chips",
            "Nvidia shares gained after several large technology companies confirmed plans to keep buying its data center chips.",
            "The company remains the main supplier of processors used to train AI models, although competition is increasing.",
            HoursAgo: 1),
        new("Nvidia", "nvidia-export-rules",
            "Nvidia investors weigh impact of new export rules",
            "New export restrictions could limit Nvidia's sales of advanced chips to some countries, according to industry analysts.",
            "The company said it is reviewing the rules and expects to comply while serving customers in other markets.",
            HoursAgo: 26),

        new("Tesla", "tesla-deliveries",
            "Tesla shares fall after quarterly deliveries miss expectations",
            "Tesla delivered fewer vehicles than analysts had expected in the last quarter, as competition in the electric car market grows.",
            "The company pointed to factory upgrades and price changes as reasons for the lower numbers.",
            HoursAgo: 5),

        new("Amazon", "amazon-cloud-retail",
            "Amazon stock climbs as cloud and advertising units grow",
            "Amazon's cloud computing and advertising businesses both grew faster than its online store, improving overall profitability.",
            "Analysts noted that these higher-margin segments now generate a large share of the company's operating income.",
            HoursAgo: 6),

        new("Alphabet", "alphabet-search-ai",
            "Alphabet shares steady as Google adds AI features to search",
            "Google's parent company Alphabet is adding more AI-generated answers to its search engine while trying to protect advertising revenue.",
            "Investors are watching whether the new features change how often users click on ads.",
            HoursAgo: 7),

        new("Meta", "meta-ad-revenue",
            "Meta stock gains on strong advertising revenue",
            "Meta Platforms reported higher advertising revenue across Facebook and Instagram, beating analyst expectations.",
            "The company also said it will keep investing heavily in AI and virtual reality, which some investors see as a risk.",
            HoursAgo: 8),

        new("AMD", "amd-data-center",
            "AMD shares rise as data center chip sales grow",
            "AMD reported strong growth in its data center segment, as more customers choose its processors for servers and AI workloads.",
            "The company is trying to win market share from larger competitors in the AI chip market.",
            HoursAgo: 9),

        new("Intel", "intel-restructuring",
            "Intel stock under pressure as restructuring continues",
            "Intel announced further cost cuts as part of its plan to return to growth and catch up with competitors in chip manufacturing.",
            "Analysts said the turnaround could take several years, and the stock may remain volatile in the meantime.",
            HoursAgo: 10),

        new("Rivian", "rivian-production",
            "Rivian shares jump after production target is confirmed",
            "Rivian confirmed its yearly production target for electric trucks and vans, easing investor concerns about manufacturing problems.",
            "The company still loses money on each vehicle, so investors are watching its path to profitability.",
            HoursAgo: 11)
    ];
}
