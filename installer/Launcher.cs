// 설치·제거 프로그램(Inno Setup)을 본인만 쓸 수 있는 폴더에서 돌리는 실행기(#390, docs/DECISIONS.md D-7).
//
// Inno Setup 은 설치 엔진을 임시 폴더에 풀어 실행하고, 관리자가 아니면 그 폴더의 권한을 좁히지 않는다. %TEMP% 에 다른 계정의 수정
// 권한이 있는 PC(#388 실측)에서는 그 계정이 엔진을 바꿔치기해 이 사용자 권한으로 실행시킬 수 있다. 그래서 상속을 끊은 폴더를 만들고
// TMP 를 거기로 돌린 채 Inno 를 실행한다.
//
// 소스 하나로 두 exe 를 만든다(tools/build-installer.ps1):
//   ClaudeUsageTray-Setup.exe - 진짜 설치 파일을 리소스 "setup.exe" 로 품는다. 끝날 때까지 기다리고 종료 코드를 넘긴다.
//   uninstall.exe             - 품은 것이 없으면 옆의 unins000.exe 를 돌린다. 자기도 지워져야 하므로 기다리지 않는다.
// Windows 에 들어 있는 .NET Framework 4 로 돌고 그 컴파일러(C# 5)로 만든다 - .NET 런타임이 없는 PC 에서도 떠야 한다.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

static class Launcher
{
    [STAThread]
    static int Main()
    {
        string arguments = ArgumentTail(Environment.CommandLine);
        try
        {
            string root = PrivateRoot();
            string work = Path.Combine(root, Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("setup.exe"))
            {
                if (payload == null)
                {
                    string folder = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
                    Start(Path.Combine(folder, "unins000.exe"), arguments, work).Dispose();
                    return 0;
                }

                DeleteLeftovers(root, work);
                string setup = Path.Combine(work, "ClaudeUsageTray-Setup.exe");
                using (FileStream file = new FileStream(setup, FileMode.CreateNew, FileAccess.Write)) payload.CopyTo(file);
                int exitCode;
                using (Process process = Start(setup, arguments, work))
                {
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
                for (int attempt = 0; attempt < 10 && !TryDelete(work); attempt++) Thread.Sleep(200);
                return exitCode;
            }
        }
        catch (Exception ex)
        {
            // 안전한 폴더를 못 만들면 %TEMP% 로 돌아가지 않고 멈춘다.
            if (arguments.IndexOf("SILENT", StringComparison.OrdinalIgnoreCase) < 0)
                MessageBox.Show(
                    (CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko" ? "시작하지 못했습니다." : "Could not start.") + "\n\n" + ex.Message,
                    "Claude Usage Tray", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }

    /// 앱의 PrivateFolder 와 같은 권한: 상속을 끊고 본인·SYSTEM·Administrators 만.
    static string PrivateRoot()
    {
        DirectorySecurity security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        foreach (SecurityIdentifier sid in new[]
        {
            WindowsIdentity.GetCurrent().User,
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null)
        })
            security.AddAccessRule(new FileSystemAccessRule(sid, FileSystemRights.FullControl,
                InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit, PropagationFlags.None, AccessControlType.Allow));

        string path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ClaudeUsageTray", "setup");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        Directory.CreateDirectory(path, security);
        Directory.SetAccessControl(path, security); // 이미 있던 폴더도 맞춘다
        return path;
    }

    static Process Start(string exe, string arguments, string temp)
    {
        ProcessStartInfo info = new ProcessStartInfo(exe, arguments);
        info.UseShellExecute = false;
        // 설치가 끝나고 켜는 앱은 원래 %TEMP% 를 써야 한다 - 설치 스크립트가 이 값으로 되돌린다.
        info.EnvironmentVariables["CUT_TMP"] = Environment.GetEnvironmentVariable("TMP");
        info.EnvironmentVariables["CUT_TEMP"] = Environment.GetEnvironmentVariable("TEMP");
        info.EnvironmentVariables["TMP"] = temp;
        info.EnvironmentVariables["TEMP"] = temp;
        return Process.Start(info);
    }

    /// 지난 제거가 남긴 폴더를 지운다(제거 프로그램은 자기 자신을 지우지 못한다). 쓰는 중이면 남는다.
    static void DeleteLeftovers(string root, string keep)
    {
        foreach (string folder in Directory.GetDirectories(root))
            if (!string.Equals(folder, keep, StringComparison.OrdinalIgnoreCase)) TryDelete(folder);
    }

    static bool TryDelete(string folder)
    {
        try { Directory.Delete(folder, true); return true; }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
    }

    /// 받은 인수를 따옴표까지 그대로 넘기려고 명령줄에서 exe 경로만 뗀다.
    static string ArgumentTail(string commandLine)
    {
        int end = commandLine.StartsWith("\"") ? commandLine.IndexOf('"', 1) + 1 : commandLine.IndexOf(' ');
        return end <= 0 ? "" : commandLine.Substring(end).TrimStart();
    }
}
