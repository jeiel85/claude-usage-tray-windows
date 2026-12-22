using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;
using ClaudeUsageTray.Services;
using Xunit;

namespace ClaudeUsageTray.Tests.Services;

/// <summary>앱이 실행할 파일을 두는 본인 전용 폴더와, %TEMP% 에서 따라온 권한 되돌리기(#388).</summary>
public class PrivateFolderTests : IDisposable
{
    private static readonly SecurityIdentifier Everyone = new(WellKnownSidType.WorldSid, null);
    private readonly DirectoryInfo _dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"cut-private-{Guid.NewGuid():N}"));

    public PrivateFolderTests() => Allow(_dir, Everyone); // 누구나 고칠 수 있는 %TEMP% 를 흉내 낸다

    public void Dispose()
    {
        try { _dir.Delete(recursive: true); } catch (IOException) { }
    }

    private static void Allow(DirectoryInfo dir, SecurityIdentifier sid)
    {
        var acl = dir.GetAccessControl();
        acl.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.Modify,
            InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));
        dir.SetAccessControl(acl);
    }

    private static HashSet<IdentityReference> Sids(FileSystemSecurity acl) =>
        acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).Cast<FileSystemAccessRule>().Select(r => r.IdentityReference).ToHashSet();

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // 이미 느슨한 권한으로 있던 폴더도 다시 조인다
    public void Ensure_LeavesOnlyTheUserSystemAndAdministrators(bool existsAlready)
    {
        if (existsAlready) _dir.CreateSubdirectory("app");

        var folder = PrivateFolder.Ensure("app", _dir.FullName);
        File.WriteAllText(Path.Combine(folder, "run.exe"), "x");

        HashSet<IdentityReference> expected =
        [
            WindowsIdentity.GetCurrent().User!,
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
        ];
        Assert.Equal(expected, Sids(new DirectoryInfo(folder).GetAccessControl()));
        Assert.Equal(expected, Sids(new FileInfo(Path.Combine(folder, "run.exe")).GetAccessControl()));
    }

    // v1.81.2 이하가 %TEMP% 에서 옮겨 놓은 exe.
    [Fact]
    public void RestoreInheritedAccess_DropsPermissionsCarriedFromAnotherFolder()
    {
        var exe = Path.Combine(PrivateFolder.Ensure("app", _dir.FullName), "app.exe");
        var downloaded = Path.Combine(_dir.FullName, "new.exe");
        File.WriteAllText(downloaded, "x");
        File.Move(downloaded, exe);
        Assert.Contains(Everyone, Sids(new FileInfo(exe).GetAccessControl())); // 전제: 이동은 권한을 달고 온다

        Assert.True(PrivateFolder.RestoreInheritedAccess(exe));
        Assert.DoesNotContain(Everyone, Sids(new FileInfo(exe).GetAccessControl()));
        Assert.False(PrivateFolder.RestoreInheritedAccess(exe)); // 두 번째부터는 할 일이 없다
    }

    [Fact]
    public void RestoreInheritedAccess_LeavesPermissionsTheUserSet()
    {
        var exe = new FileInfo(Path.Combine(PrivateFolder.Ensure("app", _dir.FullName), "app.exe"));
        File.WriteAllText(exe.FullName, "x");
        var acl = exe.GetAccessControl();
        acl.AddAccessRule(new FileSystemAccessRule(Everyone, FileSystemRights.Modify, AccessControlType.Allow));
        exe.SetAccessControl(acl);

        Assert.False(PrivateFolder.RestoreInheritedAccess(exe.FullName));
        Assert.Contains(Everyone, Sids(exe.GetAccessControl()));
    }

    [Fact]
    public void NativeLibraries_Extract_ReplacesTamperedFilesAndOldVersions()
    {
        var root = PrivateFolder.Ensure("native", _dir.FullName);
        var target = NativeLibraries.Extract(root);
        var sqlite = Path.Combine(target, "e_sqlite3.dll");
        var original = File.ReadAllBytes(sqlite);
        Assert.True(File.Exists(Path.Combine(target, "WebView2Loader.dll")));

        File.WriteAllText(sqlite, "tampered");
        Directory.CreateDirectory(Path.Combine(root, "old-version"));
        Assert.Equal(target, NativeLibraries.Extract(root));

        Assert.Equal(original, File.ReadAllBytes(sqlite));
        Assert.Equal(target, Assert.Single(Directory.GetDirectories(root)));
    }

    // 단일 파일 자동 풀기를 다시 켜면 DLL 이 %TEMP%\.net 에서 불려 온다.
    [Fact]
    public void Project_DoesNotSelfExtractNativeLibrariesToTemp()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "ClaudeUsageTray", "ClaudeUsageTray.csproj"))) dir = dir.Parent;
        var project = File.ReadAllText(Path.Combine(dir!.FullName, "ClaudeUsageTray", "ClaudeUsageTray.csproj"));
        Assert.Contains("<IncludeNativeLibrariesForSelfExtract>false</IncludeNativeLibrariesForSelfExtract>", project);
    }
}
