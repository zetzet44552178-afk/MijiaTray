using System;

// Elapsed times come from Stopwatch, in milliseconds.
internal sealed class HoldRepeat {
    private long start, due;
    public int Action { get; private set; }

    public HoldRepeat() { Stop(); }
    public void Start(int action, long now) {
        Action = action >= 1 && action <= 4 ? action : -1;
        start = now;
        due = now + 300;
    }
    public void Stop() { Action = -1; }

    public bool Take(long now, int interval,int boost=2,int after=1000) {
        if (Action < 0 || now < due) return false;
        int normal = Math.Max(60, Math.Min(1000, interval));
        int step = now - start >= after ? (normal + boost-1) / boost : normal;
        // Don't replay missed events after a stall or machine sleep.
        due = due + step > now ? due + step : now + step;
        if (now - start < after && due > start + after)
            due = start + after;
        return true;
    }
}
