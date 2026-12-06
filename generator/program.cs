using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

var token = Environment.GetEnvironmentVariable("GITHUB_TOKEN")
    ?? throw new InvalidOperationException("GITHUB_TOKEN is required.");
var username = Environment.GetEnvironmentVariable("GITHUB_USERNAME") ?? "ljadominguez-png";
var outputDir = args.Length > 0 ? args[0] : "../assets";
Directory.CreateDirectory(outputDir);

using var http = new HttpClient();
http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("M3MonochromeGen", "3.0"));
http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

const string query = """
query($login: String!) {
  user(login: $login) {
    createdAt
    contributionsCollection {
      contributionCalendar {
        totalContributions
        weeks {
          contributionDays {
            date
            weekday
            contributionCount
          }
        }
      }
      totalCommitContributions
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
var totalYear = user.ContributionsCollection.ContributionCalendar.TotalContributions;
var totalCommits = user.ContributionsCollection.TotalCommitContributions;
int sinceYear = DateTime.TryParse(user.CreatedAt, out var created) ? created.Year : 2025;
int yearsOnGithub = Math.Max(1, DateTime.UtcNow.Year - sinceYear + 1);

var allDays = weeks.SelectMany(w => w.ContributionDays).OrderBy(d => d.Date).ToList();
int maxDayCount = Math.Max(1, allDays.Max(d => d.ContributionCount));
int activeDays = allDays.Count(d => d.ContributionCount > 0);
int activePct = (int)Math.Round((double)activeDays / Math.Max(1, allDays.Count) * 100);

// Streaks
int longestStreak = 0, currentStreak = 0, running = 0;
foreach (var day in allDays)
{
    if (day.ContributionCount > 0) { running++; longestStreak = Math.Max(longestStreak, running); }
    else running = 0;
}
for (int i = allDays.Count - 1; i >= 0; i--)
{
    if (allDays[i].ContributionCount > 0) currentStreak++;
    else if (i < allDays.Count - 1) break;
}

// Best Day, Best Week, Busiest Month, Favourite Weekday
var bestDay = allDays.OrderByDescending(d => d.ContributionCount).First();
var bestDayLabel = DateTime.TryParse(bestDay.Date, out var bd) ? bd.ToString("MMM d, yyyy") : bestDay.Date;

var weekTotals = weeks.Select(w => w.ContributionDays.Sum(d => d.ContributionCount)).ToList();
int bestWeek = weekTotals.Count > 0 ? weekTotals.Max() : 0;
int maxWeek = Math.Max(1, bestWeek);
double avgPerWeek = weekTotals.Count > 0 ? weekTotals.Average() : 0;

var busiestMonthGroup = allDays
    .GroupBy(d => d.Date[..7])
    .OrderByDescending(g => g.Sum(x => x.ContributionCount))
    .First();
string busiestMonthTitle = DateTime.TryParse(busiestMonthGroup.Key + "-01", out var bm) ? bm.ToString("MMM yyyy") : busiestMonthGroup.Key;
int busiestMonthCount = busiestMonthGroup.Sum(x => x.ContributionCount);

string[] dayNames = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
var favWeekdayGroup = allDays
    .GroupBy(d => d.Weekday)
    .OrderByDescending(g => g.Sum(x => x.ContributionCount))
    .First();
string favWeekdayName = dayNames[Math.Clamp(favWeekdayGroup.Key, 0, 6)];
int favWeekdayCount = favWeekdayGroup.Sum(x => x.ContributionCount);

// Material 3 Monochrome Tonal Palette + Looping Motion
const string M3Styles = """
    <style>
      :root {
        --m3-surface: #121212;
        --m3-surface-low: #181818;
        --m3-surface-high: #222222;
        --m3-surface-highest: #2B2B2B;
        --m3-outline: #383838;
        --m3-on-surface: #F2F2F2;
        --m3-on-surface-var: #A8A8A8;
        --m3-primary: #FFFFFF;
        --m3-on-primary: #121212;
        --dot-zero: #2C2C2C;
        --dot-low: #6E6E6E;
        --dot-mid: #B5B5B5;
        --dot-high: #FFFFFF;
      }
      @media (prefers-color-scheme: light) {
        :root {
          --m3-surface: #F8F9FA;
          --m3-surface-low: #FFFFFF;
          --m3-surface-high: #F1F3F4;
          --m3-surface-highest: #E6E8EB;
          --m3-outline: #D4D7DC;
          --m3-on-surface: #141414;
          --m3-on-surface-var: #5F6368;
          --m3-primary: #141414;
          --m3-on-primary: #FFFFFF;
          --dot-zero: #E2E5E9;
          --dot-low: #9AA0A6;
          --dot-mid: #5F6368;
          --dot-high: #141414;
        }
      }

      /* M3 Expressive & Standard Motion Curves */
      .sans { font-family: "Google Sans", "Inter", -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; }
      .mono { font-family: "JetBrains Mono", "Fira Code", ui-monospace, SFMono-Regular, Menlo, monospace; }

      .m3-headline { font-size: 35px; font-weight: 700; fill: var(--m3-on-surface); letter-spacing: -0.025em; }
      .m3-title { font-size: 15px; font-weight: 600; fill: var(--m3-on-surface); }
      .m3-body { font-size: 13px; fill: var(--m3-on-surface-var); }
      .m3-label { font-size: 10.5px; font-weight: 600; fill: var(--m3-on-surface-var); letter-spacing: 0.08em; }
      .m3-num { font-size: 32px; font-weight: 700; fill: var(--m3-on-surface); letter-spacing: -0.02em; }
      .m3-stat { font-size: 18px; font-weight: 700; fill: var(--m3-on-surface); }
      .m3-chip-txt { font-size: 11px; font-weight: 600; fill: var(--m3-on-surface); }
      .m3-muted { font-size: 11px; fill: var(--m3-on-surface-var); }
      .code { font-size: 11.5px; fill: var(--m3-on-surface-var); }
      .code-dim { font-size: 11.5px; fill: var(--m3-on-surface-var); opacity: 0.65; }
      .code-hi { font-size: 11.5px; fill: var(--m3-on-surface); font-weight: 700; }

      @keyframes m3Breathe {
        0%, 100% { opacity: 1; transform: scale(1); }
        50% { opacity: 0.45; transform: scale(0.88); }
      }
      @keyframes m3Caret {
        0%, 48% { opacity: 1; }
        52%, 100% { opacity: 0.1; }
      }
      @keyframes m3TileLoop {
        0%, 100% { fill: var(--m3-surface-high); }
        50% { fill: var(--m3-surface-highest); }
      }
      @keyframes m3DotLoop {
        0%, 100% { opacity: 1; }
        50% { opacity: 0.52; }
      }
      @keyframes m3BarLoop {
        0%, 100% { transform: scaleY(1); }
        50% { transform: scaleY(0.92); }
      }

      .m3-pulse {
        transform-box: fill-box;
        transform-origin: center;
        animation: m3Breathe 2.8s cubic-bezier(0.2, 0.0, 0.0, 1.0) infinite;
      }
      .m3-caret {
        animation: m3Caret 1.1s steps(1, end) infinite;
      }
      .m3-tile-loop {
        animation: m3TileLoop 3.6s cubic-bezier(0.2, 0.0, 0.0, 1.0) infinite;
      }
      .m3-dot-loop {
        animation: m3DotLoop 3.2s cubic-bezier(0.2, 0.0, 0.0, 1.0) infinite;
      }
      .m3-bar-loop {
        transform-box: fill-box;
        transform-origin: bottom;
        animation: m3BarLoop 3.4s cubic-bezier(0.2, 0.0, 0.0, 1.0) infinite;
      }
    </style>
