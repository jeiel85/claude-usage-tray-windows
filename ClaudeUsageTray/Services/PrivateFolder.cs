using System.IO;
using System.Security.AccessControl;
using System.Security.Principal;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 앱이 실행할 파일(업데이트 exe·교체 스크립트·네이티브 DLL)을 두는 본인 전용 폴더(<c>docs/DECISIONS.md</c> D-6).
/// <c>%TEMP%</c> 는 쓰지 않는다 — 다른 도구(예: 코드 샌드박스)가 거기에 다른 계정의 수정 권한을 주는 PC 가 있어(#388 실측),
/// 그 계정이 서명을 확인한 뒤의 파일을 바꿔치기해 이 사용자 권한으로 실행시킬 수 있다.
/// </summary>
internal static class PrivateFolder
{
    private const InheritanceFlags ToChildren = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;

    /// <summary>파일을 바꾸거나 바꿀 권한을 얻을 수 있는 권한들.</summary>
    private const FileSystemRights ModifyRights = FileSystemRights.WriteData | FileSystemRights.AppendData
        | FileSystemRights.Delete | FileSystemRights.ChangePermissions | FileSystemRights.TakeOwnership;

    internal static string Root =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClaudeUsageTray");

    /// <summary>
    /// Input : 앱 폴더 아래 이름(root 는 테스트가 바꾼다)
    /// Output: 본인·SYSTEM·Administrators 만 접근하는 폴더의 경로. 이미 있으면 권한을 다시 맞춘다(상속은 끊는다)
    /// </summary>
    public static string Ensure(string name, string? root = null)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        foreach (var sid in new[]
                 {
                     WindowsIdentity.GetCurrent().User!,
                     new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
                     new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
                 })
            security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl, ToChildren, PropagationFlags.None, AccessControlType.Allow));

        var folder = new DirectoryInfo(Path.Combine(root ?? Root, name));
        folder.Parent!.Create();
        if (folder.Exists) folder.SetAccessControl(security);
        else folder.Create(security);
        return folder.FullName;
    }

    /// <summary>
    /// Input : 실행 파일 경로
    /// Output: 권한을 고쳤으면 true
    /// 핵심 로직: v1.81.2 이하의 업데이트는 exe 를 %TEMP% 에서 옮겨 왔고, 같은 드라이브 안의 이동은 %TEMP% 에서 상속한 권한을
    ///           그대로 달고 온다. 설치 폴더가 주지 않는 수정 권한이 "상속됨" 으로 붙어 있으면 설치 폴더에서 다시 상속한다.
    ///           사용자가 직접 넣은(상속이 아닌) 권한과 상속을 끊은 파일은 건드리지 않는다.
    /// </summary>
    public static bool RestoreInheritedAccess(string path)
    {
        var file = new FileInfo(path);
        var security = file.GetAccessControl(AccessControlSections.Access | AccessControlSections.Owner);
        if (security.AreAccessRulesProtected) return false;

        var fromFolder = Modifiers(file.Directory!.GetAccessControl(AccessControlSections.Access), r => r.InheritanceFlags.HasFlag(InheritanceFlags.ObjectInherit));
        if (fromFolder.Contains(new SecurityIdentifier(WellKnownSidType.CreatorOwnerSid, null))
            && security.GetOwner(typeof(SecurityIdentifier)) is SecurityIdentifier owner)
            fromFolder.Add(owner);
        if (Modifiers(security, r => r.IsInherited).IsSubsetOf(fromFolder)) return false;

        // 보호를 끈 채로 다시 쓰면 Windows 가 상속 항목을 지금 폴더 기준으로 새로 계산한다.
        security.SetAccessRuleProtection(isProtected: false, preserveInheritance: false);
        file.SetAccessControl(security);
        return true;
    }

    private static HashSet<SecurityIdentifier> Modifiers(FileSystemSecurity security, Func<FileSystemAccessRule, bool> match) =>
        security.GetAccessRules(includeExplicit: true, includeInherited: true, typeof(SecurityIdentifier))
            .Cast<FileSystemAccessRule>()
            .Where(r => r.AccessControlType == AccessControlType.Allow && (r.FileSystemRights & ModifyRights) != 0 && match(r))
            .Select(r => (SecurityIdentifier)r.IdentityReference)
            .ToHashSet();
}
