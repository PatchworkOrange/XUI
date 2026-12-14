namespace XUI.Search;

/// <summary>
/// Built-in metasearch catalog: categories ordered by task (general web → AI →
/// media → discussion → reading → technical → places → network tools), each with
/// its top engines. Shopping is deliberately excluded.
/// </summary>
public static class SearchEngineCatalog
{
    public static IReadOnlyList<SearchCategory> Categories
 { get; } =
    [
        new(SearchCategory.Web, "Web", "General web search across the major engines"),
        new(SearchCategory.Ai, "AI Answers", "AI answer engines (some may require sign-in)"),
        new(SearchCategory.Images, "Images", "Image search engines"),
        new(SearchCategory.Videos, "Videos", "Video search (YouTube, Vimeo, ...)"),
        new(SearchCategory.News, "News", "News search and editions"),
        new(SearchCategory.Forums, "Forums & Q&A", "Communities, forums and question/answer sites"),
        new(SearchCategory.Books, "Books", "Book catalogs and ebook libraries"),
        new(SearchCategory.Documents, "Documents & PDFs", "PDFs, slides and documents (filetype:pdf appended to supporting engines)"),
        new(SearchCategory.Academic, "Academic & Papers", "Scholarly search: papers, preprints, journals"),
        new(SearchCategory.SourceCode, "Source Code", "Code search across GitHub/GitLab and grep services"),
        new(SearchCategory.Files, "Files", "Downloadable files and software archives"),
        new(SearchCategory.Maps, "Maps & Places", "Map and place search"),
        new(SearchCategory.Torrents, "Torrents", "Torrent indexes — for legal/public-domain torrents (Linux ISOs, open source) only"),
        new(SearchCategory.Domain, "Domain & DNS", "WHOIS, DNS, certificates and domain intelligence (enter a host name)"),
        new(SearchCategory.Filetypes, "Filetype Finder", "Search the web restricted to a file extension (pick a filetype above)"),
        new(SearchCategory.Jobs, "Jobs", "Job boards"),
    ];

    private const string GoogleWeb = "https://www.google.{tld}/search?q={q}&hl={hl}&gl={gl}&num=20";
    private const string BingWeb = "https://www.bing.com/search?q={q}&cc={cc}&setlang={setlang}&count=20";
    private const string DdgWeb = "https://duckduckgo.com/?q={q}&kl={ddgkp}&ia=web";

