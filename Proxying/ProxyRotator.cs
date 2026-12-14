namespace XUI.Proxying;

/// <summary>
/// Thread-safe proxy rotator: sequential/random selection, time- and/or
/// use-count-based rotation triggers, and credential pairing from a user list.
/// Callers count each search/browse/request via <see cref="RecordUse"/>.
/// </summary>
public sealed class ProxyRotator
{
    private readonly object _sync = new();
    private readonly Func<DateTimeOffset> _clock;
    private List<ProxyEndpoint> _proxies = [];
    private List<ProxyCredential> _credentials = [];
    private int _currentIndex = -1;
    private int _credentialIndex;
    private ProxyCredential? _currentCredential;

    public ProxyRotator(Func<DateTimeOffset>? clock = null) =>
        _clock = clock ?? (() => DateTimeOffset.UtcNow);

    public RotationPolicy Policy { get; set; } = new();
    public CredentialMode CredentialMode { get; set; } = CredentialMode.None;

    public ProxyEndpoint? Current
    {
        get
        {
            lock (_sync)
            {
                return _proxies.Count == 0 ? null : _proxies[ClampIndex()];
            }
        }
    }

    /// <summary>
    /// Current proxy with the paired list credential applied (when a mode is set).
    /// </summary>
    public ProxyEndpoint? CurrentWithCredentials
    {
        get
        {
            lock (_sync)
            {
                var current = _proxies.Count == 0 ? null : _proxies[ClampIndex()];
                if (current == null || CredentialMode == CredentialMode.None || _credentials.Count == 0)
                {
                    return current;
                }

                var credential = CredentialMode == CredentialMode.Paired
                    ? _credentials[ClampIndex() % _credentials.Count]
                    : _currentCredential ?? _credentials[0];
                return current.WithCredentials(credential.Username, credential.Password);
            }
        }
    }

    public ProxyCredential? CurrentCredential
    {
        get
        {
            lock (_sync)
            {
                return CredentialMode == CredentialMode.None ? null : _currentCredential;
            }
        }
    }

    public int UsesSinceRotation
 { get; private set; }

    public long TotalUses
 { get; private set; }

    public long Rotations
 { get; private set; }

    public DateTimeOffset LastRotationUtc { get; private set; } = DateTimeOffset.MinValue;

    /// <summary>
    /// Raised after every rotation (including the first selection).
    /// </summary>
    public event Action<ProxyEndpoint?>? Rotated;

    public void SetProxies(IReadOnlyList<ProxyEndpoint> proxies)
    {
        lock (_sync)
        {
            _proxies = proxies.ToList();
            if (_proxies.Count == 0)
            {
                _currentIndex = -1;
                return;
            }

            if (_currentIndex >= _proxies.Count)
            {
                _currentIndex = _proxies.Count - 1;
            }

            if (_currentIndex < 0)
            {
                _currentIndex = Policy.Strategy == RotationStrategy.Random
                    ? Random.Shared.Next(_proxies.Count)
                    : 0;
                ChooseCredentialLocked(initial: true);
                LastRotationUtc = _clock();
            }
        }
    }

    public void SetCredentials(IReadOnlyList<ProxyCredential> credentials)
    {
        lock (_sync)
        {
            _credentials = credentials.ToList();
            if (_credentials.Count > 0 && _currentCredential == null)
            {
                ChooseCredentialLocked(initial: true);
            }
        }
    }

    /// <summary>
    /// True when the time trigger is due (timer threads poll this).
    /// </summary>
    public bool ShouldRotateByTime()
    {
        lock (_sync)
        {
            return Policy.TimeEnabled
                && _proxies.Count > 0
                && _clock() - LastRotationUtc >= TimeSpan.FromMinutes(Policy.IntervalMinutes);
        }
    }

    /// <summary>
    /// Seconds until the next time-based rotation (null when disabled/none).
    /// </summary>
    public TimeSpan? TimeUntilRotation()
    {
        lock (_sync)
        {
            if (!Policy.TimeEnabled || _proxies.Count == 0)
            {
                return null;
            }

            var remaining = TimeSpan.FromMinutes(Policy.IntervalMinutes) - (_clock() - LastRotationUtc);
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }

    /// <summary>
    /// Rotates now if the time trigger is due. Returns true when rotated.
    /// </summary>
    public bool RotateIfDue()
    {
        if (!ShouldRotateByTime())
        {
            return false;
        }

        Rotate();
        return true;
    }

    /// <summary>
    /// Counts one use (search/browse/request); rotates when a trigger fires.
    /// </summary>
    public bool RecordUse()
    {
        lock (_sync)
        {
            TotalUses++;
            UsesSinceRotation++;
            bool due = Policy.CountEnabled && UsesSinceRotation >= Policy.RequestsPerProxy;
            if (due)
            {
                RotateLocked();
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Forces rotation to the next proxy.
    /// </summary>
    public ProxyEndpoint? Rotate()
    {
        ProxyEndpoint? current;
        lock (_sync)
        {
            current = RotateLocked();
        }

        return current;
    }

    private ProxyEndpoint? RotateLocked()
    {
        if (_proxies.Count == 0)
        {
            return null;
        }

        if (_currentIndex < 0 || _currentIndex >= _proxies.Count)
        {
            _currentIndex = 0;
        }
        else if (_proxies.Count > 1)
        {
            _currentIndex = Policy.Strategy == RotationStrategy.Random
                ? NextRandomIndex()
                : (_currentIndex + 1) % _proxies.Count;
        }

        UsesSinceRotation = 0;
        Rotations++;
        LastRotationUtc = _clock();
        ChooseCredentialLocked(initial: false);
        var current = _proxies[_currentIndex];
        Rotated?.Invoke(current);
        return current;
    }

    private int NextRandomIndex()
    {
        int next;
        do
        {
            next = Random.Shared.Next(_proxies.Count);
        }
        while (next == _currentIndex);
        return next;
    }

    private void ChooseCredentialLocked(bool initial)
    {
        if (_credentials.Count == 0 || CredentialMode == CredentialMode.None)
        {
            _currentCredential = null;
            return;
        }

        switch (CredentialMode)
        {
            case CredentialMode.Paired:
                _currentCredential = _credentials[Math.Max(0, _currentIndex) % _credentials.Count];
                break;
            case CredentialMode.RoundRobin:
                if (!initial)
                {
                    _credentialIndex = (_credentialIndex + 1) % _credentials.Count;
                }

                _currentCredential = _credentials[_credentialIndex % _credentials.Count];
                break;
            case CredentialMode.Random:
                _currentCredential = _credentials[Random.Shared.Next(_credentials.Count)];
                break;
        }
    }

    private int ClampIndex() =>
        _currentIndex >= 0 && _currentIndex < _proxies.Count ? _currentIndex : 0;

    /// <summary>
    /// Creates an HttpClient routed through the current proxy (with paired credentials).
    /// </summary>
    public HttpClient CreateHttpClient()
    {
        var handler = new HttpClientHandler();
        var current = CurrentWithCredentials;
        if (current != null)
        {
            handler.Proxy = current.ToWebProxy();
            handler.UseProxy = true;
        }

        return new HttpClient(handler);
    }
}
