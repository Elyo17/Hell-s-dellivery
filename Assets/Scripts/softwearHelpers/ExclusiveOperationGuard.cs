using System;
using System.Threading;

public sealed class ExclusiveOperationGuard
{
    private CancellationTokenSource _currentCancellationSource;
    private Action _cancelCurrentOperation;

    public bool IsBusy => _currentCancellationSource != null;

    public void RunExclusive(
        Action<CancellationToken> startOperation,
        Action cancelCurrentOperation = null)
    {
        CancelCurrent();

        var cancellationSource = new CancellationTokenSource();
        _currentCancellationSource = cancellationSource;
        _cancelCurrentOperation = cancelCurrentOperation;

        try
        {
            startOperation(cancellationSource.Token);
        }
        catch
        {
            Complete(cancellationSource);
            throw;
        }
    }

    public void CancelCurrent()
    {
        var cancellationSource = _currentCancellationSource;
        var cancelCurrentOperation = _cancelCurrentOperation;
        if (cancellationSource == null) return;

        _currentCancellationSource = null;
        _cancelCurrentOperation = null;

        cancelCurrentOperation?.Invoke();
        cancellationSource.Cancel();
        cancellationSource.Dispose();
    }

    public void Complete(CancellationToken token)
    {
        if (_currentCancellationSource == null || _currentCancellationSource.Token != token) return;
        Complete(_currentCancellationSource);
    }

    private void Complete(CancellationTokenSource expectedSource)
    {
        if (_currentCancellationSource != expectedSource) return;

        _currentCancellationSource = null;
        _cancelCurrentOperation = null;
        expectedSource.Dispose();
    }
}