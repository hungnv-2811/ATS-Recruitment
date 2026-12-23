namespace ATS.AiScreening.Infrastructure.Scoring;

/// <summary>
/// Ngat mach cho MOT tang cham goi mang (NFR-07, ra-soat S5).
/// </summary>
/// <remarks>
/// OpenAI "treo" (khong tra loi, khong tu choi) thi moi CV mat tron ngan sach 30 giay: lo 100 CV mat
/// ~50 phut. Sau <c>failureThreshold</c> loi LIEN TIEP mach mo: bo qua tang nay ngay lap tuc trong
/// <c>openDuration</c>, sau do cho dung MOT yeu cau di tham. Tham duoc thi dong mach, loi thi mo tiep.
/// Thoi gian lay tu <see cref="TimeProvider"/> de test khong phai cho that.
/// </remarks>
public sealed class CircuitBreaker
{
    private readonly int _failureThreshold;
    private readonly TimeSpan _openDuration;
    private readonly TimeProvider _clock;
    private readonly Lock _gate = new();
    private int _consecutiveFailures;
    private DateTimeOffset? _openUntil;
    private bool _probing;

    public CircuitBreaker(int failureThreshold, TimeSpan openDuration, TimeProvider clock)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(failureThreshold, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(openDuration, TimeSpan.Zero);
        ArgumentNullException.ThrowIfNull(clock);
        _failureThreshold = failureThreshold;
        _openDuration = openDuration;
        _clock = clock;
    }

    /// <summary>
    /// true = duoc goi; nguoi goi BAT BUOC bao lai bang <see cref="Succeeded"/>, <see cref="Failed"/> hoac
    /// <see cref="Abandoned"/>. false = mach dang mo, bo qua tang nay.
    /// </summary>
    public bool TryEnter()
    {
        lock (_gate)
        {
            if (_openUntil is not { } until)
            {
                return true;
            }

            if (_probing || _clock.GetUtcNow() < until)
            {
                return false;
            }

            _probing = true;
            return true;
        }
    }

    public void Succeeded()
    {
        lock (_gate)
        {
            _consecutiveFailures = 0;
            _openUntil = null;
            _probing = false;
        }
    }

    /// <returns>true neu loi nay vua lam mach MO (de ghi log dung mot lan).</returns>
    public bool Failed()
    {
        lock (_gate)
        {
            _probing = false;
            _consecutiveFailures++;
            if (_consecutiveFailures < _failureThreshold)
            {
                return false;
            }

            var wasClosed = _openUntil is null;
            _openUntil = _clock.GetUtcNow() + _openDuration;
            return wasClosed;
        }
    }

    /// <summary>Nguoi goi tu huy (dong tab, tat Worker): khong noi len gi ve suc khoe cua nha cung cap.</summary>
    public void Abandoned()
    {
        lock (_gate)
        {
            _probing = false;
        }
    }
}
