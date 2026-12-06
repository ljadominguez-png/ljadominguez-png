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
http.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("M3ExpressiveMonoGen", "4.1"));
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

// Material 3 Expressive Monochrome Palette + Looping Motion + Mobile Auto-Scaler
const string M3ExpressiveStyles = """
    <style>
      :root {
        --surface: #111111;
        --surface-container-low: #171717;
        --surface-container: #1F1F1F;
        --surface-container-high: #292929;
        --outline: #3C3C3C;
        --outline-variant: #2A2A2A;
        --on-surface: #F5F5F5;
        --on-surface-variant: #B3B3B3;
        --primary: #FFFFFF;
        --on-primary: #111111;
        --dot-zero: #2B2B2B;
        --dot-low: #707070;
        --dot-mid: #BDBDBD;
        --dot-high: #FFFFFF;
      }
      @media (prefers-color-scheme: light) {
        :root {
          --surface: #F7F7F7;
          --surface-container-low: #FFFFFF;
          --surface-container: #F1F2F4;
          --surface-container-high: #E5E7EB;
          --outline: #C8CDD5;
          --outline-variant: #E1E4E8;
          --on-surface: #121212;
          --on-surface-variant: #555960;
          --primary: #121212;
          --on-primary: #FFFFFF;
          --dot-zero: #E2E5EA;
          --dot-low: #969CA6;
          --dot-mid: #555960;
          --dot-high: #121212;
        }
      }

      .sans { font-family: "Google Sans", "Inter", -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif; }
      .mono { font-family: "JetBrains Mono", "Fira Code", ui-monospace, SFMono-Regular, Menlo, monospace; }

      .m3-headline { font-size: 38px; font-weight: 800; fill: var(--on-surface); letter-spacing: -0.03em; }
      .m3-title { font-size: 16px; font-weight: 600; fill: var(--on-surface); }
      .m3-body { font-size: 13.5px; fill: var(--on-surface-variant); }
      .m3-label { font-size: 11px; font-weight: 700; fill: var(--on-surface-variant); letter-spacing: 0.09em; }
      .m3-num { font-size: 35px; font-weight: 800; fill: var(--on-surface); letter-spacing: -0.025em; }
      .m3-stat { font-size: 19px; font-weight: 700; fill: var(--on-surface); }
      .m3-chip-txt { font-size: 12px; font-weight: 600; fill: var(--on-surface); }
      .m3-muted { font-size: 12px; fill: var(--on-surface-variant); }
      .code { font-size: 12px; fill: var(--on-surface-variant); }
      .code-dim { font-size: 12px; fill: var(--on-surface-variant); opacity: 0.6; }
      .code-hi { font-size: 12px; fill: var(--on-surface); font-weight: 700; }

      @media (max-width: 600px) {
        .m3-headline { font-size: 42px; }
        .m3-title { font-size: 18px; }
        .m3-body { font-size: 15px; }
        .m3-label { font-size: 13px; }
        .m3-num { font-size: 40px; }
        .m3-stat { font-size: 22px; }
        .m3-chip-txt { font-size: 14px; }
        .m3-muted { font-size: 14px; }
        .code, .code-dim, .code-hi { font-size: 13.5px; }
      }

      @keyframes expPulse {
        0%, 100% { opacity: 1; }
        50% { opacity: 0.28; }
      }
      @keyframes expCaret {
        0%, 48% { opacity: 1; }
        52%, 100% { opacity: 0.08; }
      }
      @keyframes expSurfaceShift {
        0%, 100% { fill: var(--surface-container); }
        50% { fill: var(--surface-container-high); }
      }
      @keyframes expShapeLoop {
        0%, 100% { opacity: 1; }
        50% { opacity: 0.42; }
      }
      @keyframes expBarWave {
        0%, 100% { opacity: 1; }
        50% { opacity: 0.58; }
      }

      .exp-pulse { animation: expPulse 2.4s cubic-bezier(0.34, 1.45, 0.64, 1.0) infinite; }
      .exp-caret { animation: expCaret 1.05s steps(1) infinite; }
      .exp-tile { animation: expSurfaceShift 3.2s cubic-bezier(0.34, 1.45, 0.64, 1.0) infinite; }
      .exp-shape-loop { animation: expShapeLoop 2.6s cubic-bezier(0.34, 1.45, 0.64, 1.0) infinite; }
      .exp-bar { animation: expBarWave 3.0s cubic-bezier(0.34, 1.45, 0.64, 1.0) infinite; }
    </style>
""";

