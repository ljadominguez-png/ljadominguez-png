using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
    ?? throw new InvalidOperationException("GITHUB_TOKEN is required.");
var username = Environment.GetEnvironmentVariable("GITHUB_USERNAME") ?? "ljadominguez-png";
var outputPath = args.Length > 0 ? args[0] : "../assets/profile-card.svg";

using var http = new HttpClient();
http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("MonochromeProfileGen", "1.0"));
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

const string query = """
query($login: String!) {
  user(login: $login) {
    contributionsCollection {
      contributionCalendar {
        totalContributions
        weeks {
          contributionDays {
            date
            contributionCount
          }
        }
      }
    }
    repositories(first: 100, ownerAffiliations: OWNER, isFork: false) {
      nodes {
        languages(first: 10, orderBy: { field: SIZE, direction: DESC }) {
          edges {
            size
            node { name }
          }
        }
      }
    }
  }
}
""";

var payload = JsonSerializer.Serialize(new { query, variables = new { login = username } });
var response = await http.PostAsync(
    "https://api.github.com/graphql",
    new StringContent(payload, Encoding.UTF8, "application/json")
);
response.EnsureSuccessStatusCode();

var root = JsonSerializer.Deserialize<GraphQlResponse>(await response.Content.ReadAsStringAsync())
    ?? throw new InvalidOperationException("Failed to deserialize GitHub response.");

var user = root.Data.User;
var weeks = user.ContributionsCollection.ContributionCalendar.Weeks;
var totalContributions = user.ContributionsCollection.ContributionCalendar.TotalContributions;

// Flatten days for streak calculation & max scaling
var allDays = weeks.SelectMany(w => w.ContributionDays).OrderBy(d => d.Date).ToList();
int maxCount = Math.Max(1, allDays.Max(d => d.ContributionCount));

int longestStreak = 0, currentStreak = 0, running = 0;
foreach (var day in allDays)
{
    if (day.ContributionCount > 0)
    {
        running++;
        longestStreak = Math.Max(longestStreak, running);
    }
    else
    {
        running = 0;
    }
}
// Current streak (allowing today to be 0 if not committed yet)
for (int i = allDays.Count - 1; i >= 0; i--)
{
    if (allDays[i].ContributionCount > 0) currentStreak++;
    else if (i < allDays.Count - 1) break;
}

// Aggregate languages (excluding Python & Java)
var excluded = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Java", "Python", "Jupyter Notebook" };
var langBytes = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);

foreach (var repo in user.Repositories.Nodes)
{
    foreach (var edge in repo.Languages.Edges)
    {
        if (excluded.Contains(edge.Node.Name)) continue;
        langBytes[edge.Node.Name] = langBytes.GetValueOrDefault(edge.Node.Name) + edge.Size;
    }
}

var topLangs = langBytes
    .OrderByDescending(kv => kv.Value)
    .Take(5)
    .ToList();
long totalLangBytes = Math.Max(1, topLangs.Sum(kv => kv.Value));

// Build Halftone Contribution Dots (53 cols x 7 rows)
var halftoneSvg = new StringBuilder();
double startX = 36, startY = 365;
double colSpacing = 15.8, rowSpacing = 15.5;

for (int w = 0; w < weeks.Count; w++)
{
    var days = weeks[w].ContributionDays;
    for (int d = 0; d < days.Count; d++)
    {
        int count = days[d].ContributionCount;
        double cx = startX + (w * colSpacing);
        double cy = startY + (d * rowSpacing);

        double ratio = (double)count / maxCount;
        double radius = count == 0 ? 1.25 : 2.1 + (Math.Sqrt(ratio) * 3.1);
        string fill = count == 0 ? "#242424"
            : ratio < 0.25 ? "#6E6E6E"
            : ratio < 0.60 ? "#B8B8B8"
            : "#FFFFFF";

        halftoneSvg.AppendLine(
            $"""  <circle cx="{cx:F1}" cy="{cy:F1}" r="{radius:F2}" fill="{fill}" />""");
    }
}

// Build Monochrome Segmented Language Bar
var langBarSvg = new StringBuilder();
var langLegendSvg = new StringBuilder();
string[] monoShades = ["#FFFFFF", "#B5B5B5", "#7A7A7A", "#4D4D4D", "#2E2E2E"];
double barX = 36, barY = 532, totalBarWidth = 828;
double cursorX = barX;
double legendX = 36;

