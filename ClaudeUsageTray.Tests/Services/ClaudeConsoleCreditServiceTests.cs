using System.IO;
using System.Text.Json;
using ClaudeUsageTray.Models;
using ClaudeUsageTray.Services;
using ClaudeUsageTray.ViewModels;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>
/// Console 프로모션 크레딧(#354). 응답 모양은 2026-11-27 platform.claude.com 실측(금액·ID 는 그대로, 조직 UUID 는 바꿈).
/// Loc 을 바꾸므로 Loc 을 쓰는 다른 테스트와 같은 컬렉션에서 돈다.
/// </summary>
[Collection("WpfTests")]
public class ClaudeConsoleCreditServiceTests
{
    private const string ApiOrg = "11111111-2222-3333-4444-555555555555";
    private const string ChatOrg = "aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee";
    private static readonly DateTimeOffset Now = new(2026, 11, 27, 12, 0, 0, TimeSpan.FromHours(9));

    private const string CreditsJson = """
        {"amount":5781,"currency":"USD","balance":{"money":null,"credits":{"amount_minor":5781,"exponent":2}},
         "balance_credits":57,"amount_without_scoped_credits":0,"tranches":[],
         "promo_tranches":[{"currency":"USD","expires_at":"2026-12-10T00:00:00Z",
           "granted":{"credits":{"amount_minor":10000,"exponent":2},"money":null},
           "granted_amount_minor_units":10000,"granted_at":"2026-11-07T03:15:33.865000Z",
           "id":"4d50e128-5fe4-4af7-90ad-889d56629648","name":"API credit (Max)","program_id":"subscription_api_credit",
           "remaining":{"credits":{"amount_minor":5780,"exponent":2},"money":null},
           "remaining_amount_minor_units":5780,"scope":{"kind":"scoped","applies_to":[]},"shown_expires_at":null}],
         "next_expires_at":null}
        """;

    private static readonly string OrganizationsJson = $$"""
        [{"uuid":"{{ChatOrg}}","capabilities":["claude_max","chat"],"billing_type":"stripe_subscription"},
         {"uuid":"{{ApiOrg}}","capabilities":["api","api_individual","customer_terms:standard"],"billing_type":"prepaid"}]
        """;

    private const string SessionInvalidBody =
        """{"type":"error","error":{"type":"permission_error","message":"Invalid authorization","details":{"error_visibility":"user_facing","error_code":"account_session_invalid"}}}""";

    private const string PermissionDeniedBody =
        """{"type":"error","error":{"type":"permission_error","message":"Permission denied."},"code":"permission_denied"}""";

    private static void InLanguage(string lang, Action check)
    {
        var original = Loc.CurrentLang;
        try
        {
            Loc.SetLanguage(lang);
            check();
        }
        finally
        {
            Loc.SetLanguage(original);
        }
    }