""";

// =========================================================================
// 1. M3 HERO CARD (01-hero.svg)
// =========================================================================
string[] heroPills = ["Dart", "Flutter", "C#", "Azure", "SQLite", "PostgreSQL"];
var heroPillsSvg = new StringBuilder();
double px = 34;
foreach (var p in heroPills)
{
    double w = (p.Length * 7.6) + 26;
    heroPillsSvg.AppendLine($"""  <rect x="{px:F1}" y="190" width="{w:F1}" height="28" rx="14" fill="var(--m3-surface-high)" stroke="var(--m3-outline)" />""");
    heroPillsSvg.AppendLine($"""  <text x="{px + w / 2:F1}" y="208" text-anchor="middle" class="mono m3-chip-txt">{EscapeXml(p)}</text>""");
    px += w + 8;
}

string heroSvg = $$"""
<svg width="900" height="248" viewBox="0 0 900 248" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <pattern id="m3HalftonePattern" width="14" height="14" patternUnits="userSpaceOnUse">
      <circle cx="3" cy="3" r="0.8" fill="var(--m3-outline)" opacity="0.55" />
    </pattern>
{{M3Styles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="247" rx="20" fill="var(--m3-surface-low)" stroke="var(--m3-outline)" />
  <rect x="1" y="1" width="898" height="246" rx="19.5" fill="url(#m3HalftonePattern)" />

  <!-- M3 Status Chip -->
  <rect x="34" y="28" width="336" height="24" rx="12" fill="var(--m3-surface-high)" />
  <circle cx="48" cy="40" r="4" fill="var(--m3-primary)" class="m3-pulse" />
  <text x="60" y="44" class="mono m3-muted">open for collaboration · freelancing · internship</text>

  <text x="34" y="96" class="sans m3-headline">Laurence Dominguez</text>
  <text x="34" y="125" class="sans m3-title">Cross-Platform Mobile &amp; Backend Developer</text>
  <text x="34" y="152" class="sans m3-body">Offline-first apps with Flutter &amp; Dart · Scalable APIs with C# &amp; Azure</text>

{{heroPillsSvg}}

  <!-- M3 Tonal Code Container (profile.cs) -->
  <rect x="544" y="28" width="324" height="192" rx="16" fill="var(--m3-surface)" stroke="var(--m3-outline)" />
  <rect x="545" y="29" width="322" height="28" rx="15.5" fill="var(--m3-surface-high)" />
  <circle cx="562" cy="43" r="3.5" fill="var(--m3-on-surface)" opacity="0.8" />
  <circle cx="574" cy="43" r="3.5" fill="var(--m3-on-surface-var)" opacity="0.55" />
  <circle cx="586" cy="43" r="3.5" fill="var(--m3-on-surface-var)" opacity="0.3" />
  <text x="706" y="47" text-anchor="middle" class="mono m3-muted">profile.cs</text>

  <text x="560" y="78" class="mono code-dim">1</text>
  <text x="578" y="78" class="mono code"><tspan class="code-hi">var</tspan> me = <tspan class="code-hi">new</tspan> Developer(</text>
  <text x="560" y="96" class="mono code-dim">2</text>
  <text x="592" y="96" class="mono code">Name: <tspan class="code-hi">"Laurence Dominguez"</tspan>,</text>
  <text x="560" y="114" class="mono code-dim">3</text>
  <text x="592" y="114" class="mono code">Base: "Vigan, PH",</text>
  <text x="560" y="132" class="mono code-dim">4</text>
  <text x="592" y="132" class="mono code">Stack: [<tspan class="code-hi">"Flutter"</tspan>, <tspan class="code-hi">"C#"</tspan>, <tspan class="code-hi">"Azure"</tspan>],</text>
  <text x="560" y="150" class="mono code-dim">5</text>
  <text x="592" y="150" class="mono code">Focus: "Offline-first &amp; M3 UI",</text>
  <text x="560" y="168" class="mono code-dim">6</text>
  <text x="592" y="168" class="mono code">Since: 2024);</text>
  <text x="560" y="186" class="mono code-dim">7</text>
  <text x="578" y="186" class="mono code"><tspan class="code-hi">await</tspan> ShipAsync(me);</text>
  <rect x="708" y="176" width="7" height="13" rx="1.5" fill="var(--m3-primary)" class="m3-caret" />
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "01-hero.svg"), heroSvg);

