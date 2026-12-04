namespace Lume.Protection.Core;

public enum ProtectionLockState
{
    Inactive,
    Active,
    Waiting,
    ReadyToConfirm
}

public enum ProtectionChangeResult
{
    Applied,
    NotReady,
    RequestNotFound
}

public sealed record ProtectionChangeRequest(
    Guid Id,
    DateTimeOffset RequestedAt,
    DateTimeOffset AvailableAt);

public sealed record ProtectionLockSnapshot(
    ProtectionLockState State,
    ProtectionChangeRequest? PendingRequest);

/// <summary>
/// In-memory Protection Lock workflow. It models an intentional delay; it does not enforce
/// operating-system restrictions, persist state, authenticate a person, or contact another person.
/// </summary>
public sealed class ProtectionLockCoordinator
{
    private readonly object _sync = new();
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _changeDelay;
    private bool _isActive;
    private ProtectionChangeRequest? _pendingRequest;

    public ProtectionLockCoordinator(TimeSpan changeDelay, TimeProvider? timeProvider = null)
    {
        if (changeDelay < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(changeDelay), "The change delay cannot be negative.");
        }

        _changeDelay = changeDelay;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public ProtectionLockSnapshot GetSnapshot()
    {
        lock (_sync)
        {
            if (!_isActive)
            {
                return new ProtectionLockSnapshot(ProtectionLockState.Inactive, null);
            }

            if (_pendingRequest is null)
            {
                return new ProtectionLockSnapshot(ProtectionLockState.Active, null);
            }

            var state = _timeProvider.GetUtcNow() >= _pendingRequest.AvailableAt
                ? ProtectionLockState.ReadyToConfirm
                : ProtectionLockState.Waiting;

            return new ProtectionLockSnapshot(state, _pendingRequest);
        }
    }

    public void Activate()
    {
        lock (_sync)
        {
            _isActive = true;
            _pendingRequest = null;
        }
    }

    public ProtectionChangeRequest RequestPause()
    {
        lock (_sync)
        {
            if (!_isActive)
            {
                throw new InvalidOperationException("Protection Lock must be active before requesting a pause.");
            }

            if (_pendingRequest is not null)
            {
                return _pendingRequest;
            }

            var requestedAt = _timeProvider.GetUtcNow();
            _pendingRequest = new ProtectionChangeRequest(
                Guid.NewGuid(),
                requestedAt,
                requestedAt + _changeDelay);

            return _pendingRequest;
        }
    }

    public bool CancelRequest(Guid requestId)
    {
        lock (_sync)
        {
            if (_pendingRequest?.Id != requestId)
            {
                return false;
            }

            _pendingRequest = null;
            return true;
        }
    }

    public ProtectionChangeResult ConfirmPause(Guid requestId)
    {
        lock (_sync)
        {
            if (!_isActive || _pendingRequest?.Id != requestId)
            {
                return ProtectionChangeResult.RequestNotFound;
            }

            if (_timeProvider.GetUtcNow() < _pendingRequest.AvailableAt)
            {
                return ProtectionChangeResult.NotReady;
            }

            _isActive = false;
            _pendingRequest = null;
            return ProtectionChangeResult.Applied;
        }
    }
}