// =========================================================================
// 1. M3 EXPRESSIVE HERO CARD (01-hero.svg)
// =========================================================================
string[] heroPills = ["Dart", "Flutter", "C#", "Azure", "SQLite", "PostgreSQL"];
var heroPillsSvg = new StringBuilder();
double px = 34;
foreach (var p in heroPills)
{
    double w = (p.Length * 8.1) + 28;
    heroPillsSvg.AppendLine($"""  <rect x="{px:F1}" y="190" width="{w:F1}" height="30" rx="15" fill="var(--surface-container)" stroke="var(--outline)" />""");
    heroPillsSvg.AppendLine($"""  <text x="{px + w / 2:F1}" y="209" text-anchor="middle" class="mono m3-chip-txt">{EscapeXml(p)}</text>""");
    px += w + 8;
}

string heroSvg = $$"""
<svg width="900" height="252" viewBox="0 0 900 252" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
    <pattern id="expHalftoneBg" width="14" height="14" patternUnits="userSpaceOnUse">
      <circle cx="3" cy="3" r="0.85" fill="var(--outline)" opacity="0.45" />
    </pattern>
{{M3ExpressiveStyles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="251" rx="24" fill="var(--surface-container-low)" stroke="var(--outline)" />
  <rect x="1" y="1" width="898" height="250" rx="23.5" fill="url(#expHalftoneBg)" />

  <rect x="34" y="26" width="356" height="26" rx="13" fill="var(--surface-container)" stroke="var(--outline-variant)" />
  <circle cx="49" cy="39" r="4.2" fill="var(--primary)" class="exp-pulse" />
  <text x="62" y="43" class="mono m3-muted">open for collaboration · freelancing · internship</text>

  <text x="34" y="98" class="sans m3-headline">Laurence Dominguez</text>
  <text x="34" y="128" class="sans m3-title">Cross-Platform Mobile &amp; Backend Developer</text>
  <text x="34" y="155" class="sans m3-body">Offline-first apps with Flutter &amp; Dart · Scalable APIs with C# &amp; Azure</text>

{{heroPillsSvg}}

  <rect x="544" y="26" width="324" height="196" rx="18" fill="var(--surface)" stroke="var(--outline)" />
  <rect x="545" y="27" width="322" height="30" rx="17.5" fill="var(--surface-container)" />
  <circle cx="563" cy="42" r="3.8" fill="var(--primary)" />
  <circle cx="576" cy="42" r="3.8" fill="var(--on-surface-variant)" opacity="0.6" />
  <circle cx="589" cy="42" r="3.8" fill="var(--on-surface-variant)" opacity="0.3" />
  <text x="706" y="46" text-anchor="middle" class="mono m3-muted">profile.cs</text>

  <text x="560" y="78" class="mono code-dim">1</text>
  <text x="578" y="78" class="mono code"><tspan class="code-hi">var</tspan> me = <tspan class="code-hi">new</tspan> Developer(</text>
  <text x="560" y="97" class="mono code-dim">2</text>
  <text x="592" y="97" class="mono code">Name: <tspan class="code-hi">"Laurence Dominguez"</tspan>,</text>
  <text x="560" y="116" class="mono code-dim">3</text>
  <text x="592" y="116" class="mono code">Base: "Vigan, PH",</text>
  <text x="560" y="135" class="mono code-dim">4</text>
  <text x="592" y="135" class="mono code">Stack: [<tspan class="code-hi">"Flutter"</tspan>, <tspan class="code-hi">"C#"</tspan>, <tspan class="code-hi">"Azure"</tspan>],</text>
  <text x="560" y="154" class="mono code-dim">5</text>
  <text x="592" y="154" class="mono code">Focus: "M3 Expressive &amp; SQLite",</text>
  <text x="560" y="173" class="mono code-dim">6</text>
  <text x="592" y="173" class="mono code">Since: 2024);</text>
  <text x="560" y="192" class="mono code-dim">7</text>
  <text x="578" y="192" class="mono code"><tspan class="code-hi">await</tspan> ShipAsync(me);</text>
  <rect x="712" y="181" width="7.5" height="14" rx="2" fill="var(--primary)" class="exp-caret" />
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "01-hero.svg"), heroSvg);

// =========================================================================
// 2. M3 EXPRESSIVE TECH STACK BENTO (02-tech-stack.svg)
// =========================================================================
var techItems = new (string Name, string Glyphs)[]
{
    ("Dart", """<polygon points="-1,-13 12,-2 12,12 -1,12 -13,0 -1,-13" fill="none" stroke="var(--on-surface)" stroke-width="1.8" stroke-linejoin="round"/><polygon points="-1,-13 12,-2 3.5,3.5 -8.5,-7.5" fill="var(--on-surface)"/>"""),
    ("Flutter", """<polygon points="-2,-13 10,-13 -3.5,0.5 10,13 -2,13 -12,3 -12,-3" fill="var(--on-surface)" opacity="0.92"/><polygon points="0,2.5 10,13 -2,13 -6.5,8.5" fill="var(--on-surface-variant)"/>"""),
    ("C#", """<rect x="-12" y="-12" width="24" height="24" rx="7" fill="var(--primary)"/><text x="0" y="4" text-anchor="middle" class="sans" font-size="11.5" font-weight="800" fill="var(--on-primary)">C#</text>"""),
    ("Azure", """<polygon points="1,-12 11,11 4,11 -1,1 -10,11 -11,11 -2,-6" fill="var(--on-surface)"/>"""),
    (".NET", """<rect x="-14" y="-10" width="28" height="20" rx="6" fill="none" stroke="var(--on-surface)" stroke-width="1.6"/><text x="0" y="3.5" text-anchor="middle" class="mono" font-size="9.5" font-weight="700" fill="var(--on-surface)">.NET</text>"""),
    ("Firebase", """<path d="M-8,10 L-5,-11 L0,-2 L5,-8 L8,10 L0,13 Z" fill="none" stroke="var(--on-surface)" stroke-width="1.7" stroke-linejoin="round"/><path d="M-4,9 L-2,-3 L0,2 L3,-2 L4,9 Z" fill="var(--on-surface)" opacity="0.8"/>"""),
    ("SQLite", """<ellipse cx="0" cy="-8" rx="10" ry="3.8" fill="none" stroke="var(--on-surface)" stroke-width="1.6"/><path d="M-10,-8 V8 C-10,10.8 10,10.8 10,8 V-8" fill="none" stroke="var(--on-surface)" stroke-width="1.6"/><path d="M-10,0 C-10,2.6 10,2.6 10,0" fill="none" stroke="var(--on-surface)" stroke-width="1.6"/>"""),
    ("PostgreSQL", """<path d="M-9,-2 C-9,-10 -1,-13 4.5,-10 C10,-8 11,-3 9,3 C7.5,7 5.5,9 4.5,13" fill="none" stroke="var(--on-surface)" stroke-width="1.8" stroke-linecap="round"/><path d="M-8,3 C-11,5 -11,9.5 -7,10.5" fill="none" stroke="var(--on-surface)" stroke-width="1.8" stroke-linecap="round"/><circle cx="-2" cy="-3.5" r="1.4" fill="var(--on-surface)"/>""")
};