// =========================================================================
// 2. M3 MONOCHROME TECH STACK BENTO WITH LOOPING TILES (02-tech-stack.svg)
// =========================================================================
var techItems = new (string Name, string Glyphs)[]
{
    ("Dart", """<polygon points="0,-12 10,-2 10,11 -2,11 -12,1 -2,-12" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.8" stroke-linejoin="round"/><polygon points="-2,-12 10,-2 3,3 -8,-7" fill="var(--m3-on-surface)"/>"""),
    ("Flutter", """<polygon points="-2,-12 9,-12 -3,0 9,12 -2,12 -11,3 -11,-3" fill="var(--m3-on-surface)" opacity="0.92"/><polygon points="-1,3 9,12 -2,12 -7,7" fill="var(--m3-on-surface-var)"/>"""),
    ("C#", """<rect x="-12" y="-12" width="24" height="24" rx="7" fill="var(--m3-primary)"/><text x="0" y="4" text-anchor="middle" class="sans" font-size="11.5" font-weight="800" fill="var(--m3-on-primary)">C#</text>"""),
    ("Azure", """<polygon points="1,-12 11,11 4,11 -1,1 -10,11 -11,11 -2,-6" fill="var(--m3-on-surface)"/>"""),
    (".NET", """<rect x="-14" y="-10" width="28" height="20" rx="6" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.6"/><text x="0" y="3.5" text-anchor="middle" class="mono" font-size="9.5" font-weight="700" fill="var(--m3-on-surface)">.NET</text>"""),
    ("Firebase", """<path d="M-8,10 L-5,-11 L0,-2 L5,-8 L8,10 L0,13 Z" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.7" stroke-linejoin="round"/><path d="M-4,9 L-2,-3 L0,2 L3,-2 L4,9 Z" fill="var(--m3-on-surface)" opacity="0.8"/>"""),
    ("SQLite", """<ellipse cx="0" cy="-8" rx="10" ry="3.8" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.6"/><path d="M-10,-8 V8 C-10,10.8 10,10.8 10,8 V-8" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.6"/><path d="M-10,0 C-10,2.6 10,2.6 10,0" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.6"/>"""),
    ("PostgreSQL", """<path d="M-8,-2 C-8,-9 -1,-11 4,-9 C8,-7 9,-3 8,2 C7,5 5,7 4,12" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.7" stroke-linecap="round"/><path d="M-7,2 C-10,4 -10,8 -6,9" fill="none" stroke="var(--m3-on-surface)" stroke-width="1.7" stroke-linecap="round"/><circle cx="-2" cy="-3" r="1.3" fill="var(--m3-on-surface)"/>""")
};

