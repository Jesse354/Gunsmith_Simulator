/// <summary>
/// Unity-free DemoQA counters and log formatting.
/// </summary>
public sealed class DemoNightQaCounters
{
    public int ShotsFired { get; private set; }
    public int PlayerHits { get; private set; }
    public int DefenseHits { get; private set; }
    public int PlayerKills { get; private set; }
    public int DefenseKills { get; private set; }

    public void Reset()
    {
        ShotsFired = 0;
        PlayerHits = 0;
        DefenseHits = 0;
        PlayerKills = 0;
        DefenseKills = 0;
    }

    public void RecordShot(bool rangedRound)
    {
        if (!rangedRound) return;
        ShotsFired += 1;
    }

    public void RecordHit(DamageSource source)
    {
        if (source == DamageSource.PlayerWeapon) PlayerHits += 1;
        else if (source == DamageSource.Defense) DefenseHits += 1;
    }

    public void RecordKill(DamageSource source)
    {
        if (source == DamageSource.PlayerWeapon) PlayerKills += 1;
        else if (source == DamageSource.Defense) DefenseKills += 1;
    }

    public static string FormatLine(int night, float durationSeconds, DemoNightQaCounters counters, int roundsLeft, int cash, int nineMmStock)
    {
        if (counters == null) counters = new DemoNightQaCounters();
        return "[DemoQA] Night " + night +
               ": duration " + durationSeconds.ToString("0.0") +
               "s, shots fired " + counters.ShotsFired +
               ", player hits " + counters.PlayerHits +
               ", defense hits " + counters.DefenseHits +
               ", player kills " + counters.PlayerKills +
               ", defense kills " + counters.DefenseKills +
               ", rounds left " + roundsLeft +
               ", cash $" + cash +
               ", 9mm stock " + nineMmStock;
    }
}