var bentoSvg = new StringBuilder();
for (int i = 0; i < techItems.Length; i++)
{
    int col = i % 4;
    int row = i / 4;
    double bx = 28 + (col * 213);
    double by = 52 + (row * 96);
    double delay = i * 0.22;
    bentoSvg.AppendLine($"""  <rect x="{bx:F1}" y="{by:F1}" width="201" height="84" rx="16" fill="var(--surface-container)" class="exp-tile" style="animation-delay:{delay:F2}s" />""");
    bentoSvg.AppendLine($"""  <g transform="translate({bx + 100.5:F1}, {by + 34:F1})">{techItems[i].Glyphs}</g>""");
    bentoSvg.AppendLine($"""  <text x="{bx + 100.5:F1}" y="{by + 69:F1}" text-anchor="middle" class="sans m3-chip-txt">{EscapeXml(techItems[i].Name)}</text>""");
}

string techSvg = $$"""
<svg width="900" height="254" viewBox="0 0 900 254" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3ExpressiveStyles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="253" rx="24" fill="var(--surface-container-low)" stroke="var(--outline)" />
  <text x="28" y="33" class="mono m3-label">TECH STACK · M3 EXPRESSIVE MONO</text>
  <text x="872" y="33" text-anchor="end" class="mono m3-label">8 TECHNOLOGIES</text>
{{bentoSvg}}
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "02-tech-stack.svg"), techSvg);

// =========================================================================
// 3. M3 EXPRESSIVE STATS + WEEKLY BAR CHART (03-stats.svg)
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
    miniCardsSvg.AppendLine($"""  <rect x="{mx:F1}" y="{my:F1}" width="128" height="58" rx="14" fill="var(--surface-container)" />""");
    miniCardsSvg.AppendLine($"""  <text x="{mx + 12:F1}" y="{my + 20:F1}" class="mono" font-size="10" fill="var(--on-surface-variant)">{EscapeXml(miniStats[i].Label)}</text>""");
    miniCardsSvg.AppendLine($"""  <text x="{mx + 12:F1}" y="{my + 44:F1}" class="sans m3-stat">{EscapeXml(miniStats[i].Value)} <tspan class="mono m3-muted" font-weight="400">{EscapeXml(miniStats[i].Sub)}</tspan></text>""");
}

var weeklyBarsSvg = new StringBuilder();
double chartX = 468, chartBottom = 206, chartW = 398, chartH = 148;
int numWeeks = Math.Max(1, weekTotals.Count);
double barStep = chartW / numWeeks;
for (int w = 0; w < weekTotals.Count; w++)
{
    double h = Math.Max(2.5, ((double)weekTotals[w] / maxWeek) * chartH);
    double bx = chartX + (w * barStep);
    double by = chartBottom - h;
    string fill = weekTotals[w] == 0 ? "var(--dot-zero)" : "var(--primary)";
    double delay = (w % 12) * 0.12;
    weeklyBarsSvg.AppendLine($"""  <rect x="{bx:F1}" y="{by:F1}" width="{Math.Max(2.5, barStep - 2.6):F1}" height="{h:F1}" rx="2.5" fill="{fill}" class="exp-bar" style="animation-delay:{delay:F2}s" />""");
}

string statsSvg = $$"""
<svg width="900" height="244" viewBox="0 0 900 244" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3ExpressiveStyles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="243" rx="24" fill="var(--surface-container-low)" stroke="var(--outline)" />

  <text x="28" y="60" class="sans m3-num">{{totalYear:N0}} <tspan class="sans m3-muted" font-size="15" font-weight="500">contributions</tspan></text>
{{miniCardsSvg}}

  <text x="866" y="42" text-anchor="end" class="mono m3-muted">peak {{maxWeek}}</text>
  <line x1="468" y1="{{chartBottom - ((avgPerWeek / maxWeek) * chartH):F1}}" x2="866" y2="{{chartBottom - ((avgPerWeek / maxWeek) * chartH):F1}}" stroke="var(--outline)" stroke-dasharray="3 3" />
{{weeklyBarsSvg}}
  <text x="468" y="226" class="mono m3-muted">12 months ago</text>
  <text x="667" y="226" text-anchor="middle" class="mono m3-muted">- avg {{Math.Round(avgPerWeek)}} / week -</text>
  <text x="866" y="226" text-anchor="end" class="mono m3-muted">now</text>
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "03-stats.svg"), statsSvg);

