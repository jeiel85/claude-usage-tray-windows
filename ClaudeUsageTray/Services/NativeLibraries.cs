using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Web.WebView2.Core;

namespace ClaudeUsageTray.Services;

/// <summary>
/// exe 안에 넣어 둔 네이티브 DLL(SQLite·WebView2 로더)을 <see cref="PrivateFolder"/> 에 풀어 불러온다.
/// .NET 단일 파일의 자동 풀기(<c>IncludeNativeLibrariesForSelfExtract</c>)는 <c>%TEMP%\.net</c> 에 풀고, 이미 있는 파일은 내용을
/// 확인하지 않고 불러온다 — %TEMP% 를 쓸 수 있는 다른 계정이 DLL 을 바꿔 두면 그대로 실행된다(#388). 그래서 쓰지 않는다.
/// </summary>
internal static class NativeLibraries
{
    private const string Sqlite = "e_sqlite3.dll";
    private const string WebView2Loader = "WebView2Loader.dll";

    /// <summary>SQLite·WebView2 를 쓰기 전에 한 번 부른다. 배포본은 x64 뿐이라 다른 아키텍처(개발 빌드)는 .NET 기본 탐색에 맡긴다.</summary>
    public static void Load()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64) return;
        var folder = Extract(PrivateFolder.Ensure("native"));
        // 같은 이름의 모듈이 이미 올라와 있으면 이후의 DllImport("e_sqlite3") 는 그것을 쓴다.
        NativeLibrary.Load(Path.Combine(folder, Sqlite));
        CoreWebView2Environment.SetLoaderDllFolderPath(folder);
    }

    /// <summary>
    /// Input : 본인 전용 폴더
    /// Output: DLL 이 풀린 하위 폴더. 이름이 내용의 해시라 버전이 다른 앱이 떠 있어도(DLL 이 잠겨 있어도) 겹치지 않는다.
    ///         이미 있는 파일도 내용이 다르면 다시 쓰고, 다른 버전의 폴더는 지운다(쓰는 중이면 남김)
    /// </summary>
    internal static string Extract(string folder)
    {
        var files = new[] { Sqlite, WebView2Loader }.Select(name => (Name: name, Bytes: ReadEmbedded(name))).ToList();
        var version = Convert.ToHexString(SHA256.HashData(files.SelectMany(f => SHA256.HashData(f.Bytes)).ToArray()))[..16];
        var target = Directory.CreateDirectory(Path.Combine(folder, version)).FullName;
        foreach (var (name, bytes) in files)
        {
            var path = Path.Combine(target, name);
            if (!File.Exists(path) || !File.ReadAllBytes(path).AsSpan().SequenceEqual(bytes)) File.WriteAllBytes(path, bytes);
        }

        foreach (var other in Directory.GetDirectories(folder).Where(d => !string.Equals(d, target, StringComparison.OrdinalIgnoreCase)))
            try { Directory.Delete(other, recursive: true); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        return target;
    }

    private static byte[] ReadEmbedded(string name)
    {
        using var resource = typeof(NativeLibraries).Assembly.GetManifestResourceStream($"native/{name}")
            ?? throw new InvalidOperationException($"{name} is not embedded.");
        var bytes = new byte[resource.Length];
        resource.ReadExactly(bytes);
        return bytes;
    }
}