var bentoSvg = new StringBuilder();
for (int i = 0; i < techItems.Length; i++)
{
    int col = i % 4;
    int row = i / 4;
    double bx = 28 + (col * 213);
    double by = 52 + (row * 96);
    double delay = i * 0.25;
    bentoSvg.AppendLine($"""  <rect x="{bx:F1}" y="{by:F1}" width="201" height="84" rx="12" fill="var(--m3-surface-high)" class="m3-tile-loop" style="animation-delay:{delay:F2}s" />""");
    bentoSvg.AppendLine($"""  <g transform="translate({bx + 100.5:F1}, {by + 34:F1})">{techItems[i].Glyphs}</g>""");
    bentoSvg.AppendLine($"""  <text x="{bx + 100.5:F1}" y="{by + 69:F1}" text-anchor="middle" class="sans" font-size="11.5" font-weight="600" fill="var(--m3-on-surface)">{EscapeXml(techItems[i].Name)}</text>""");
}

string techSvg = $$"""
<svg width="900" height="252" viewBox="0 0 900 252" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3Styles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="251" rx="20" fill="var(--m3-surface-low)" stroke="var(--m3-outline)" />
  <text x="28" y="32" class="mono m3-label">TECH STACK · MATERIAL 3 MONO</text>
  <text x="872" y="32" text-anchor="end" class="mono m3-label">8 TECHNOLOGIES</text>
{{bentoSvg}}
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "02-tech-stack.svg"), techSvg);

// =========================================================================
// 3. M3 STATS + LOOPING WEEKLY BAR CHART (03-stats.svg)
// =========================================================================
var miniStats = new (string Label, string Value, string Sub)[]
{
    ("CURRENT STREAK", $"{currentStreak}", currentStreak == 1 ? "day" : "days"),
    ("LONGEST STREAK", $"{longestStreak}", longestStreak == 1 ? "day" : "days"),
    ("COMMITS", $"{totalCommits}", "past year"),
    ("ALL-TIME", $"{totalYear}", $"since {sinceYear}"),
    ("BEST WEEK", $"{bestWeek}", "in 7 days"),
    ("ON GITHUB", $"{yearsOnGithub}", yearsOnGithub == 1 ? "year" : "years")
};

var miniCardsSvg = new StringBuilder();
for (int i = 0; i < miniStats.Length; i++)
{
    int col = i % 3;
    int row = i / 3;
    double mx = 28 + (col * 136);
    double my = 88 + (row * 66);
    miniCardsSvg.AppendLine($"""  <rect x="{mx:F1}" y="{my:F1}" width="128" height="58" rx="12" fill="var(--m3-surface-high)" />""");
    miniCardsSvg.AppendLine($"""  <text x="{mx + 12:F1}" y="{my + 20:F1}" class="mono" font-size="9" fill="var(--m3-on-surface-var)">{miniStats[i].Label}</text>""");
    miniCardsSvg.AppendLine($"""  <text x="{mx + 12:F1}" y="{my + 44:F1}" class="sans m3-stat">{miniStats[i].Value} <tspan class="mono m3-muted" font-weight="400">{miniStats[i].Sub}</tspan></text>""");
}

var weeklyBarsSvg = new StringBuilder();
double chartX = 468, chartBottom = 206, chartW = 398, chartH = 148;
int numWeeks = Math.Max(1, weekTotals.Count);
double barStep = chartW / numWeeks;
for (int w = 0; w < weekTotals.Count; w++)
{
    double h = Math.Max(2, ((double)weekTotals[w] / maxWeek) * chartH);
    double bx = chartX + (w * barStep);
    double by = chartBottom - h;
    string fill = weekTotals[w] == 0 ? "var(--dot-zero)" : "var(--m3-primary)";
    double delay = (w % 12) * 0.14;
    weeklyBarsSvg.AppendLine($"""  <rect x="{bx:F1}" y="{by:F1}" width="{Math.Max(2.2, barStep - 2.6):F1}" height="{h:F1}" rx="2" fill="{fill}" class="m3-bar-loop" style="animation-delay:{delay:F2}s" />""");
}

string statsSvg = $$"""
<svg width="900" height="242" viewBox="0 0 900 242" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3Styles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="241" rx="20" fill="var(--m3-surface-low)" stroke="var(--m3-outline)" />

  <text x="28" y="58" class="sans m3-num">{{totalYear:N0}} <tspan class="sans m3-muted" font-size="14" font-weight="400">contributions</tspan></text>
{{miniCardsSvg}}

  <text x="866" y="42" text-anchor="end" class="mono" font-size="10" fill="var(--m3-on-surface-var)">peak {{maxWeek}}</text>
  <line x1="468" y1="{{chartBottom - ((avgPerWeek / maxWeek) * chartH):F1}}" x2="866" y2="{{chartBottom - ((avgPerWeek / maxWeek) * chartH):F1}}" stroke="var(--m3-outline)" stroke-dasharray="3 3" />
{{weeklyBarsSvg}}
  <text x="468" y="224" class="mono" font-size="10" fill="var(--m3-on-surface-var)">12 months ago</text>
  <text x="667" y="224" text-anchor="middle" class="mono" font-size="10" fill="var(--m3-on-surface-var)">— avg {{Math.Round(avgPerWeek)}} / week —</text>
  <text x="866" y="224" text-anchor="end" class="mono" font-size="10" fill="var(--m3-on-surface-var)">now</text>
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "03-stats.svg"), statsSvg);