    public static IReadOnlyList<SearchEngine> Engines
 { get; } =
    [
        // -------------------------------------------------------------- Web
        new("google", "Google", SearchCategory.Web, GoogleWeb, DefaultEnabled: true, SupportsFiletype: true, SupportsSite: true),
        new("bing", "Bing", SearchCategory.Web, BingWeb, DefaultEnabled: true, SupportsFiletype: true, SupportsSite: true),
        new(
            "duckduckgo",
            "DuckDuckGo",
            SearchCategory.Web,
            DdgWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true,
            Note: "Privacy-focused, no tracking"),
        new(
            "brave",
            "Brave Search",
            SearchCategory.Web,
            "https://search.brave.com/search?q={q}&country={cc}&source=web",
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new("yandex", "Yandex", SearchCategory.Web, "https://yandex.com/search/?text={q}", Note: "Strong for Russian/CIS results"),
        new("baidu", "Baidu", SearchCategory.Web, "https://www.baidu.com/s?wd={q}&ie=utf-8", Note: "Chinese-language web"),
        new("ecosia", "Ecosia", SearchCategory.Web, "https://www.ecosia.org/search?q={q}", Note: "Tree-planting search engine"),
        new(
            "startpage",
            "Startpage",
            SearchCategory.Web,
            "https://www.startpage.com/sp/search?query={q}",
            Note: "Anonymous Google results"),
        new(
            "mojeek",
            "Mojeek",
            SearchCategory.Web,
            "https://www.mojeek.com/search?q={q}",
            SupportsFiletype: true,
            SupportsSite: true,
            Note: "Independent crawler"),
        new("qwant", "Qwant", SearchCategory.Web, "https://www.qwant.com/?q={q}&t=web"),
        new("seznam", "Seznam", SearchCategory.Web, "https://search.seznam.cz/?q={q}", Note: "Czech search engine"),
        new("kagi", "Kagi", SearchCategory.Web, "https://kagi.com/search?q={q}", Note: "Paid, ad-free"),

        // -------------------------------------------------------------- AI
        new(
            "perplexity",
            "Perplexity",
            SearchCategory.Ai,
            "https://www.perplexity.ai/search?q={q}",
            DefaultEnabled: true,
            Note: "AI answer engine with citations"),
        new(
            "copilot",
            "Microsoft Copilot",
            SearchCategory.Ai,
            "https://copilot.microsoft.com/?q={q}",
            DefaultEnabled: true,
            Note: "May require sign-in"),
        new(
            "chatgpt",
            "ChatGPT Search",
            SearchCategory.Ai,
            "https://chatgpt.com/?q={q}",
            Note: "May require sign-in; uses Search mode where available"),
        new("youcom", "You.com", SearchCategory.Ai, "https://you.com/search?q={q}"),
        new("phind", "Phind", SearchCategory.Ai, "https://www.phind.com/search?q={q}", Note: "Developer-oriented answers"),
        new(
            "google-ai",
            "Google AI Mode",
            SearchCategory.Ai,
            "https://www.google.{tld}/search?q={q}&udm=50&hl={hl}&gl={gl}",
            Note: "Rollout varies by region"),
        new("gemini", "Google Gemini", SearchCategory.Ai, "https://gemini.google.com/app?q={q}", Note: "May require sign-in"),

        // -------------------------------------------------------------- Images
        new(
            "google-images",
            "Google Images",
            SearchCategory.Images,
            "https://www.google.{tld}/search?tbm=isch&q={q}&hl={hl}&gl={gl}",
            DefaultEnabled: true),
        new(
            "bing-images",
            "Bing Images",
            SearchCategory.Images,
            "https://www.bing.com/images/search?q={q}&cc={cc}&setlang={setlang}",
            DefaultEnabled: true),
        new(
            "duckduckgo-images",
            "DuckDuckGo Images",
            SearchCategory.Images,
            "https://duckduckgo.com/?q={q}&kl={ddgkp}&iax=images&ia=images",
            DefaultEnabled: true),
        new("brave-images", "Brave Images", SearchCategory.Images, "https://search.brave.com/images?q={q}&country={cc}"),
        new("yandex-images", "Yandex Images", SearchCategory.Images, "https://yandex.com/images/search?text={q}"),
        new("pinterest", "Pinterest", SearchCategory.Images, "https://www.pinterest.com/search/pins/?q={q}"),

        // -------------------------------------------------------------- Videos
        new("youtube", "YouTube", SearchCategory.Videos, "https://www.youtube.com/results?search_query={q}", DefaultEnabled: true),
        new(
            "google-videos",
            "Google Videos",
            SearchCategory.Videos,
            "https://www.google.{tld}/search?tbm=vid&q={q}&hl={hl}&gl={gl}",
            DefaultEnabled: true),
        new(
            "bing-videos",
            "Bing Videos",
            SearchCategory.Videos,
            "https://www.bing.com/videos/search?q={q}&cc={cc}&setlang={setlang}",
            DefaultEnabled: true),
        new(
            "duckduckgo-videos",
            "DuckDuckGo Videos",
            SearchCategory.Videos,
            "https://duckduckgo.com/?q={q}&kl={ddgkp}&iax=videos&ia=videos"),
        new("brave-videos", "Brave Videos", SearchCategory.Videos, "https://search.brave.com/videos?q={q}&country={cc}"),
        new("vimeo", "Vimeo", SearchCategory.Videos, "https://vimeo.com/search?q={q}"),
        new("dailymotion", "Dailymotion", SearchCategory.Videos, "https://www.dailymotion.com/search/{pathq}"),
        new("bilibili", "Bilibili", SearchCategory.Videos, "https://search.bilibili.com/all?keyword={q}", Note: "Chinese video community"),

        // -------------------------------------------------------------- News
        new(
            "google-news",
            "Google News",
            SearchCategory.News,
            "https://news.google.com/search?q={q}&hl={hl}&gl={gl}&ceid={ceid}",
            DefaultEnabled: true),
        new(
            "bing-news",
            "Bing News",
            SearchCategory.News,
            "https://www.bing.com/news/search?q={q}&cc={cc}&setlang={setlang}",
            DefaultEnabled: true),
        new(
            "duckduckgo-news",
            "DuckDuckGo News",
            SearchCategory.News,
            "https://duckduckgo.com/?q={q}&kl={ddgkp}&ia=news",
            DefaultEnabled: true),
        new("brave-news", "Brave News", SearchCategory.News, "https://search.brave.com/news?q={q}&country={cc}"),
        new("yahoo-news", "Yahoo News", SearchCategory.News, "https://news.search.yahoo.com/search?p={qplus}"),
        new("bbc-news", "BBC Search", SearchCategory.News, "https://www.bbc.com/search?q={q}"),
        new("ap-news", "AP News Search", SearchCategory.News, "https://apnews.com/search?q={q}"),

        // -------------------------------------------------------------- Forums & Q&A
        new("reddit", "Reddit", SearchCategory.Forums, "https://www.reddit.com/search/?q={q}", DefaultEnabled: true),
        new("stackoverflow", "Stack Overflow", SearchCategory.Forums, "https://stackoverflow.com/search?q={q}", DefaultEnabled: true),
        new("stackexchange", "Stack Exchange", SearchCategory.Forums, "https://stackexchange.com/search?q={q}", DefaultEnabled: true),
        new("hackernews", "Hacker News", SearchCategory.Forums, "https://hn.algolia.com/?q={q}", Note: "hacker news archive search"),
        new("quora", "Quora", SearchCategory.Forums, "https://www.quora.com/search?q={q}"),
        new("lobsters", "Lobsters", SearchCategory.Forums, "https://lobste.rs/search?q={q}", Note: "Small tech community"),

        // -------------------------------------------------------------- Books
        new("google-books", "Google Books", SearchCategory.Books, "https://books.google.{tld}/books?q={q}&hl={hl}", DefaultEnabled: true),
        new("openlibrary", "Open Library", SearchCategory.Books, "https://openlibrary.org/search?q={q}", DefaultEnabled: true),
        new(
            "archive-texts",
            "Internet Archive (texts)",
            SearchCategory.Books,
            "https://archive.org/search?query={q}",
            DefaultEnabled: true),
        new("goodreads", "Goodreads", SearchCategory.Books, "https://www.goodreads.com/search?q={q}"),
        new(
            "gutenberg",
            "Project Gutenberg",
            SearchCategory.Books,
            "https://www.gutenberg.org/ebooks/search/?query={q}",
            Note: "Free public-domain ebooks"),

        // -------------------------------------------------------------- Documents & PDFs
        new(
            "google-docs",
            "Google (PDF)",
            SearchCategory.Documents,
            GoogleWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new("bing-docs", "Bing (PDF)", SearchCategory.Documents, BingWeb, DefaultEnabled: true, SupportsFiletype: true, SupportsSite: true),
        new(
            "duckduckgo-docs",
            "DuckDuckGo (PDF)",
            SearchCategory.Documents,
            DdgWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new("slideshare", "SlideShare", SearchCategory.Documents, "https://www.slideshare.net/search/slideshow?q={q}"),
        new("scribd", "Scribd", SearchCategory.Documents, "https://www.scribd.com/search?content_type=documents&query={q}"),
        new("issuu", "Issuu", SearchCategory.Documents, "https://issuu.com/search?q={q}"),

        // -------------------------------------------------------------- Academic
        new(
            "scholar",
            "Google Scholar",
            SearchCategory.Academic,
            "https://scholar.google.com/scholar?q={q}&hl={hl}",
            DefaultEnabled: true,
            SupportsSite: true),
        new(
            "semanticscholar",
            "Semantic Scholar",
            SearchCategory.Academic,
            "https://www.semanticscholar.org/search?q={q}&sort=relevance",
            DefaultEnabled: true),
        new(
            "pubmed",
            "PubMed",
            SearchCategory.Academic,
            "https://pubmed.ncbi.nlm.nih.gov/?term={q}",
            DefaultEnabled: true,
            Note: "Biomedical literature"),
        new(
            "arxiv",
            "arXiv (API)",
            SearchCategory.Academic,
            "https://export.arxiv.org/api/query?search_query=all:{q}&start=0&max_results=20",
            Note: "Raw arXiv API XML"),
        new("core", "CORE", SearchCategory.Academic, "https://core.ac.uk/search?q={q}", Note: "Open-access research papers"),
        new(
            "base",
            "BASE Search",
            SearchCategory.Academic,
            "https://www.base-search.net/Search/Results?lookfor={qplus}&type=all",
            Note: "Bielefeld academic search engine"),
        new("doaj", "DOAJ", SearchCategory.Academic, "https://doaj.org/search/articles?q={q}", Note: "Open-access journals"),

        // -------------------------------------------------------------- Source Code
        new(
            "github",
            "GitHub (repos)",
            SearchCategory.SourceCode,
            "https://github.com/search?q={q}&type=repositories",
            DefaultEnabled: true),
        new(
            "github-code",
            "GitHub (code)",
            SearchCategory.SourceCode,
            "https://github.com/search?q={q}&type=code",
            Note: "Code search; may require sign-in"),
        new(
            "grepapp",
            "grep.app",
            SearchCategory.SourceCode,
            "https://grep.app/search?q={q}",
            DefaultEnabled: true,
            Note: "Regex code search across public repos"),
        new("gitlab", "GitLab", SearchCategory.SourceCode, "https://gitlab.com/search?search={q}"),
        new("sourcegraph", "Sourcegraph", SearchCategory.SourceCode, "https://sourcegraph.com/search?q={q}", Note: "Public code search"),
        new("searchcode", "searchcode", SearchCategory.SourceCode, "https://searchcode.com/?q={q}"),
        new("bitbucket", "Bitbucket", SearchCategory.SourceCode, "https://bitbucket.org/repo/all?name={q}"),

        // -------------------------------------------------------------- Files
        new(
            "archive-org",
            "Internet Archive",
            SearchCategory.Files,
            "https://archive.org/search?query={q}",
            DefaultEnabled: true,
            Note: "Books, media, software and more"),
        new(
            "google-files",
            "Google (files)",
            SearchCategory.Files,
            GoogleWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new("bing-files", "Bing (files)", SearchCategory.Files, BingWeb, DefaultEnabled: true, SupportsFiletype: true, SupportsSite: true),
        new("duckduckgo-files", "DuckDuckGo (files)", SearchCategory.Files, DdgWeb, SupportsFiletype: true, SupportsSite: true),
        new(
            "downloadcom",
            "Download.com",
            SearchCategory.Files,
            "https://download.cnet.com/search/?q={q}",
            Note: "Windows/Mac software downloads"),

        // -------------------------------------------------------------- Maps
        new("google-maps", "Google Maps", SearchCategory.Maps, "https://www.google.{tld}/maps/search/{pathq}", DefaultEnabled: true),
        new("bing-maps", "Bing Maps", SearchCategory.Maps, "https://www.bing.com/maps?q={q}&cc={cc}", DefaultEnabled: true),
        new("osm", "OpenStreetMap", SearchCategory.Maps, "https://www.openstreetmap.org/search?query={q}", DefaultEnabled: true),
        new("duckduckgo-maps", "DuckDuckGo Maps", SearchCategory.Maps, "https://duckduckgo.com/?q={q}&kl={ddgkp}&iaxm=maps"),
        new("apple-maps", "Apple Maps", SearchCategory.Maps, "https://maps.apple.com/?q={q}"),
        new("yandex-maps", "Yandex Maps", SearchCategory.Maps, "https://yandex.com/maps/?text={q}"),
        new("here-maps", "HERE WeGo", SearchCategory.Maps, "https://wego.here.com/search/{pathq}"),

        // -------------------------------------------------------------- Torrents
        new(
            "knaben",
            "Knaben (meta)",
            SearchCategory.Torrents,
            "https://knaben.org/search/?q={q}",
            DefaultEnabled: true,
            Note: "Metasearch across many torrent indexes"),
        new(
            "tpb",
            "The Pirate Bay",
            SearchCategory.Torrents,
            "https://thepiratebay.org/search/{pathq}/1/99/0",
            DefaultEnabled: true,
            Note: "Legal/public-domain torrents only; domain rotates"),
        new("1337x", "1337x", SearchCategory.Torrents, "https://1337x.to/search/{pathq}/1/"),
        new("yts", "YTS", SearchCategory.Torrents, "https://yts.mx/browse?query_string={q}", Note: "Movie torrents; legal use only"),
        new("torrentgalaxy", "TorrentGalaxy", SearchCategory.Torrents, "https://torrentgalaxy.to/torrents/search/{pathq}"),
        new(
            "limetorrents",
            "LimeTorrents",
            SearchCategory.Torrents,
            "https://www.limetorrents.lol/search/all/{pathq}/",
            Note: "Domain rotates"),

        // -------------------------------------------------------------- Domain & DNS
        new("whois", "WHOIS", SearchCategory.Domain, "https://www.whois.com/whois/{hostq}", DefaultEnabled: true, IsDomainQuery: true),
        new(
            "icann",
            "ICANN Lookup",
            SearchCategory.Domain,
            "https://lookup.icann.org/rdap/domain/{hostq}",
            DefaultEnabled: true,
            IsDomainQuery: true,
            Note: "Official RDAP registry data"),
        new(
            "dnschecker",
            "DNS Checker",
            SearchCategory.Domain,
            "https://dnschecker.org/#A/{hostq}",
            DefaultEnabled: true,
            IsDomainQuery: true,
            Note: "Global DNS propagation check"),
        new(
            "crtsh",
            "crt.sh",
            SearchCategory.Domain,
            "https://crt.sh/?q={hostq}",
            IsDomainQuery: true,
            Note: "Certificate-transparency subdomain enumeration"),
        new(
            "mxtoolbox",
            "MXToolbox",
            SearchCategory.Domain,
            "https://mxtoolbox.com/SuperTool.aspx?action=a:{hostq}&run=toolpage",
            IsDomainQuery: true),
        new(
            "urlscan",
            "urlscan.io",
            SearchCategory.Domain,
            "https://urlscan.io/search/#domain:{hostq}",
            IsDomainQuery: true,
            Note: "Scans and detections for a domain"),
        new("virustotal", "VirusTotal", SearchCategory.Domain, "https://www.virustotal.com/gui/domain/{hostq}", IsDomainQuery: true),
        new(
            "wayback",
            "Wayback Machine",
            SearchCategory.Domain,
            "https://web.archive.org/web/*/{hostq}",
            IsDomainQuery: true,
            Note: "Archived snapshots"),
        new(
            "builtwith",
            "BuiltWith",
            SearchCategory.Domain,
            "https://builtwith.com/{hostq}",
            IsDomainQuery: true,
            Note: "Technology stack profile"),
        new(
            "shodan",
            "Shodan",
            SearchCategory.Domain,
            "https://www.shodan.io/search?query={hostq}",
            IsDomainQuery: true,
            Note: "Internet-facing services"),

        // -------------------------------------------------------------- Filetype Finder
        new(
            "google-filetype",
            "Google (filetype:)",
            SearchCategory.Filetypes,
            GoogleWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new(
            "bing-filetype",
            "Bing (filetype:)",
            SearchCategory.Filetypes,
            BingWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new(
            "duckduckgo-filetype",
            "DuckDuckGo (filetype:)",
            SearchCategory.Filetypes,
            DdgWeb,
            DefaultEnabled: true,
            SupportsFiletype: true,
            SupportsSite: true),
        new(
            "mojeek-filetype",
            "Mojeek (filetype:)",
            SearchCategory.Filetypes,
            "https://www.mojeek.com/search?q={q}",
            SupportsFiletype: true,
            SupportsSite: true),
        new(
            "yandex-filetype",
            "Yandex (files)",
            SearchCategory.Filetypes,
            "https://yandex.com/search/?text={q}",
            Note: "Combine manually, e.g. filetype:pdf"),

        // -------------------------------------------------------------- Jobs
        new("indeed", "Indeed", SearchCategory.Jobs, "https://www.indeed.com/jobs?q={q}", DefaultEnabled: true),
        new("linkedin-jobs", "LinkedIn Jobs", SearchCategory.Jobs, "https://www.linkedin.com/jobs/search/?keywords={q}"),
        new("glassdoor", "Glassdoor", SearchCategory.Jobs, "https://www.glassdoor.com/Job/jobs.htm?sc.keyword={q}"),
        new("ziprecruiter", "ZipRecruiter", SearchCategory.Jobs, "https://www.ziprecruiter.com/jobs-search?search={q}"),
        new(
            "google-jobs",
            "Google Jobs",
            SearchCategory.Jobs,
            "https://www.google.{tld}/search?ibp=htl;jobs&q={q}&hl={hl}",
            Note: "Jobs panel where available"),
    ];

    public static IReadOnlyList<SearchEngine> EnginesFor(string categoryId) =>
        Engines.Where(e => string.Equals(e.CategoryId, categoryId, StringComparison.OrdinalIgnoreCase)).ToList();

    public static SearchEngine? EngineById(string id) =>
        Engines.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase));

    public static SearchCategory? CategoryById(string id) =>
        Categories.FirstOrDefault(c => string.Equals(c.Id, id, StringComparison.OrdinalIgnoreCase));
}
