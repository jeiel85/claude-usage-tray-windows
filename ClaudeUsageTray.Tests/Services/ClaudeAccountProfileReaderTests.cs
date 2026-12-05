using System.IO;
using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

public sealed class ClaudeAccountProfileReaderTests : IDisposable
{
    private readonly string _dir;
    private readonly string _path;

    public ClaudeAccountProfileReaderTests()
    {
        _dir = Path.Combine(Path.GetTempPath(), "cut-account-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_dir);
        _path = Path.Combine(_dir, ".claude.json");
    }

    public void Dispose()
    {
        try { Directory.Delete(_dir, recursive: true); } catch { }
    }

    private static string Profile(string displayName, string organizationName, string organizationType) => $$"""
        {
          "numStartups": 12,
          "projects": { "D:/work": { "allowedTools": [] } },
          "oauthAccount": {
            "accountUuid": "00000000-0000-0000-0000-000000000001",
            "emailAddress": "someone@example.com",
            "organizationUuid": "00000000-0000-0000-0000-000000000002",
            "displayName": "{{displayName}}",
            "fullName": "{{displayName}}",
            "organizationRole": "user",
            "organizationName": "{{organizationName}}",
            "organizationType": "{{organizationType}}"
          }
        }
        """;

    [Fact]
    public void TeamAccount_ShowsNameAndOrganization()
    {
        File.WriteAllText(_path, Profile("김민준", "Acme Corp", "claude_team"));
        Assert.Equal("김민준 · Acme Corp", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Fact]
    public void PersonalAccount_HidesAutoNamedOrganization()
    {
        // 개인 구독의 조직 이름은 이메일로 자동 생성될 수 있다 — 조직 종류가 팀·엔터프라이즈가 아니면 붙이지 않는다.
        File.WriteAllText(_path, Profile("홍길동", "someone@example.com's Organization", "claude_max"));
        Assert.Equal("홍길동", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Fact]
    public void EmailNeverReachesTheLabel()
    {
        // 이름 자리에 이메일이 들어 있거나, 팀 조직 이름에 이메일이 섞여 있어도 쓰지 않는다.
        File.WriteAllText(_path, Profile("someone@example.com", "someone@example.com's Organization", "claude_team"));
        Assert.Equal("", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Fact]
    public void MissingDisplayName_FallsBackToFullName()
    {
        File.WriteAllText(_path, """
            { "oauthAccount": { "fullName": "Kim Lee", "organizationName": "Acme", "organizationType": "claude_enterprise" } }
            """);
        Assert.Equal("Kim Lee · Acme", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Theory]
    // 파일은 있지만 로그인 프로필이 없다(로그아웃 등).
    [InlineData("""{ "numStartups": 3 }""")]
    // 형식이 예상과 다르면 빈 문구로 끝낸다.
    [InlineData("""{ "oauthAccount": "not-an-object" }""")]
    [InlineData("""{ "oauthAccount": { "displayName": 42, "organizationName": null } }""")]
    [InlineData("""[]""")]
    public void NoUsableProfile_ReturnsEmpty(string json)
    {
        File.WriteAllText(_path, json);
        Assert.Equal("", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Fact]
    public void MissingFile_ReturnsEmpty()
        => Assert.Equal("", new ClaudeAccountProfileReader(_path).GetLabel());

    [Fact]
    public void AccountSwitch_IsPickedUpOnNextRead()
    {
        var reader = new ClaudeAccountProfileReader(_path);
        File.WriteAllText(_path, Profile("김민준", "Acme Corp", "claude_team"));
        Assert.Equal("김민준 · Acme Corp", reader.GetLabel());

        File.WriteAllText(_path, Profile("홍길동", "personal", "claude_pro"));
        Assert.Equal("홍길동", reader.GetLabel());

        File.Delete(_path);
        Assert.Equal("", reader.GetLabel());
    }

    [Fact]
    public void HalfWrittenFile_KeepsPreviousLabelUntilReadable()
    {
        // Claude Code 가 파일을 다시 쓰는 도중에 읽으면 JSON 이 잘려 있다 — 그때는 이름이 깜빡이지 않게 직전 문구를 유지한다.
        var reader = new ClaudeAccountProfileReader(_path);
        File.WriteAllText(_path, Profile("김민준", "Acme Corp", "claude_team"));
        Assert.Equal("김민준 · Acme Corp", reader.GetLabel());

        File.WriteAllText(_path, """{ "oauthAccount": { "displayName": "홍""");
        Assert.Equal("김민준 · Acme Corp", reader.GetLabel());

        File.WriteAllText(_path, Profile("홍길동", "Acme", "claude_team"));
        Assert.Equal("홍길동 · Acme", reader.GetLabel());
    }

    [Fact]
    public void FileLockedForWriting_IsStillReadable()
    {
        // Claude Code 가 파일을 연 채로 있어도 읽는다(FileShare.ReadWrite).
        File.WriteAllText(_path, Profile("김민준", "Acme Corp", "claude_team"));
        using var writer = new FileStream(_path, FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);
        Assert.Equal("김민준 · Acme Corp", new ClaudeAccountProfileReader(_path).GetLabel());
    }

    [Theory]
    [InlineData("김민준", "Acme Corp", "claude_team", "김민준 · Acme Corp")]
    [InlineData("  김민준  ", "  Acme Corp ", "claude_team", "김민준 · Acme Corp")]
    [InlineData("김민준", "Acme Corp", "CLAUDE_ENTERPRISE", "김민준 · Acme Corp")]
    // 개인·모르는 조직 종류는 조직 이름을 쓰지 않는다.
    [InlineData("김민준", "Acme Corp", "claude_max", "김민준")]
    [InlineData("김민준", "Acme Corp", null, "김민준")]
    // 이름이 없으면 조직만.
    [InlineData(null, "Acme Corp", "claude_team", "Acme Corp")]
    [InlineData("", "", "claude_team", "")]
    [InlineData(null, null, null, "")]
    public void FormatLabel_JoinsWhatIsSafeToShow(string? name, string? org, string? orgType, string expected)
        => Assert.Equal(expected, ClaudeAccountProfileReader.FormatLabel(name, org, orgType));

    // #275: 자격 파일에 organizationUuid 가 없는 Claude Code 를 위해 프로필의 조직 ID 를 읽는다.
    [Fact]
    public void ReadsOrganizationUuid_AndForgetsItWhenTheFileGoesAway()
    {
        var reader = new ClaudeAccountProfileReader(_path);
        Assert.Null(reader.GetOrganizationUuid());

        File.WriteAllText(_path, Profile("김민준", "Acme Corp", "claude_team"));
        Assert.Equal("00000000-0000-0000-0000-000000000002", reader.GetOrganizationUuid());

        File.Delete(_path);
        Assert.Null(reader.GetOrganizationUuid());
    }

    [Fact]
    public void MissingOrBlankOrganizationUuid_IsNull()
    {
        File.WriteAllText(_path, """{ "oauthAccount": { "accountUuid": "a", "organizationUuid": "  " } }""");
        Assert.Null(new ClaudeAccountProfileReader(_path).GetOrganizationUuid());

        File.WriteAllText(_path, """{ "numStartups": 1 }""");
        Assert.Null(new ClaudeAccountProfileReader(_path).GetOrganizationUuid());
    }

    // #149: 요금제를 바꾸면 Claude Code 가 다시 받아 쓰는 프로필 쪽이 먼저 바뀐다(자격 파일은 다시 로그인할 때까지 옛 값).
    [Fact]
    public void ReadsThePlanFromTheProfile()
    {
        var reader = new ClaudeAccountProfileReader(_path);
        Assert.Equal((null, null), reader.GetPlan());

        File.WriteAllText(_path, """
            { "oauthAccount": { "organizationUuid": "o", "organizationType": "claude_max",
                                "organizationRateLimitTier": "default_claude_max_20x" } }
            """);
        Assert.Equal(("max", "default_claude_max_20x"), reader.GetPlan());

        File.WriteAllText(_path, """{ "oauthAccount": { "organizationUuid": "o", "organizationType": "api" } }""");
        Assert.Equal((null, null), reader.GetPlan()); // 모르는 꼴은 요금제로 읽지 않는다

        File.Delete(_path);
        Assert.Equal((null, null), reader.GetPlan());
    }

    [Theory]
    [InlineData("claude_max", "max")]
    [InlineData("claude_pro", "pro")]
    [InlineData(" Claude_Team ", "team")]
    [InlineData("claude_", null)]
    [InlineData("api_individual", null)]
    [InlineData(null, null)]
    public void PlanTypeFromOrganizationType_OnlyReadsClaudePlans(string? orgType, string? expected)
        => Assert.Equal(expected, ClaudeAccountProfileReader.PlanTypeFromOrganizationType(orgType));

    [Theory]
    // 프로필이 있고 같은 조직 → 프로필(새 요금제)
    [InlineData("pro", "default_claude_pro", "max", "default_claude_max_5x", "org", "org", "max", "default_claude_max_5x")]
    // 자격 파일에 조직이 없음(최근 Claude Code) → 같은 계정으로 본다
    [InlineData("pro", "default_claude_pro", "max", "default_claude_max_5x", null, "org", "max", "default_claude_max_5x")]
    // 두 파일이 다른 조직 → 막 바꾼 계정일 수 있으니 자격 파일
    [InlineData("pro", "default_claude_pro", "max", "default_claude_max_5x", "org-a", "org-b", "pro", "default_claude_pro")]
    // 프로필에 요금제가 없음 → 자격 파일
    [InlineData("max", "default_claude_max_5x", null, null, "org", "org", "max", "default_claude_max_5x")]
    // 프로필에 등급만 없음 → 요금제는 프로필, 등급은 자격 파일
    [InlineData("max", "default_claude_max_5x", "max", null, "org", "org", "max", "default_claude_max_5x")]
    public void ChooseClaudePlan_PrefersTheRefreshedProfileForTheSameAccount(
        string? credType, string? credTier, string? profType, string? profTier,
        string? credOrg, string? profOrg, string? expectedType, string? expectedTier)
        => Assert.Equal((expectedType, expectedTier),
            ClaudeUsageTray.ViewModels.MainViewModel.ChooseClaudePlan((credType, credTier), (profType, profTier), credOrg, profOrg));
}