// =========================================================================
// 4. M3 HALFTONE CONTRIBUTION LANDSCAPE WITH LOOPING WAVE (04-halftone.svg)
// =========================================================================
var halftoneDotsSvg = new StringBuilder();
double gridX = 28, gridY = 132;
int cols = Math.Max(1, weeks.Count);
double colStep = cols > 1 ? 842.0 / (cols - 1) : 15.9;
double rowStep = 16.2;

for (int w = 0; w < weeks.Count; w++)
{
    var days = weeks[w].ContributionDays;
    for (int d = 0; d < days.Count; d++)
    {
        int c = days[d].ContributionCount;
        double cx = gridX + (w * colStep);
        double cy = gridY + (d * rowStep);
        double ratio = (double)c / maxDayCount;
        double r = c == 0 ? 1.35 : 2.3 + (Math.Sqrt(ratio) * 3.8);
        string fill = c == 0 ? "var(--dot-zero)"
            : ratio < 0.25 ? "var(--dot-low)"
            : ratio < 0.60 ? "var(--dot-mid)"
            : "var(--dot-high)";
        string loopClass = c > 0 ? " class=\"m3-dot-loop\"" : "";
        double delay = (w * 0.04) + (d * 0.08);

        halftoneDotsSvg.AppendLine(
            $"""  <circle cx="{cx:F1}" cy="{cy:F1}" r="{r:F2}" fill="{fill}"{loopClass} style="animation-delay:{delay:F2}s"><title>{days[d].Date}: {c} contributions</title></circle>""");
    }
}

