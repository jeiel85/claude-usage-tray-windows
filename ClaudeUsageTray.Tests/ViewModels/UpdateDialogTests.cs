using ClaudeUsageTray.Views;
using Xunit;

namespace ClaudeUsageTray.Tests.ViewModels;

[Collection("WpfTests")]
[Trait("Category", "Integration")]
public class UpdateDialogTests
{
    // v1.33.8 회귀 방지: UpdateDialog 가 참조하는 StaticResource(DangerBrush 등)가 하나라도
    // 정의돼 있지 않으면 InitializeComponent() 가 XamlParseException 을 던진다. 그러면 모달이
    // 생성조차 되지 못해 "업데이트가 열리지 않는" 버그가 된다(v1.32.4~v1.33.7 실제 원인).
    // 창을 띄우지 않고 생성만 해도 BAML 로드 시점에 모든 StaticResource 가 해석되므로 이 테스트로 충분하다.
    [Fact]
    public async Task Constructs_WithoutMissingStaticResource()
    {
        await WpfTestHost.RunAsync(() =>
        {
            UpdateDialog? dialog = null;
            var ex = Record.Exception(() =>
            {
                // 마크다운 렌더러(**bold**, `code`, ## 헤더, - 리스트)도 함께 통과시킨다.
                dialog = new UpdateDialog(
                    "v9.9.9",
                    "## v9.9.9\n- **bold** item with `code`\n- plain item",
                    onSkip: () => { });
            });

            Assert.Null(ex);
            Assert.NotNull(dialog);
        });
    }

    // 카운트다운이 끝나면 사용자가 "지금 업데이트"를 누르지 않아도 설치가 시작돼야 한다.
    // StartedAutomatically 는 호출부가 무한 재시도 방지 표식을 남기는 기준이라 함께 검증한다.
    [Fact]
    public async Task Countdown_StartsUpdateAutomatically_WhenItExpires()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        UpdateDialog? dialog = null;