for (int i = 0; i < topLangs.Count; i++)
{
    var (name, bytes) = topLangs[i];
    double pct = (double)bytes / totalLangBytes;
    double segWidth = pct * totalBarWidth;
    string shade = monoShades[i % monoShades.Length];

    langBarSvg.AppendLine(
        $"""  <rect x="{cursorX:F1}" y="{barY}" width="{Math.Max(2, segWidth - 2):F1}" height="8" rx="2" fill="{shade}" />""");
    cursorX += segWidth;

    langLegendSvg.AppendLine(
        $"""  <circle cx="{legendX + 4:F1}" cy="558" r="4" fill="{shade}" />""");
    langLegendSvg.AppendLine(
        $"""  <text x="{legendX + 14:F1}" y="562" class="mono muted">{EscapeXml(name)} {(pct * 100):F1}%</text>""");
    legendX += 155;
}

// Tech Pills
string[] stack = ["Dart", "Flutter", "C#", "Azure", "SQLite", "PostgreSQL"];
var pillsSvg = new StringBuilder();
double pillX = 36;
foreach (var tech in stack)
{
    double w = (tech.Length * 7.8) + 24;
    pillsSvg.AppendLine($"""  <rect x="{pillX:F1}" y="196" width="{w:F1}" height="26" rx="4" fill="#141414" stroke="#2C2C2C" />""");
    pillsSvg.AppendLine($"""  <text x="{pillX + (w / 2):F1}" y="213" text-anchor="middle" class="mono pill">{EscapeXml(tech)}</text>""");
    pillX += w + 8;
}