string halftoneSvg = $$"""
<svg width="900" height="288" viewBox="0 0 900 288" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3Styles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="287" rx="20" fill="var(--m3-surface-low)" stroke="var(--m3-outline)" />

  <text x="28" y="30" class="mono m3-label">CONTRIBUTION LANDSCAPE · M3 HALFTONE</text>
  <text x="28" y="70" class="sans m3-num">{{totalYear:N0}}</text>
  <text x="28" y="92" class="sans m3-muted" font-size="13">contributions in the last year</text>

  <!-- Right 2x2 M3 Tonal Stat Pills -->
  <rect x="536" y="18" width="160" height="52" rx="12" fill="var(--m3-surface-high)" />
  <text x="548" y="33" class="mono" font-size="9" fill="var(--m3-on-surface-var)">BEST DAY</text>
  <text x="548" y="50" class="sans m3-stat">{{bestDay.ContributionCount}} <tspan class="mono m3-muted" font-size="10" font-weight="400">{{EscapeXml(bestDayLabel)}}</tspan></text>

  <rect x="706" y="18" width="164" height="52" rx="12" fill="var(--m3-surface-high)" />
  <text x="718" y="33" class="mono" font-size="9" fill="var(--m3-on-surface-var)">BUSIEST MONTH</text>
  <text x="718" y="50" class="sans m3-stat">{{EscapeXml(busiestMonthTitle)}} <tspan class="mono m3-muted" font-size="10" font-weight="400">({{busiestMonthCount}})</tspan></text>

  <rect x="536" y="76" width="160" height="44" rx="12" fill="var(--m3-surface-high)" />
  <text x="548" y="91" class="mono" font-size="9" fill="var(--m3-on-surface-var)">FAVOURITE WEEKDAY</text>
  <text x="548" y="108" class="sans" font-size="14" font-weight="700" fill="var(--m3-on-surface)">{{favWeekdayName}} <tspan class="mono m3-muted" font-size="10" font-weight="400">({{favWeekdayCount}})</tspan></text>

  <rect x="706" y="76" width="164" height="44" rx="12" fill="var(--m3-surface-high)" />
  <text x="718" y="91" class="mono" font-size="9" fill="var(--m3-on-surface-var)">ACTIVE DAYS</text>
  <text x="718" y="108" class="sans" font-size="14" font-weight="700" fill="var(--m3-on-surface)">{{activeDays}} <tspan class="mono m3-muted" font-size="10" font-weight="400">({{activePct}}%)</tspan></text>

  <!-- 53x7 Halftone Matrix -->
{{halftoneDotsSvg}}

  <!-- Halftone Scale Legend -->
  <text x="28" y="268" class="mono" font-size="10" fill="var(--m3-on-surface-var)">Less</text>
  <circle cx="66" cy="264" r="1.4" fill="var(--dot-zero)" />
  <circle cx="78" cy="264" r="2.5" fill="var(--dot-low)" />
  <circle cx="92" cy="264" r="3.8" fill="var(--dot-mid)" />
  <circle cx="108" cy="264" r="5.2" fill="var(--dot-high)" />
  <text x="122" y="268" class="mono" font-size="10" fill="var(--m3-on-surface-var)">More · peak {{maxDayCount}}/day · dot radius ∝ √contributions · hover any dot for date</text>
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "04-halftone.svg"), halftoneSvg);

// =========================================================================
// 5. M3 MONOCHROME LANGUAGE BAR (05-languages.svg)
// =========================================================================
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

var topLangs = langBytes.OrderByDescending(kv => kv.Value).Take(5).ToList();
long totalLangBytes = Math.Max(1, topLangs.Sum(kv => kv.Value));

string[] monoFills = ["var(--dot-high)", "var(--dot-mid)", "var(--dot-low)", "var(--m3-on-surface-var)", "var(--dot-zero)"];
var segSvg = new StringBuilder();
var legSvg = new StringBuilder();
double barStart = 28, barWidth = 844, curX = barStart, legX = 28;

for (int i = 0; i < topLangs.Count; i++)
{
    var (name, bytes) = topLangs[i];
    double pct = (double)bytes / totalLangBytes;
    double w = pct * barWidth;
    string fill = monoFills[i % monoFills.Length];

    segSvg.AppendLine($"""  <rect x="{curX:F1}" y="20" width="{Math.Max(3, w - 3):F1}" height="10" rx="5" fill="{fill}" />""");
    curX += w;

    legSvg.AppendLine($"""  <circle cx="{legX + 4:F1}" cy="52" r="4" fill="{fill}" />""");
    legSvg.AppendLine($"""  <text x="{legX + 14:F1}" y="56" class="mono m3-muted">{EscapeXml(name)} {(pct * 100):F1}%</text>""");
    legX += 168;
}

string langSvg = $$"""
<svg width="900" height="76" viewBox="0 0 900 76" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3Styles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="75" rx="20" fill="var(--m3-surface-low)" stroke="var(--m3-outline)" />
{{segSvg}}
{{legSvg}}
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "05-languages.svg"), langSvg);

Console.WriteLine("Successfully generated all 5 Material 3 monochrome looping SVGs.");

static string EscapeXml(string s) =>
    s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");

record GraphQlResponse([property: JsonPropertyName("data")] DataNode Data);
record DataNode([property: JsonPropertyName("user")] UserNode User);
record UserNode(
    [property: JsonPropertyName("createdAt")] string CreatedAt,
    [property: JsonPropertyName("contributionsCollection")] ContributionsCollection ContributionsCollection,
    [property: JsonPropertyName("repositories")] RepositoryConnection Repositories
);
record ContributionsCollection(
    [property: JsonPropertyName("contributionCalendar")] ContributionCalendar ContributionCalendar,
    [property: JsonPropertyName("totalCommitContributions")] int TotalCommitContributions
);
record ContributionCalendar(
    [property: JsonPropertyName("totalContributions")] int TotalContributions,
    [property: JsonPropertyName("weeks")] List<ContributionWeek> Weeks
);
record ContributionWeek([property: JsonPropertyName("contributionDays")] List<ContributionDay> ContributionDays);
record ContributionDay(
    [property: JsonPropertyName("date")] string Date,
    [property: JsonPropertyName("weekday")] int Weekday,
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