        await WpfTestHost.RunAsync(() =>
        {
            dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { }, autoUpdateSeconds: 1);
            dialog.OnUpdateRequested += () => started.TrySetResult(dialog!.StartedAutomatically);
        });

        var finished = await Task.WhenAny(started.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.Same(started.Task, finished);
        Assert.True(await started.Task);

        await WpfTestHost.RunAsync(() => dialog!.Close());
    }

    // #300: 받기 직전 재확인에서 더 새 버전으로 바뀌면 제목·노트도 그 버전이어야 한다. 백그라운드 스레드에서 부른다.
    [Fact]
    public async Task ChangeVersion_ShowsTheVersionActuallyBeingInstalled()
    {
        UpdateDialog? dialog = null;
        await WpfTestHost.RunAsync(() =>
            dialog = new UpdateDialog("v1.41.0", "## v1.41.0\n- forty-one", onSkip: () => { }));

        await Task.Run(() => dialog!.ChangeVersion("v1.42.0", "## v1.42.0\n- forty-two"));

        await WpfTestHost.RunAsync(() =>
        {
            Assert.EndsWith("v1.42.0", dialog!.TitleText.Text);
            var notes = new System.Windows.Documents.TextRange(
                dialog.NotesRichText.Document.ContentStart, dialog.NotesRichText.Document.ContentEnd).Text;
            Assert.Contains("forty-two", notes);
            Assert.DoesNotContain("forty-one", notes);

            dialog.ChangeVersion("v1.43.0", "");
            notes = new System.Windows.Documents.TextRange(
                dialog.NotesRichText.Document.ContentStart, dialog.NotesRichText.Document.ContentEnd).Text;
            Assert.DoesNotContain("forty-two", notes); // 노트가 없는 버전이면 옛 노트를 남기지 않는다
            dialog.Close();
        });
    }

    // autoUpdateSeconds 를 주지 않으면(수동 확인 경로, 또는 직전 자동 적용이 실패한 버전)
    // 모달은 스스로 설치를 시작하지 않아야 한다.
    [Fact]
    public async Task NoCountdown_DoesNotStartUpdateOnItsOwn()
    {
        var requested = false;
        UpdateDialog? dialog = null;

        await WpfTestHost.RunAsync(() =>
        {
            dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { });
            dialog.OnUpdateRequested += () => requested = true;
        });

        await Task.Delay(TimeSpan.FromSeconds(1.5));

        Assert.False(requested);
        Assert.False(dialog!.StartedAutomatically);

        await WpfTestHost.RunAsync(() => dialog!.Close());
    }

    // #97: 대화상자를 만지면(누르기) 읽는 중으로 보고 자동 설치를 멈춘다 — 대기 하한(10초)이 짧아도 시간 압박이 사라진다.
    [Fact]
    public async Task TouchingTheDialog_PausesTheCountdown()
    {
        var requested = false;
        UpdateDialog? dialog = null;

        await WpfTestHost.RunAsync(() =>
        {
            dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { }, autoUpdateSeconds: 1);
            dialog.OnUpdateRequested += () => requested = true;
            dialog.NotesRichText.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = System.Windows.UIElement.PreviewMouseDownEvent,
            });
        });

        await Task.Delay(TimeSpan.FromSeconds(2));

        await WpfTestHost.RunAsync(() =>
        {
            Assert.False(requested);
            Assert.Equal(ClaudeUsageTray.Services.Loc.AutoUpdateCountdownPaused, dialog!.CountdownText.Text);
            dialog.Close();
        });
    }

    // #97: 최소화는 치워 두는 것이라 카운트다운을 멈추지 않는다.
    [Fact]
    public async Task Minimizing_DoesNotPauseTheCountdown()
    {
        var started = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        UpdateDialog? dialog = null;

        await WpfTestHost.RunAsync(() =>
        {
            dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { }, autoUpdateSeconds: 1);
            dialog.OnUpdateRequested += () => started.TrySetResult(true);
            dialog.MinimizeBtn.RaiseEvent(new System.Windows.Input.MouseButtonEventArgs(
                System.Windows.Input.Mouse.PrimaryDevice, 0, System.Windows.Input.MouseButton.Left)
            {
                RoutedEvent = System.Windows.UIElement.PreviewMouseDownEvent,
            });
        });

        Assert.Same(started.Task, await Task.WhenAny(started.Task, Task.Delay(TimeSpan.FromSeconds(10))));
        await WpfTestHost.RunAsync(() => dialog!.Close());
    }

    // #89: 받기가 시작되면 [취소]와 창 닫기가 받기를 멈추는 토큰을 취소한다.
    [Fact]
    public async Task CancelButtonAndClosing_CancelTheDownload()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { });
            var token = CancellationToken.None;
            dialog.OnUpdateRequested += () => token = dialog.DownloadCancellation;

            Click(dialog.UpdateBtn);
            Assert.True(token.CanBeCanceled);
            Assert.False(token.IsCancellationRequested);
            Assert.Equal(System.Windows.Visibility.Visible, dialog.CancelDownloadBtn.Visibility);

            Click(dialog.CancelDownloadBtn);
            Assert.True(token.IsCancellationRequested);

            // 실패·취소 뒤 다시 누르면 새 토큰으로 받는다. 이번에는 창을 닫아 멈춘다.
            dialog.ShowError("cancelled");
            Click(dialog.UpdateBtn);
            var second = token;
            Assert.False(second.IsCancellationRequested);
            dialog.Close();
            Assert.True(second.IsCancellationRequested);
        });
    }

    // 교체·재시작 단계에 들어가면 더는 멈출 수 없으므로 취소 버튼을 숨긴다.
    [Fact]
    public async Task BeginApplying_HidesTheCancelButton()
    {
        await WpfTestHost.RunAsync(() =>
        {
            var dialog = new UpdateDialog("v9.9.9", "- note", onSkip: () => { });
            Click(dialog.UpdateBtn);
            dialog.BeginApplying("restarting");
            Assert.Equal(System.Windows.Visibility.Collapsed, dialog.CancelDownloadBtn.Visibility);
            Assert.Equal("restarting", dialog.StatusText.Text);
            dialog.Close();
        });
    }

    private static void Click(System.Windows.Controls.Button button) =>
        button.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
}
