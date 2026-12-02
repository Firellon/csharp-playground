namespace Playground.Tests;

public class BoundedEventProcessorTests
{
    [Fact]
    public async Task PropagatesOriginalException_WhenHandlerThrows()
    {
        var sourceDisposed = false;
        var consumedItems = new List<int>();
        var invalidDataException = new InvalidDataException("Invalid data passed");
        var thirdItemReached = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseHandler = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously);

        var processingTask = BoundedEventProcessor.ProcessAsync(Source(), Handler, 1, CancellationToken.None);
        
        await thirdItemReached.Task.WaitAsync(
            TimeSpan.FromSeconds(5));
        releaseHandler.TrySetResult(true);
        
        var exception = await Assert.ThrowsAsync<InvalidDataException>(
            async () => await processingTask.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Same(invalidDataException, exception);
        Assert.Equal(new[] { 1 }, consumedItems);
        Assert.True(sourceDisposed);
        
        async IAsyncEnumerable<int> Source()
        {
            try
            {
                yield return 1;
                yield return 2;
                thirdItemReached.TrySetResult(true);
                yield return 3;
                yield return 4;
            }
            finally
            {
                sourceDisposed = true;
            }
        }

        async Task Handler(int value, CancellationToken token)
        {
            consumedItems.Add(value);
            await releaseHandler.Task;
            throw invalidDataException;
        }
    }

    
}