// =========================================================================
// 4. M3 EXPRESSIVE SMOOTH POLY-SIDED (>5) HALFTONE LANDSCAPE (04-halftone.svg)
// =========================================================================
var halftoneDotsSvg = new StringBuilder();
double gridX = 28, gridY = 134;
int cols = Math.Max(1, weeks.Count);
double colStep = cols > 1 ? 842.0 / (cols - 1) : 15.9;
double rowStep = 16.4;

static string BuildSmoothPolygonPoints(double cx, double cy, double baseR, int sides, double wobbleAmp, int phaseSeed)
{
    var pts = new StringBuilder();
    for (int k = 0; k < sides; k++)
    {
        double angle = (2.0 * Math.PI * k / sides) - (Math.PI / 2.0);
        double wave = Math.Sin((k * 2.1) + phaseSeed) * wobbleAmp;
        double rad = Math.Max(1.2, baseR + wave);
        double px = cx + (Math.Cos(angle) * rad);
        double py = cy + (Math.Sin(angle) * rad);
        if (k > 0) pts.Append(' ');
        pts.Append($"{px:F2},{py:F2}");
    }
    return pts.ToString();
}

for (int w = 0; w < weeks.Count; w++)
{
    var days = weeks[w].ContributionDays;
    for (int d = 0; d < days.Count; d++)
    {
        int c = days[d].ContributionCount;
        double cx = gridX + (w * colStep);
        double cy = gridY + (d * rowStep);
        double ratio = (double)c / maxDayCount;
        double r = c == 0 ? 1.45 : 2.6 + (Math.Sqrt(ratio) * 3.8);
        string fill = c == 0 ? "var(--dot-zero)"
            : ratio < 0.25 ? "var(--dot-low)"
            : ratio < 0.60 ? "var(--dot-mid)"
            : "var(--dot-high)";

        string tooltip = $"{EscapeXml(days[d].Date)}: {c} contributions";
        double delay = ((w * 0.05) + (d * 0.09)) % 2.6;

        if (c == 0)
        {
            halftoneDotsSvg.AppendLine(
                $"""  <circle cx="{cx:F1}" cy="{cy:F1}" r="{r:F2}" fill="{fill}"><title>{tooltip}</title></circle>""");
            continue;
        }

        // Only >5-sided smooth shapes (6, 8, and 12 sides) with rounded stroke joins
        int shapeKind = (w * 7 + d * 13 + c) % 3;
        double dur = 2.6 + (((w + d) % 5) * 0.35);
        string animAttr = $"""class="exp-shape-loop" style="animation-delay:{delay:F2}s" stroke="{fill}" stroke-width="1.3" stroke-linejoin="round" """;

        string shapeMarkup = shapeKind switch
        {
            // 6-sided smooth hexagon
            0 => $"""<polygon points="{BuildSmoothPolygonPoints(cx, cy, r * 1.12, 6, r * 0.08, w + d)}" fill="{fill}" {animAttr}><animateTransform attributeName="transform" type="rotate" values="0 {cx:F1} {cy:F1};30 {cx:F1} {cy:F1};0 {cx:F1} {cy:F1}" dur="{dur:F1}s" begin="{delay:F2}s" repeatCount="indefinite" /><title>{tooltip}</title></polygon>""",

            // 8-sided smooth octagon
            1 => $"""<polygon points="{BuildSmoothPolygonPoints(cx, cy, r * 1.15, 8, r * 0.10, w * 2 + d)}" fill="{fill}" {animAttr}><animateTransform attributeName="transform" type="rotate" values="0 {cx:F1} {cy:F1};-22.5 {cx:F1} {cy:F1};0 {cx:F1} {cy:F1}" dur="{dur:F1}s" begin="{delay:F2}s" repeatCount="indefinite" /><title>{tooltip}</title></polygon>""",

            // 12-sided organic M3 blob
            _ => $"""<polygon points="{BuildSmoothPolygonPoints(cx, cy, r * 1.14, 12, r * 0.16, w + d * 3)}" fill="{fill}" {animAttr}><animateTransform attributeName="transform" type="rotate" values="0 {cx:F1} {cy:F1};20 {cx:F1} {cy:F1};0 {cx:F1} {cy:F1}" dur="{dur:F1}s" begin="{delay:F2}s" repeatCount="indefinite" /><title>{tooltip}</title></polygon>"""
        };

        halftoneDotsSvg.AppendLine($"  {shapeMarkup}");
    }
}