    [Fact]
    public void PromoTranchesBecomeRemainingGrantedAndExpiry()
    {
        Assert.True(ClaudeConsoleCreditService.TryParseCredits(CreditsJson, Now, out var credits));

        Assert.NotNull(credits);
        Assert.Equal(5780, credits.RemainingMinor);
        Assert.Equal(10000, credits.GrantedMinor);
        Assert.Equal(2, credits.Exponent);
        Assert.Equal("USD", credits.Currency);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero), credits.ExpiresAt);
        Assert.Equal(new DateTimeOffset(2026, 11, 7, 3, 15, 33, 865, TimeSpan.Zero), credits.GrantedAt);
        Assert.Equal(0.422, credits.UsedFraction, 3);
        Assert.Equal(Now, credits.ReadAtUtc);   // 캐시·일시 실패 때도 이 시각을 들고 다닌다(PR #371 리뷰)
    }

    // #86: exponent 가 숫자가 아니면(null·문자열) TryGetInt32 가 예외를 던져 크레딧 읽기 전체가 실패했다. 그 값만 기본(2)이다.
    [Theory]
    [InlineData("null")]
    [InlineData("\"2\"")]
    [InlineData("{}")]
    public void NonNumericExponent_FallsBackToTwo(string exponentJson)
    {
        var json = $$$"""
            {"promo_tranches":[{"currency":"USD","expires_at":"2026-12-10T00:00:00Z","granted_at":"2026-11-10T00:00:00Z",
              "remaining":{"credits":{"amount_minor":500,"exponent":{{{exponentJson}}}}},
              "remaining_amount_minor_units":500,"granted_amount_minor_units":1000}]}
            """;

        Assert.True(ClaudeConsoleCreditService.TryParseCredits(json, Now, out var credits));

        Assert.NotNull(credits);
        Assert.Equal(500, credits!.RemainingMinor);
        Assert.Equal(2, credits.Exponent);
    }

    /// <summary>#359: 시간선 = 지급부터 만료까지 지난 비율. 지급 시각이나 만료일을 모르거나 기간 밖이면 그리지 않는다.</summary>
    [Fact]
    public void TimelineRunsFromGrantToExpiry()
    {
        var granted = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var expires = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero);
        var credits = new ClaudeConsoleCredits(5000, 10000, 2, "USD", expires, granted);

        Assert.Equal(0.5, credits.TimeProgress(granted.AddDays(15))!.Value, 6);
        Assert.Equal(0.0, credits.TimeProgress(granted)!.Value, 6);
        Assert.Null(credits.TimeProgress(expires.AddMinutes(1)));
        Assert.Null(credits.TimeProgress(granted.AddMinutes(-1)));
        Assert.Null((credits with { GrantedAt = null }).TimeProgress(granted.AddDays(15)));
        Assert.Null((credits with { ExpiresAt = null }).TimeProgress(granted.AddDays(15)));
        Assert.Null((credits with { GrantedAt = expires }).TimeProgress(expires.AddDays(-1)));
    }

    // #361: 예전 이름 GrantTimeComesFromTheTrancheThatSetsTheExpiry 는 기간이 다른 두 항목에서도 먼저 만료되는 항목의 지급 시각을
    // 시간선으로 썼다 — 막대(두 항목 합계의 쓴 비율)와 다른 기준이라 페이스 비교가 틀린다(하드닝 #361 첫 항목). 기대값을 고쳐
    // 기간이 섞이면 시간선을 숨기도록 바꿨다. 만료일 문구는 그대로다.
    [Fact]
    public void MixedGrantWindowsHideTheTimelineButKeepTheExpiry()
    {
        const string json = """
            {"promo_tranches":[
              {"currency":"USD","expires_at":"2027-01-10T00:00:00Z","granted_at":"2026-10-10T00:00:00Z","remaining_amount_minor_units":10000,"granted_amount_minor_units":10000},
              {"currency":"USD","expires_at":"2026-12-10T00:00:00Z","granted_at":"2026-11-10T00:00:00Z","remaining_amount_minor_units":500,"granted_amount_minor_units":5000}]}
            """;

        Assert.True(ClaudeConsoleCreditService.TryParseCredits(json, Now, out var credits));

        Assert.Equal(new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero), credits!.ExpiresAt);
        Assert.Null(credits.GrantedAt);
        Assert.Null(credits.TimeProgress(new DateTimeOffset(2026, 11, 25, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void SameGrantWindowKeepsTheTimeline()
    {
        // 같은 날 같은 기간으로 나뉘어 지급된 항목들 — 막대와 시간선이 같은 기간을 말한다.
        const string json = """
            {"promo_tranches":[
              {"currency":"USD","expires_at":"2026-12-10T00:00:00Z","granted_at":"2026-11-10T00:00:00Z","remaining_amount_minor_units":5000,"granted_amount_minor_units":5000},
              {"currency":"USD","expires_at":"2026-12-10T00:00:00Z","granted_at":"2026-11-10T00:00:00Z","remaining_amount_minor_units":0,"granted_amount_minor_units":5000}]}
            """;

        Assert.True(ClaudeConsoleCreditService.TryParseCredits(json, Now, out var credits));

        Assert.Equal(new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero), credits!.GrantedAt);
        Assert.Equal(0.5, credits.UsedFraction, 6);
    }

    [Fact]
    public void ExpiredAndOtherCurrencyTranchesAreLeftOut()
    {
        const string json = """
            {"promo_tranches":[
              {"currency":"USD","expires_at":"2026-11-01T00:00:00Z","remaining_amount_minor_units":3000,"granted_amount_minor_units":10000},
              {"currency":"USD","expires_at":"2027-01-10T00:00:00Z","remaining_amount_minor_units":10000,"granted_amount_minor_units":10000},
              {"currency":"usd","expires_at":"2026-12-10T00:00:00Z","remaining_amount_minor_units":0,"granted_amount_minor_units":5000},
              {"currency":"EUR","expires_at":"2026-12-01T00:00:00Z","remaining_amount_minor_units":500,"granted_amount_minor_units":500}]}
            """;

        Assert.True(ClaudeConsoleCreditService.TryParseCredits(json, Now, out var credits));

        Assert.NotNull(credits);
        Assert.Equal(10000, credits.RemainingMinor);
        Assert.Equal(15000, credits.GrantedMinor);
        // 다 쓴 항목의 만료일은 의미가 없다 — 잔액이 남은 항목 중 가장 이른 날.
        Assert.Equal(new DateTimeOffset(2027, 1, 10, 0, 0, 0, TimeSpan.Zero), credits.ExpiresAt);
    }

    [Theory]
    [InlineData("""{"promo_tranches":[]}""")]
    [InlineData("""{"promo_tranches":null}""")]
    public void NoPromotionalCreditsIsASuccessfulReadWithNothingToShow(string json)
    {
        Assert.True(ClaudeConsoleCreditService.TryParseCredits(json, Now, out var credits));
        Assert.Null(credits);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"amount":0}""")]
    [InlineData("[]")]
    public void UnexpectedBodyIsNotARead(string json)
    {
        Assert.False(ClaudeConsoleCreditService.TryParseCredits(json, Now, out _));
    }

    [Fact]
    public void OnlyApiOrganizationsAreProbed()
    {
        Assert.Equal([ApiOrg], ClaudeConsoleCreditService.ParseApiOrganizationIds(OrganizationsJson));
        Assert.Empty(ClaudeConsoleCreditService.ParseApiOrganizationIds("""[{"uuid":"not-a-uuid","capabilities":["api"]}]"""));
        Assert.Empty(ClaudeConsoleCreditService.ParseApiOrganizationIds("{}"));
    }

    private static Func<string, Task<ConsoleResponse>> Server(Dictionary<string, ConsoleResponse> routes, List<string>? calls = null) =>
        path =>
        {
            calls?.Add(path);
            return Task.FromResult(routes.TryGetValue(path, out var response) ? response : new ConsoleResponse(404, ""));
        };

    [Fact]
    public async Task SavedOrganizationIsReadWithoutListingOrganizations()
    {
        var calls = new List<string>();
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
        {
            [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(200, CreditsJson),
        }, calls), ApiOrg, Now);

        Assert.Equal(ClaudeConsoleSessionState.Ok, outcome.State);
        Assert.Equal(ApiOrg, outcome.OrgId);
        Assert.Equal(5780, outcome.Credits!.RemainingMinor);
        Assert.Equal([ClaudeConsoleCreditService.CreditsPath(ApiOrg)], calls);
    }

    [Fact]
    public async Task FirstConnectionFindsTheApiOrganization()
    {
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
        {
            [ClaudeConsoleCreditService.OrganizationsPath] = new(200, OrganizationsJson),
            [ClaudeConsoleCreditService.CreditsPath(ChatOrg)] = new(403, PermissionDeniedBody),
            [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(200, CreditsJson),
        }), null, Now);

        Assert.Equal(ClaudeConsoleSessionState.Ok, outcome.State);
        Assert.Equal(ApiOrg, outcome.OrgId);
    }

    [Fact]
    public async Task OrganizationWithoutPromoCreditsDoesNotHideALaterOneThatHasThem()
    {
        // PR #355 리뷰: 빈 조직(저장돼 있어도)에서 멈추면 Max 크레딧이 있는 개인 조직을 묻지 않았다.
        const string teamOrg = "99999999-8888-7777-6666-555555555555";
        var orgs = $$"""
            [{"uuid":"{{teamOrg}}","capabilities":["api"]},{"uuid":"{{ApiOrg}}","capabilities":["api","api_individual"]}]
            """;
        var routes = new Dictionary<string, ConsoleResponse>
        {
            [ClaudeConsoleCreditService.OrganizationsPath] = new(200, orgs),
            [ClaudeConsoleCreditService.CreditsPath(teamOrg)] = new(200, """{"promo_tranches":[]}"""),
            [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(200, CreditsJson),
        };

        foreach (var saved in new[] { null, teamOrg })
        {
            var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(routes), saved, Now);
            Assert.Equal(ApiOrg, outcome.OrgId);
            Assert.Equal(5780, outcome.Credits!.RemainingMinor);
        }
    }

    [Fact]
    public async Task EmptyOrganizationIsKeptWhenNoOrganizationHasPromoCredits()
    {
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
        {
            [ClaudeConsoleCreditService.OrganizationsPath] = new(200, OrganizationsJson),
            [ClaudeConsoleCreditService.CreditsPath(ChatOrg)] = new(403, PermissionDeniedBody),
            [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(200, """{"promo_tranches":[]}"""),
        }), null, Now);

        Assert.Equal(ClaudeConsoleSessionState.Ok, outcome.State);
        Assert.Equal(ApiOrg, outcome.OrgId);
        Assert.Null(outcome.Credits);
    }

    [Fact]
    public async Task ExpiredSessionIsSignedOut()
    {
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
        {
            [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(403, SessionInvalidBody),
            [ClaudeConsoleCreditService.OrganizationsPath] = new(403, SessionInvalidBody),
        }), ApiOrg, Now);

        Assert.Equal(ClaudeConsoleSessionState.SignedOut, outcome.State);
    }

    [Fact]
    public async Task ForbiddenWithoutTheSessionCodeIsNotTreatedAsSignedOut()
    {
        // 예: Cloudflare 차단 페이지 — 멀쩡한 세션에 "다시 연결" 을 들이밀지 않는다.
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
        {
            [ClaudeConsoleCreditService.OrganizationsPath] = new(403, "<html>Just a moment...</html>"),
        }), null, Now);

        Assert.Equal(ClaudeConsoleSessionState.Unavailable, outcome.State);
    }

    /// <summary>#356: promo_tranches 가 사라지는 등 형식이 바뀌면 "HTTP 200"·"API 조직 없음" 이 아니라 형식 변화로 안내한다.</summary>
    [Fact]
    public async Task ChangedResponseFormatIsReportedAsSuch()
    {
        const string changed = """{"credit_grants":[{"amount":100}]}""";
        var expected = InLanguageValue("en", () => Loc.ConsoleCreditsReadFailed("unexpected format"));

        foreach (var saved in new[] { null, ApiOrg })
        {
            var outcome = await InLanguageAsync("en", () => ClaudeConsoleCreditService.ReadCreditsAsync(Server(new()
            {
                [ClaudeConsoleCreditService.OrganizationsPath] = new(200, OrganizationsJson),
                [ClaudeConsoleCreditService.CreditsPath(ChatOrg)] = new(403, PermissionDeniedBody),
                [ClaudeConsoleCreditService.CreditsPath(ApiOrg)] = new(200, changed),
            }), saved, Now));

            Assert.Equal(ClaudeConsoleSessionState.Unavailable, outcome.State);
            Assert.Equal(expected, outcome.Error);
        }
    }

    private static T InLanguageValue<T>(string lang, Func<T> read)
    {
        var original = Loc.CurrentLang;
        try { Loc.SetLanguage(lang); return read(); }
        finally { Loc.SetLanguage(original); }
    }

    private static async Task<T> InLanguageAsync<T>(string lang, Func<Task<T>> read)
    {
        var original = Loc.CurrentLang;
        try { Loc.SetLanguage(lang); return await read(); }
        finally { Loc.SetLanguage(original); }
    }

    [Fact]
    public async Task NoResponseIsUnavailable()
    {
        var outcome = await ClaudeConsoleCreditService.ReadCreditsAsync(
            _ => Task.FromResult(ConsoleResponse.NoResponse), ApiOrg, Now);

        Assert.Equal(ClaudeConsoleSessionState.Unavailable, outcome.State);
    }

    [Fact]
    public void ConsoleOriginIsOnlyPlatformClaudeCom()
    {
        Assert.True(ClaudeConsoleCreditService.IsConsoleOrigin("https://platform.claude.com/settings/billing"));
        Assert.False(ClaudeConsoleCreditService.IsConsoleOrigin("https://claude.ai/settings"));
        Assert.False(ClaudeConsoleCreditService.IsConsoleOrigin("http://platform.claude.com/"));
        Assert.False(ClaudeConsoleCreditService.IsConsoleOrigin("https://platform.claude.com:8443/"));
        Assert.False(ClaudeConsoleCreditService.IsConsoleOrigin("https://accounts.google.com/"));
    }

    [Fact]
    public void FetchScriptEmbedsValuesAsJson()
    {
        var script = ClaudeConsoleCreditService.BuildFetchScript("id\"1", "https://platform.claude.com/api/organizations");

        Assert.Contains(JsonSerializer.Serialize("id\"1"), script);
        Assert.Contains("\"https://platform.claude.com/api/organizations\"", script);
        Assert.Contains("credentials: \"same-origin\"", script);
    }

    // ===== 키별 이번 달 비용(#382) — 응답 모양은 2026-12-10 platform.claude.com 실측(키 ID 는 바꿈, 빈 group 필드는 일부 생략) =====

    private const string KeyCostsJson = """
        {"data":[
          {"starting_at":"2026-12-01T00:00:00Z","ending_at":"2026-12-11T00:00:00Z",
           "group":{"product":null,"model":null,"workspace_id":null,"api_key_id":"apikey_A","api_key_name":"hermes-a1","cost_type":null},
           "cost":{"currency":"USD","amount":"2521.000000","list_amount":"2521.000000","requests":700}},
          {"starting_at":"2026-12-01T00:00:00Z","ending_at":"2026-12-11T00:00:00Z",
           "group":{"api_key_id":"apikey_B","api_key_name":"badasugi-2"},
           "cost":{"currency":"USD","amount":"16.203600","list_amount":"16.203600","requests":null}},
          {"starting_at":"2026-12-01T00:00:00Z","ending_at":"2026-12-11T00:00:00Z",
           "group":{"api_key_id":"apikey_C","api_key_name":"kunsarang-local-batch"},
           "cost":{"currency":"USD","amount":"202.000000","list_amount":"202.000000","requests":61}},
          {"starting_at":"2026-12-01T00:00:00Z","ending_at":"2026-12-11T00:00:00Z",
           "group":{"api_key_id":null,"api_key_name":null},
           "cost":{"currency":"USD","amount":"0.000000","list_amount":"0.000000","requests":0}}
         ],"has_more":false,"next_page":null,"data_refreshed_at":"2026-12-10T04:54:45Z"}
        """;

    [Fact]
    public void KeyCosts_AreParsedInCentsAndSortedByAmount()
    {
        Assert.True(ClaudeConsoleCreditService.TryParseKeyCosts(KeyCostsJson, out var report));

        Assert.Equal("USD", report!.Currency);
        Assert.Equal(["hermes-a1", "kunsarang-local-batch", "badasugi-2"], report.Keys.Select(k => k.Name));
        Assert.Equal(2521m, report.Keys[0].AmountMinor);
        Assert.Equal(700, report.Keys[0].Requests);
        Assert.Null(report.Keys[2].Requests);
        Assert.Equal(2739.2036m, report.TotalMinor);
        Assert.Equal(new DateTimeOffset(2026, 12, 10, 4, 54, 45, TimeSpan.Zero), report.RefreshedAt);
    }

    [Fact]
    public void KeyCosts_KeepUnassignedCostOnlyWhenNonZero_AndMergeRepeatedKeys()
    {
        const string json = """
            {"data":[
              {"group":{"api_key_id":"apikey_A","api_key_name":"a"},"cost":{"currency":"USD","amount":"100","requests":2}},
              {"group":{"api_key_id":"apikey_A","api_key_name":"a"},"cost":{"currency":"USD","amount":50.5,"requests":1}},
              {"group":{"api_key_id":null},"cost":{"currency":"USD","amount":"12.5"}},
              {"group":{"api_key_id":"apikey_E","api_key_name":"euro"},"cost":{"currency":"EUR","amount":"999"}}
            ]}
            """;
        Assert.True(ClaudeConsoleCreditService.TryParseKeyCosts(json, out var report));

        Assert.Equal(2, report!.Keys.Count);
        Assert.Equal(150.5m, report.Keys[0].AmountMinor);
        Assert.Equal(3, report.Keys[0].Requests);
        Assert.Null(report.Keys[1].KeyId);
        Assert.Equal(12.5m, report.Keys[1].AmountMinor);
        Assert.Null(report.RefreshedAt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("""{"error":{"type":"x"}}""")]
    [InlineData("""{"data":{}}""")]
    public void KeyCosts_UnexpectedShapeIsNotRead(string json) =>
        Assert.False(ClaudeConsoleCreditService.TryParseKeyCosts(json, out _));

    [Fact]
    public void KeyCosts_ResponseStatesBecomeResults()
    {
        var ok = ClaudeConsoleCreditService.InterpretKeyCosts(new ConsoleResponse(200, KeyCostsJson));
        Assert.Equal(ClaudeConsoleSessionState.Ok, ok.State);
        Assert.Equal(3, ok.Report!.Keys.Count);

        var denied = ClaudeConsoleCreditService.InterpretKeyCosts(new ConsoleResponse(401, """{"type":"error"}"""));
        Assert.Equal(ClaudeConsoleSessionState.Unavailable, denied.State);
        Assert.Contains("HTTP 401", denied.Error);

        var odd = ClaudeConsoleCreditService.InterpretKeyCosts(new ConsoleResponse(200, "[]"));
        Assert.Equal(ClaudeConsoleSessionState.Unavailable, odd.State);
        Assert.Null(odd.Report);
    }

    [Fact]
    public void KeyCostsPath_CoversThisUtcMonthUpToTomorrow()
    {
        // 한국 12-01 08:00 은 UTC 11-30 23:00 — 범위는 UTC 달 기준이다(Console 비용 화면과 같음).
        var path = ClaudeConsoleCreditService.KeyCostsPath(new DateTimeOffset(2026, 12, 1, 8, 0, 0, TimeSpan.FromHours(9)));
        Assert.Equal(
            "/v1/organizations/analytics/cost?starting_at=2026-11-01T00%3A00%3A00Z&ending_at=2026-12-01T00%3A00%3A00Z&group_by%5B%5D=api_key_id&limit=5000",
            path);
    }

    [Fact]
    public void KeyCostsFetch_SendsTheHeadersTheApiRequires()
    {
        var script = ClaudeConsoleCreditService.BuildFetchScript(
            "id", "https://platform.claude.com/v1/organizations/analytics/cost", ClaudeConsoleCreditService.KeyCostHeaders(ApiOrg));

        Assert.Contains("\"Accept\":\"application/json\"", script);
        Assert.Contains("\"anthropic-version\":\"2026-10-21\"", script);
        Assert.Contains("\"anthropic-beta\":\"analytics-usage-cost-2026-08-24\"", script);
        Assert.Contains($"\"x-organization-uuid\":\"{ApiOrg}\"", script);
    }

    [Fact]
    public void KeyCostRows_ShowAmountShareAndUnassignedName()
    {
        var previous = Loc.CurrentLang;
        Loc.SetLanguage("ko");
        try
        {
            var report = new ConsoleKeyCostReport(
                [new ConsoleKeyCost("apikey_A", "hermes-a1", 300m, 1200), new ConsoleKeyCost(null, null, 100m, null)],
                "USD", null);
            var rows = ClaudeUsageTray.Views.ConsoleKeyCostWindow.BuildRows(report);

            Assert.Equal("hermes-a1", rows[0].Name);
            Assert.Equal("$3.00", rows[0].Amount);
            Assert.Equal(0.75, rows[0].Share, 3);
            Assert.Equal("75%", rows[0].ShareText);
            Assert.Equal("요청 1,200회", rows[0].Requests);
            Assert.Equal(Loc.ConsoleKeyCostsUnassigned, rows[1].Name);
            Assert.Equal("", rows[1].Requests);
        }
        finally
        {
            Loc.SetLanguage(previous);
        }
    }

    [Fact]
    public void SavedOrganizationSurvivesARestart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cut-console-" + Guid.NewGuid().ToString("N"));
        try
        {
            Assert.False(new ClaudeConsoleCreditService(dir).HasSavedSession);
            ClaudeConsoleCreditService.WriteOrgId(Path.Combine(dir, "console-org.txt"), ApiOrg);
            Assert.True(new ClaudeConsoleCreditService(dir).HasSavedSession);

            File.WriteAllText(Path.Combine(dir, "console-org.txt"), "../../evil");
            Assert.False(new ClaudeConsoleCreditService(dir).HasSavedSession);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public async Task NotConnectedPcNeverStartsABrowser()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cut-console-" + Guid.NewGuid().ToString("N"));
        using var service = new ClaudeConsoleCreditService(dir);

        var result = await service.TryGetCreditsAsync();

        Assert.Equal(ClaudeConsoleSessionState.NotConnected, result.State);
        Assert.False(Directory.Exists(dir));
    }

    [Fact]
    public void RowTextShowsRemainingGrantedAndExpiry()
    {
        var credits = new ClaudeConsoleCredits(5780, 10000, 2, "USD", new DateTimeOffset(2026, 12, 10, 12, 0, 0, TimeSpan.Zero));
        var date = credits.ExpiresAt!.Value.ToLocalTime().ToString("MM-dd", System.Globalization.CultureInfo.InvariantCulture);

        InLanguage("ko", () => Assert.Equal($"$57.80 남음 / $100.00 · {date} 만료", ClaudeExtraUsageText.DescribeConsoleCredits(credits)));
        InLanguage("en", () => Assert.Equal($"$57.80 left / $100.00 · expires {date}", ClaudeExtraUsageText.DescribeConsoleCredits(credits)));
        InLanguage("en", () => Assert.Equal("$57.80 left / $100.00",
            ClaudeExtraUsageText.DescribeConsoleCredits(credits with { ExpiresAt = null })));
    }

    [Fact]
    public void ViewModelShowsRowOnlyWithCreditsAndAsksToReconnectWhenSignedOut()
    {
        var vm = new ClaudeViewModel();
        var credits = new ClaudeConsoleCredits(5780, 10000, 2, "USD", null);

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.Ok(credits));
        Assert.True(vm.ConsoleCreditsVisible);
        Assert.Equal(0.422, vm.ConsoleCreditsPercent, 3);
        Assert.False(vm.ConsoleNeedsReconnect);

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.SignedOut);
        Assert.False(vm.ConsoleCreditsVisible);
        Assert.True(vm.ConsoleNeedsReconnect);

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.Ok(null));
        Assert.False(vm.ConsoleCreditsVisible);
        Assert.False(vm.ConsoleNeedsReconnect);

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.NotConnected);
        Assert.False(vm.ConsoleCreditsVisible);
        Assert.Equal("", vm.ConsoleCreditsLabel);
        Assert.False(vm.HasConsoleCreditsTimeline);
    }

    [Fact]
    public void ViewModelKeepsLastCreditsThroughATemporaryFailure()
    {
        // #367: 일시 실패(Unavailable)마다 줄·휴대폰 크레딧이 사라졌다 나타나면 안 된다.
        var vm = new ClaudeViewModel();
        var credits = new ClaudeConsoleCredits(5780, 10000, 2, "USD", null);
        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.Ok(credits));

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.Unavailable);
        Assert.True(vm.ConsoleCreditsVisible);
        Assert.Same(credits, vm.CurrentConsoleCredits);

        // 로그아웃은 일시 실패가 아니다 — 그대로 반영한다.
        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.SignedOut);
        Assert.False(vm.ConsoleCreditsVisible);
        Assert.Null(vm.CurrentConsoleCredits);

        // Ok 를 한 번도 받지 못한 상태의 실패는 보일 값이 없다.
        var fresh = new ClaudeViewModel();
        fresh.ApplyConsoleCredits(ClaudeConsoleReadResult.Unavailable);
        Assert.False(fresh.ConsoleCreditsVisible);
    }

    [Fact]
    public void ReconnectErrorStaysUntilANewResultArrives()
    {
        // #356: 팝업 '다시 연결' 실패 이유는 다음 조회가 같은 로그아웃 상태면 남고, 연결되면 지운다.
        var vm = new ClaudeViewModel();
        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.SignedOut);
        vm.ConsoleReconnectError = "Sign-in was not completed. Try again.";

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.SignedOut);
        Assert.Equal("Sign-in was not completed. Try again.", vm.ConsoleReconnectError);

        vm.ApplyConsoleCredits(ClaudeConsoleReadResult.Ok(new ClaudeConsoleCredits(1, 2, 2, "USD", null)));
        Assert.Equal("", vm.ConsoleReconnectError);
    }

    [Fact]
    public void OldSettingsFileKeepsCreditsVisible()
    {
        var settings = JsonSerializer.Deserialize<NotificationSettings>("{}")!;
        Assert.True(settings.ShowClaudeExtraCredits);
        Assert.True(settings.ShowConsoleCredits);
        Assert.True(settings.ShowCodexCredits);
        Assert.True(settings.ShowAntigravityCredits);
    }
}
