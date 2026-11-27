using System;

public sealed class Speed
{
    public const double StartInterval = 0.8;
    public double FallInterval { get; private set; } = StartInterval;
    public int Level { get; private set; } = 1;
    public double ElapsedSeconds { get; private set; }

    private double _fallAccumulator;
    private int _lines;
    private int _milestones;

    public void Reset()
    {
        FallInterval = StartInterval;
        Level = 1;
        ElapsedSeconds = 0;
        _fallAccumulator = 0;
        _lines = 0;
        _milestones = 0;
    }

    public bool Tick(double delta)
    {
        ElapsedSeconds += delta;
        _fallAccumulator += delta;
        UpdateMilestoneSpeed();
        if (_fallAccumulator < FallInterval) return false;
        _fallAccumulator -= FallInterval;
        return true;
    }

    public void AddLines(int cleared)
    {
        _lines += Math.Max(0, cleared);
        Level = 1 + _lines / 10;
        UpdateMilestoneSpeed();
    }

    private void UpdateMilestoneSpeed()
    {
        var milestonesByTime = (int)(ElapsedSeconds / 180.0);
        var milestonesByLevel = Level - 1;
        var target = Math.Max(milestonesByTime, milestonesByLevel);
        if (target <= _milestones) return;
        _milestones = target;
        FallInterval = StartInterval + (_milestones * 0.1);
    }
}