string halftoneSvg = $$"""
<svg width="900" height="292" viewBox="0 0 900 292" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3ExpressiveStyles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="291" rx="24" fill="var(--surface-container-low)" stroke="var(--outline)" />

  <text x="28" y="31" class="mono m3-label">CONTRIBUTION LANDSCAPE · M3 SMOOTH POLY-HALFTONE</text>
  <text x="28" y="72" class="sans m3-num">{{totalYear:N0}}</text>
  <text x="28" y="96" class="sans m3-muted" font-size="14">contributions in the last year</text>

  <rect x="534" y="18" width="164" height="53" rx="14" fill="var(--surface-container)" />
  <text x="546" y="34" class="mono" font-size="10" fill="var(--on-surface-variant)">BEST DAY</text>
  <text x="546" y="53" class="sans m3-stat">{{bestDay.ContributionCount}} <tspan class="mono m3-muted" font-size="11" font-weight="400">{{EscapeXml(bestDayLabel)}}</tspan></text>

  <rect x="708" y="18" width="164" height="53" rx="14" fill="var(--surface-container)" />
  <text x="720" y="34" class="mono" font-size="10" fill="var(--on-surface-variant)">BUSIEST MONTH</text>
  <text x="720" y="53" class="sans m3-stat">{{EscapeXml(busiestMonthTitle)}} <tspan class="mono m3-muted" font-size="11" font-weight="400">({{busiestMonthCount}})</tspan></text>

  <rect x="534" y="77" width="164" height="45" rx="14" fill="var(--surface-container)" />
  <text x="546" y="92" class="mono" font-size="10" fill="var(--on-surface-variant)">FAVOURITE WEEKDAY</text>
  <text x="546" y="111" class="sans" font-size="15" font-weight="700" fill="var(--on-surface)">{{EscapeXml(favWeekdayName)}} <tspan class="mono m3-muted" font-size="11" font-weight="400">({{favWeekdayCount}})</tspan></text>

  <rect x="708" y="77" width="164" height="45" rx="14" fill="var(--surface-container)" />
  <text x="720" y="92" class="mono" font-size="10" fill="var(--on-surface-variant)">ACTIVE DAYS</text>
  <text x="720" y="111" class="sans" font-size="15" font-weight="700" fill="var(--on-surface)">{{activeDays}} <tspan class="mono m3-muted" font-size="11" font-weight="400">({{activePct}}%)</tspan></text>

{{halftoneDotsSvg}}

  <text x="28" y="272" class="mono m3-muted">Less</text>
  <circle cx="70" cy="268" r="1.5" fill="var(--dot-zero)" />
  <circle cx="84" cy="268" r="2.6" fill="var(--dot-low)" />
  <circle cx="99" cy="268" r="3.9" fill="var(--dot-mid)" />
  <circle cx="116" cy="268" r="5.3" fill="var(--dot-high)" />
  <text x="132" y="272" class="mono m3-muted">More · peak {{maxDayCount}}/day · smooth >5-sided shapes · hover any shape</text>
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "04-halftone.svg"), halftoneSvg);

// =========================================================================
// 5. M3 EXPRESSIVE LANGUAGE BAR (05-languages.svg)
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

string[] monoFills = ["var(--dot-high)", "var(--dot-mid)", "var(--dot-low)", "var(--on-surface-variant)", "var(--dot-zero)"];
var segSvg = new StringBuilder();
var legSvg = new StringBuilder();
double barStart = 28, barWidth = 844, curX = barStart, legX = 28;

for (int i = 0; i < topLangs.Count; i++)
{
    var (name, bytes) = topLangs[i];
    double pct = (double)bytes / totalLangBytes;
    double w = pct * barWidth;
    string fill = monoFills[i % monoFills.Length];

    segSvg.AppendLine($"""  <rect x="{curX:F1}" y="20" width="{Math.Max(4, w - 3):F1}" height="11" rx="5.5" fill="{fill}" />""");
    curX += w;

    legSvg.AppendLine($"""  <circle cx="{legX + 4.5:F1}" cy="54" r="4.5" fill="{fill}" />""");
    legSvg.AppendLine($"""  <text x="{legX + 16:F1}" y="58" class="mono m3-muted">{EscapeXml(name)} {(pct * 100):F1}%</text>""");
    legX += 168;
}

string langSvg = $$"""
<svg width="900" height="80" viewBox="0 0 900 80" fill="none" xmlns="http://www.w3.org/2000/svg">
  <defs>
{{M3ExpressiveStyles}}
  </defs>
  <rect x="0.5" y="0.5" width="899" height="79" rx="24" fill="var(--surface-container-low)" stroke="var(--outline)" />
{{segSvg}}
{{legSvg}}
</svg>
""";
await File.WriteAllTextAsync(Path.Combine(outputDir, "05-languages.svg"), langSvg);

Console.WriteLine("Successfully generated all 5 M3 Expressive monochrome SVGs.");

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