namespace MDFileViewer.Core.Services;

/// <summary>
/// 오래 걸리는 파일 작업을 화면 스레드 밖에서 돌린다 (02 §17.33, 2026-12-05 리뷰). 셸의 파일 작업(휴지통, 진행 창)은 STA 스레드에서
/// 불러야 하므로(SHFileOperation 문서) 스레드 풀이 아니라 STA 스레드를 하나 띄운다. 끝나면 부른 쪽의 문맥(화면 스레드)에서 이어진다.
/// </summary>
public static class StaWorker
{
    private const string ThreadName = "MDFileViewer file work";

    public static Task RunAsync(Action work)
    {
        ArgumentNullException.ThrowIfNull(work);

        // 이어지는 코드가 이 스레드에서 돌지 않게 한다 — 기다리는 쪽의 문맥으로 넘긴다
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                work();
                done.SetResult();
            }
            catch (Exception exception)
            {
                done.SetException(exception);
            }
        })
        {
            IsBackground = true,
            Name = ThreadName,
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return done.Task;
    }
}
