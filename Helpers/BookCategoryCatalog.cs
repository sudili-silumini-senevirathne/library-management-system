namespace LibraryManagementEF.Helpers
{
    public static class BookCategoryCatalog
    {
        public static IReadOnlyList<string> All { get; } = new List<string>
        {
            "Fiction",
            "Fantasy",
            "Science Fiction",
            "Mystery & Thriller",
            "Romance",
            "Horror",
            "Adventure",
            "Children & Young Adult",
            "Biography & Autobiography",
            "History",
            "Science",
            "Technology & Computing",
            "Mathematics",
            "Medicine & Health",
            "Business & Economics",
            "Education & Textbooks",
            "Religion & Philosophy",
            "Art, Music & Culture",
            "Law, Politics & Social Sciences",
            "Travel, Cooking & Lifestyle",
            "Other / General"
        };

        private static readonly IReadOnlyDictionary<string, string> LegacyAliases =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Novel"] = "Fiction",
                ["Novels"] = "Fiction",
                ["Programming"] = "Technology & Computing",
                ["Technology"] = "Technology & Computing",
                ["Computing"] = "Technology & Computing",
                ["Computer Science"] = "Technology & Computing",
                ["Business"] = "Business & Economics",
                ["Economics"] = "Business & Economics",
                ["Biography"] = "Biography & Autobiography",
                ["Autobiography"] = "Biography & Autobiography",
                ["Medicine"] = "Medicine & Health",
                ["Health"] = "Medicine & Health",
                ["Education"] = "Education & Textbooks",
                ["Textbook"] = "Education & Textbooks",
                ["Textbooks"] = "Education & Textbooks",
                ["Religion"] = "Religion & Philosophy",
                ["Philosophy"] = "Religion & Philosophy",
                ["Art"] = "Art, Music & Culture",
                ["Music"] = "Art, Music & Culture",
                ["Law"] = "Law, Politics & Social Sciences",
                ["Politics"] = "Law, Politics & Social Sciences",
                ["Social Science"] = "Law, Politics & Social Sciences",
                ["Social Sciences"] = "Law, Politics & Social Sciences",
                ["Travel"] = "Travel, Cooking & Lifestyle",
                ["Cooking"] = "Travel, Cooking & Lifestyle",
                ["Lifestyle"] = "Travel, Cooking & Lifestyle",
                ["General"] = "Other / General",
                ["Other"] = "Other / General"
            };

        private static readonly IReadOnlyList<CategoryRule> Rules = new List<CategoryRule>
        {
            new("Science Fiction", new[] { "science fiction", "sci-fi", "sci fi", "space opera", "cyberpunk", "dystopian", "alien invasion", "time travel fiction" }),
            new("Fantasy", new[] { "fantasy", "magic", "magical", "wizard", "witch", "dragons", "mythical creatures", "epic fantasy", "urban fantasy" }),
            new("Mystery & Thriller", new[] { "mystery", "detective", "thriller", "crime fiction", "suspense", "espionage", "spy fiction", "murder investigation" }),
            new("Romance", new[] { "romance", "love stories", "romantic fiction" }),
            new("Horror", new[] { "horror", "ghost stories", "supernatural fiction", "vampire fiction", "zombie fiction" }),
            new("Adventure", new[] { "adventure", "adventure stories", "survival fiction", "sea stories", "pirates" }),
            new("Children & Young Adult", new[] { "juvenile", "children", "children's", "young adult", "teen fiction", "picture books", "juvenile literature" }),
            new("Biography & Autobiography", new[] { "biography", "autobiography", "memoir", "personal narratives", "diaries", "life story" }),
            new("Technology & Computing", new[] { "computer", "computing", "programming", "software", "information technology", "artificial intelligence", "machine learning", "data science", "cybersecurity", "internet", "engineering", "electronics", "robotics" }),
            new("Mathematics", new[] { "mathematics", "math", "algebra", "geometry", "calculus", "statistics", "probability", "trigonometry", "arithmetic" }),
            new("Medicine & Health", new[] { "medicine", "medical", "health", "anatomy", "physiology", "nursing", "pharmacology", "disease", "nutrition", "mental health", "public health" }),
            new("Business & Economics", new[] { "business", "economics", "finance", "accounting", "management", "marketing", "entrepreneurship", "commerce", "investing", "leadership" }),
            new("Education & Textbooks", new[] { "education", "textbook", "textbooks", "study guides", "teaching", "curriculum", "schools", "school textbooks", "examinations" }),
            new("Religion & Philosophy", new[] { "religion", "religious", "philosophy", "theology", "spirituality", "bible", "buddhism", "hinduism", "islam", "christianity", "ethics" }),
            new("Art, Music & Culture", new[] { "art", "arts", "music", "painting", "drawing", "photography", "architecture", "theater", "theatre", "dance", "cinema", "film", "culture", "cultural studies" }),
            new("Law, Politics & Social Sciences", new[] { "law", "legal", "politics", "political science", "government", "sociology", "anthropology", "social science", "social sciences", "criminology", "international relations", "public policy" }),
            new("Travel, Cooking & Lifestyle", new[] { "travel", "tourism", "cooking", "cookbook", "cookbooks", "recipes", "food", "gardening", "home improvement", "crafts", "fashion", "lifestyle", "self-help", "personal development", "sports", "fitness" }),
            new("History", new[] { "history", "historical studies", "world history", "military history", "ancient history", "modern history" }),
            new("Science", new[] { "science", "physics", "chemistry", "biology", "astronomy", "geology", "ecology", "botany", "zoology", "environmental science", "natural history" }),
            new("Fiction", new[] { "fiction", "novel", "novels", "short stories", "literary fiction", "historical fiction", "classics" })
        };

        public static bool IsKnown(string? category)
        {
            if (string.IsNullOrWhiteSpace(category))
                return false;

            return All.Any(x => string.Equals(x, category.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public static string Normalize(string? category)
        {
            if (string.IsNullOrWhiteSpace(category))
                return "Other / General";

            var value = category.Trim();

            var exact = All.FirstOrDefault(x =>
                string.Equals(x, value, StringComparison.OrdinalIgnoreCase));

            if (exact != null)
                return exact;

            if (LegacyAliases.TryGetValue(value, out var alias))
                return alias;

            return Classify(new[] { value });
        }

        public static string Classify(IEnumerable<string>? subjects, string? title = null)
        {
            var subjectPhrases = (subjects ?? Enumerable.Empty<string>())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Select(x => x.Trim().ToLowerInvariant())
                .Distinct()
                .Take(100)
                .ToList();

            var titlePhrase = string.IsNullOrWhiteSpace(title)
                ? null
                : title.Trim().ToLowerInvariant();

            if (subjectPhrases.Count == 0 && titlePhrase == null)
                return "Other / General";

            string bestCategory = "Other / General";
            int bestScore = 0;

            // Score all matching subjects instead of returning the first match.
            // Open Library can attach a few noisy subjects to a work; scoring lets
            // several strong Fantasy/Mystery/etc. subjects beat one stray tag.
            foreach (var rule in Rules)
            {
                int score = 0;

                foreach (var phrase in subjectPhrases)
                {
                    foreach (var keyword in rule.Keywords)
                    {
                        if (!ContainsKeyword(phrase, keyword))
                            continue;

                        score += string.Equals(
                            phrase,
                            keyword,
                            StringComparison.OrdinalIgnoreCase)
                            ? 3
                            : 1;

                        break;
                    }
                }

                if (titlePhrase != null &&
                    rule.Keywords.Any(keyword => ContainsKeyword(titlePhrase, keyword)))
                {
                    score += 2;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestCategory = rule.Category;
                }
            }

            return bestCategory;
        }

        private static bool ContainsKeyword(string phrase, string keyword)
        {
            if (string.IsNullOrWhiteSpace(phrase) ||
                string.IsNullOrWhiteSpace(keyword))
            {
                return false;
            }

            // Multi-word phrases such as "science fiction" can be matched
            // directly. Single words use boundaries so "art" does not match
            // "artificial" and create a false Art category.
            if (keyword.Any(char.IsWhiteSpace) || keyword.Contains('-'))
            {
                return phrase.Contains(keyword, StringComparison.OrdinalIgnoreCase);
            }

            int start = 0;

            while (start < phrase.Length)
            {
                int index = phrase.IndexOf(
                    keyword,
                    start,
                    StringComparison.OrdinalIgnoreCase);

                if (index < 0)
                    return false;

                bool leftBoundary =
                    index == 0 || !char.IsLetterOrDigit(phrase[index - 1]);

                int end = index + keyword.Length;
                bool rightBoundary =
                    end == phrase.Length || !char.IsLetterOrDigit(phrase[end]);

                if (leftBoundary && rightBoundary)
                    return true;

                start = index + 1;
            }

            return false;
        }

        public static Dictionary<string, int> CreateCounts(IEnumerable<string?> categories)
        {
            var result = All.ToDictionary(category => category, _ => 0, StringComparer.OrdinalIgnoreCase);

            foreach (var category in categories)
            {
                var normalized = Normalize(category);
                result[normalized]++;
            }

            return result;
        }

        private sealed record CategoryRule(string Category, IReadOnlyList<string> Keywords);
    }
}
