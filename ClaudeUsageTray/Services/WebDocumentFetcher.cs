using System.Diagnostics;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace ClaudeUsageTray.Services;

/// <summary>
/// 앱 전용 WebView2 세션에서 사이트 문서를 열고 그 문서 안에서 API 를 <c>fetch</c> 로 부르는 공통부(#356).
/// Console 크레딧(<see cref="ClaudeConsoleCreditService"/>)과 OpenCode 웹 사용량(<see cref="OpenCodeWebUsageService"/>)이
/// 같이 쓴다 — 두 곳에 같은 코드를 두면 한쪽만 고쳐 어긋나기 쉬웠다. 쿠키가 앱 밖으로 나가지 않도록 요청은 늘 문서 안에서
/// 보내고, 결과는 웹 메시지로 돌려받는다. 모든 멤버는 WebView2 를 만든 UI 스레드에서 부른다.
/// </summary>
internal sealed class WebDocumentFetcher
{
    private readonly Func<string?, bool> _isAllowedOrigin;
    private readonly TimeSpan _fetchTimeout;
    private readonly string _logName;
    private readonly Dictionary<string, TaskCompletionSource<ConsoleResponse>> _pending = new();

    /// <param name="isAllowedOrigin">쿠키와 함께 API 를 불러도 되는 문서 주소인가 — 그 밖의 문서에서는 부르지 않고, 그 밖에서 온 메시지는 버린다.</param>
    /// <param name="fetchTimeout">요청 하나를 기다리는 시간. 넘으면 응답 없음(상태 0).</param>
    /// <param name="logName">스크립트 실행 실패를 남길 때 쓰는 이름.</param>
    public WebDocumentFetcher(Func<string?, bool> isAllowedOrigin, TimeSpan fetchTimeout, string logName)
    {
        _isAllowedOrigin = isAllowedOrigin;
        _fetchTimeout = fetchTimeout;
        _logName = logName;
    }

    internal int PendingCount => _pending.Count;

    /// <summary>
    /// 문서를 연다. 직전 문서의 늦은 탐색이 끝나며 오는 완료 이벤트를 이번 탐색으로 착각하지 않도록 탐색 ID 로 짝짓는다.
    /// WPF <c>Source</c> 에 같은 주소를 다시 넣으면 탐색이 일어나지 않으므로(#130) CoreWebView2 에 매번 탐색을 요청한다.
    /// </summary>
    public static async Task<CoreWebView2NavigationCompletedEventArgs> NavigateAsync(
        CoreWebView2 core, Uri uri, CancellationToken cancellationToken)
    {
        var completion = new TaskCompletionSource<CoreWebView2NavigationCompletedEventArgs>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        ulong? navigationId = null;

        void OnStarting(object? sender, CoreWebView2NavigationStartingEventArgs args)
        {
            if (navigationId == null && args.Uri == uri.AbsoluteUri) navigationId = args.NavigationId;
        }

        void OnCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs args)
        {
            if (args.NavigationId == navigationId) completion.TrySetResult(args);
        }

