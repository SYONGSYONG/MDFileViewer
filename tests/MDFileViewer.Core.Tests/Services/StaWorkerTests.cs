using MDFileViewer.Core.Services;

namespace MDFileViewer.Core.Tests.Services;

/// <summary>오래 걸리는 파일 작업을 STA 스레드에서 돌리기 (02 §17.33).</summary>
public sealed class StaWorkerTests
{
    [Fact]
    public async Task RunAsync_RunsOnAnotherStaThread()
    {
        // Arrange
        var callerThread = Environment.CurrentManagedThreadId;
        var workThread = 0;
        var apartment = ApartmentState.Unknown;

        // Act
        await StaWorker.RunAsync(() =>
        {
            workThread = Environment.CurrentManagedThreadId;
            apartment = Thread.CurrentThread.GetApartmentState();
        });

        // Assert — 셸의 파일 작업은 STA에서 불러야 한다
        Assert.NotEqual(callerThread, workThread);
        Assert.Equal(ApartmentState.STA, apartment);
    }

    [Fact]
    public async Task RunAsync_PassesFailuresAndCancellationToTheCaller()
    {
        await Assert.ThrowsAsync<IOException>(() => StaWorker.RunAsync(() => throw new IOException("실패")));
        await Assert.ThrowsAsync<OperationCanceledException>(() => StaWorker.RunAsync(() => throw new OperationCanceledException()));
    }
}