string svg = $$"""
<svg width="900" height="595" viewBox="0 0 900 595" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <!-- Subtle halftone dot background texture -->
    <pattern id="halftoneBg" width="10" height="10" patternUnits="userSpaceOnUse">
      <circle cx="2" cy="2" r="0.7" fill="#1C1C1C" />
    </pattern>
    <style>
      .sans { font-family: -apple-system, BlinkMacSystemFont, "Segoe UI", Inter, Helvetica, Arial, sans-serif; }
      .mono { font-family: "JetBrains Mono", "Fira Code", ui-monospace, SFMono-Regular, Menlo, Consolas, monospace; }
      .title { font-size: 34px; font-weight: 800; fill: #FFFFFF; letter-spacing: -0.03em; }
      .subtitle { font-size: 15px; font-weight: 500; fill: #D4D4D4; }
      .bio { font-size: 13px; fill: #8A8A8A; }
      .eyebrow { font-size: 11px; fill: #8A8A8A; letter-spacing: 0.08em; text-transform: uppercase; }
      .stat-num { font-size: 28px; font-weight: 800; fill: #FFFFFF; letter-spacing: -0.02em; }
      .pill { font-size: 11px; fill: #E5E5E5; }
      .muted { font-size: 11px; fill: #8A8A8A; }
      .code { font-size: 11.5px; fill: #D4D4D4; }
      .code-dim { font-size: 11.5px; fill: #666666; }
      .code-hi { font-size: 11.5px; fill: #FFFFFF; font-weight: 600; }
    </style>
  </defs>

  <!-- Base Frame -->
  <rect width="900" height="595" rx="12" fill="#0B0B0B" />
  <rect x="0.5" y="0.5" width="899" height="594" rx="11.5" stroke="#242424" />

  <!-- Top Hero Card -->
  <rect x="16" y="16" width="868" height="226" rx="8" fill="#101010" stroke="#222222" />
  <rect x="16" y="16" width="868" height="226" rx="8" fill="url(#halftoneBg)" />

  <!-- Status Pill -->
  <circle cx="42" cy="48" r="4" fill="#FFFFFF" />
  <text x="54" y="52" class="mono muted">open for collaboration · freelancing · internships</text>

  <!-- Name & Bio -->
  <text x="36" y="102" class="sans title">Laurence Dominguez</text>
  <text x="36" y="130" class="sans subtitle">Cross-Platform Mobile &amp; Backend Developer</text>
  <text x="36" y="154" class="sans bio">Offline-first apps with Flutter &amp; Dart · Scalable APIs with C# &amp; Azure</text>

  <!-- Tech Stack Pills -->
{{pillsSvg}}

  <!-- Monochrome Code Window (profile.cs) -->
  <rect x="542" y="34" width="322" height="188" rx="6" fill="#0A0A0A" stroke="#262626" />
  <line x1="542" y1="60" x2="864" y2="60" stroke="#1E1E1E" />
  <circle cx="558" cy="47" r="3.5" fill="#525252" />
  <circle cx="570" cy="47" r="3.5" fill="#383838" />
  <circle cx="582" cy="47" r="3.5" fill="#262626" />
  <text x="850" y="51" text-anchor="end" class="mono muted">profile.cs</text>

  <text x="556" y="82" class="mono code-dim">1</text>
  <text x="574" y="82" class="mono code"><tspan class="code-hi">var</tspan> me = <tspan class="code-hi">new</tspan> Developer(</text>

  <text x="556" y="100" class="mono code-dim">2</text>
  <text x="588" y="100" class="mono code">Name: <tspan class="code-hi">"Laurence Dominguez"</tspan>,</text>

  <text x="556" y="118" class="mono code-dim">3</text>
  <text x="588" y="118" class="mono code">Base: "Vigan, PH",</text>

  <text x="556" y="136" class="mono code-dim">4</text>
  <text x="588" y="136" class="mono code">Stack: [<tspan class="code-hi">"Flutter"</tspan>, <tspan class="code-hi">"C#"</tspan>, <tspan class="code-hi">"Azure"</tspan>],</text>

  <text x="556" y="154" class="mono code-dim">5</text>
  <text x="588" y="154" class="mono code">Focus: "Clean UI &amp; offline-first",</text>

  <text x="556" y="172" class="mono code-dim">6</text>
  <text x="588" y="172" class="mono code">Since: 2024);</text>

  <text x="556" y="190" class="mono code-dim">7</text>
  <text x="574" y="190" class="mono code"><tspan class="code-hi">await</tspan> ShipAsync(me);</text>

  <!-- Halftone Contribution Matrix Card -->
  <rect x="16" y="256" width="868" height="240" rx="8" fill="#101010" stroke="#222222" />

  <text x="36" y="286" class="mono eyebrow">01 — CONTRIBUTION MATRIX (HALFTONE)</text>
  <text x="864" y="286" text-anchor="end" class="mono muted">@{username}</text>

  <!-- Metrics Header -->
  <text x="36" y="328" class="sans stat-num">{totalContributions:N0}</text>
  <text x="115" y="328" class="mono muted">contributions in the last year</text>

  <text x="560" y="328" class="mono pill">CURRENT STREAK: <tspan class="code-hi">{currentStreak}d</tspan></text>
  <text x="720" y="328" class="mono pill">LONGEST: <tspan class="code-hi">{longestStreak}d</tspan></text>

  <!-- Halftone Dot Grid -->
{{halftoneSvg}}

  <!-- Bottom Language Distribution Card -->
  <rect x="16" y="510" width="868" height="69" rx="8" fill="#101010" stroke="#222222" />
{{langBarSvg}}
{{langLegendSvg}}
</svg>
""";

Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outputPath))!);
await File.WriteAllTextAsync(outputPath, svg);
Console.WriteLine($"Generated monochrome halftone card at {outputPath}");


static string EscapeXml(string s) =>
    s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

// GraphQL DTOs
record GraphQlResponse([property: JsonPropertyName("data")] DataNode Data);
record DataNode([property: JsonPropertyName("user")] UserNode User);
record UserNode(
    [property: JsonPropertyName("contributionsCollection")] ContributionsCollection ContributionsCollection,
    [property: JsonPropertyName("repositories")] RepositoryConnection Repositories
);
record ContributionsCollection([property: JsonPropertyName("contributionCalendar")] ContributionCalendar ContributionCalendar);
record ContributionCalendar(
    [property: JsonPropertyName("totalContributions")] int TotalContributions,
    [property: JsonPropertyName("weeks")] List<ContributionWeek> Weeks
);
record ContributionWeek([property: JsonPropertyName("contributionDays")] List<ContributionDay> ContributionDays);
record ContributionDay(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("contributionCount")] int ContributionCount
);
record RepositoryConnection([property: JsonPropertyName("nodes")] List<RepositoryNode> Nodes);
record RepositoryNode([property: JsonPropertyName("languages")] LanguageConnection Languages);
record LanguageConnection([property: JsonPropertyName("edges")] List<LanguageEdge> Edges);
record LanguageEdge(
    [property: JsonPropertyName("size")] long Size,
    [property: JsonPropertyName("node")] LanguageNode Node
);
record LanguageNode([property: JsonPropertyName("name")] string Name);