        core.NavigationStarting += OnStarting;
        core.NavigationCompleted += OnCompleted;
        try
        {
            core.Navigate(uri.AbsoluteUri);
            using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
            return await completion.Task;
        }
        finally
        {
            core.NavigationStarting -= OnStarting;
            core.NavigationCompleted -= OnCompleted;
        }
    }

    /// <summary>
    /// 지금 열린 문서 안에서 API 하나를 부른다. 허용한 문서가 아니거나, 응답을 못 받으면(네트워크·시간 초과·문서 전환) 상태 0.
    /// </summary>
    /// <param name="buildScript">요청 ID 를 받아 실행할 스크립트를 만든다 — 스크립트는 결과를 <c>{id, status, body}</c> 웹 메시지로 보낸다.</param>
    public Task<ConsoleResponse> FetchAsync(CoreWebView2? core, Func<string, string> buildScript, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (core == null || !_isAllowedOrigin(core.Source)) return Task.FromResult(ConsoleResponse.NoResponse);
        return FetchCoreAsync(script => core.ExecuteScriptAsync(script), buildScript, cancellationToken);
    }

    /// <summary>요청 하나의 기다림 — 스크립트 실행을 바꿔 끼워 WebView2 없이 시험한다.</summary>
    internal async Task<ConsoleResponse> FetchCoreAsync(
        Func<string, Task> execute, Func<string, string> buildScript, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid().ToString("N");
        var completion = new TaskCompletionSource<ConsoleResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pending[id] = completion;
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(_fetchTimeout);
            using var registration = timeout.Token.Register(() => completion.TrySetResult(ConsoleResponse.NoResponse));
            try
            {
                await execute(buildScript(id));
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // 문서 교체·렌더러 재시작 중 실행이 거절될 수 있다. 로그인 창이 이 한 번 때문에 닫히지 않도록
                // 응답 없음으로 돌려 다음 확인에서 다시 본다.
                Trace.TraceWarning($"{_logName} script could not run: {ex.Message}");
                return ConsoleResponse.NoResponse;
            }
            var response = await completion.Task;
            cancellationToken.ThrowIfCancellationRequested();
            return response;
        }
        finally
        {
            _pending.Remove(id);
        }
    }

    /// <summary><c>WebMessageReceived</c> 처리기 — 허용한 문서에서 온, 기다리는 요청의 결과만 받는다.</summary>
    public void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs args)
    {
        if (!_isAllowedOrigin(args.Source)) return;
        string message;
        try
        {
            message = args.TryGetWebMessageAsString();
        }
        catch (ArgumentException)
        {
            return;
        }
        Deliver(message);
    }

    /// <summary>웹 메시지 하나를 기다리는 요청에 넘긴다. 모르는 ID·형식이 틀린 메시지는 버린다.</summary>
    internal bool Deliver(string? message)
    {
        if (ParseMessage(message) is not { } fetched || !_pending.Remove(fetched.Id, out var completion)) return false;
        completion.TrySetResult(fetched.Response);
        return true;
    }

    /// <summary>읽기를 끝낼 때 — 아직 기다리는 요청은 응답 없음으로 끝낸다.</summary>
    public void AbandonPending()
    {
        foreach (var pending in _pending.Values) pending.TrySetResult(ConsoleResponse.NoResponse);
        _pending.Clear();
    }

    internal static (string Id, ConsoleResponse Response)? ParseMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message)) return null;
        try
        {
            using var document = JsonDocument.Parse(message);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String
                || !root.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.Number
                || !status.TryGetInt32(out var code))
                return null;
            var body = root.TryGetProperty("body", out var text) && text.ValueKind == JsonValueKind.String
                ? text.GetString() ?? ""
                : "";
            return (id.GetString()!, new ConsoleResponse(code, body));
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// 로그인 창을 마우스가 있는 화면 가운데로 꺼내 앞에 보인다. 처음에만 맨 위로 올리고, 화면이 한가해지면 풀어 다른 창을
    /// 가리지 않게 한다.
    /// </summary>
    public static void ShowLoginWindow(Window window)
    {
        var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
        var dpi = VisualTreeHelper.GetDpi(window);
        var workingArea = new Rect(
            screen.WorkingArea.Left / dpi.DpiScaleX,
            screen.WorkingArea.Top / dpi.DpiScaleY,
            screen.WorkingArea.Width / dpi.DpiScaleX,
            screen.WorkingArea.Height / dpi.DpiScaleY);
        var bounds = CenterWithinWorkArea(workingArea, new System.Windows.Size(window.Width, window.Height));

        window.WindowState = WindowState.Normal;
        window.Width = bounds.Width;
        window.Height = bounds.Height;
        window.Left = bounds.Left;
        window.Top = bounds.Top;
        window.Opacity = 1;
        window.ShowInTaskbar = true;
        window.Topmost = true;
        window.Show();
        window.Activate();
        _ = window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () => window.Topmost = false);
    }

    internal static Rect CenterWithinWorkArea(Rect workArea, System.Windows.Size requestedSize)
    {
        var width = Math.Min(requestedSize.Width, workArea.Width);
        var height = Math.Min(requestedSize.Height, workArea.Height);
        return new Rect(
            workArea.Left + Math.Max(0, (workArea.Width - width) / 2),
            workArea.Top + Math.Max(0, (workArea.Height - height) / 2),
            width,
            height);
    }
}

/// <summary>문서 안 API 한 번의 응답. 네트워크·시간 초과·문서 전환으로 응답을 못 받았으면 상태 0.</summary>
internal readonly record struct ConsoleResponse(int Status, string Body)
{
    public static ConsoleResponse NoResponse => new(0, "");
}
