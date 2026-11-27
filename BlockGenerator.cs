using Godot;
using System;
using System.Collections.Generic;

public sealed class BlockShape
{
    public string Name { get; }
    public Color Color { get; }
    public Vector2I[] Cells { get; }

    public BlockShape(string name, Color color, params Vector2I[] cells)
    {
        Name = name;
        Color = color;
        Cells = cells;
    }
}

public sealed class BlockGenerator
{
    private readonly RandomNumberGenerator _random = new();
    private readonly List<int> _bag = new();
    private int _level = 1;

    private static readonly BlockShape[] Shapes =
    {
        new("I", new Color("53d7ff"), new(0, 1), new(1, 1), new(2, 1), new(3, 1)),
        new("O", new Color("ffe15a"), new(1, 0), new(2, 0), new(1, 1), new(2, 1)),
        new("T", new Color("c77dff"), new(1, 0), new(0, 1), new(1, 1), new(2, 1)),
        new("S", new Color("65e572"), new(1, 0), new(2, 0), new(0, 1), new(1, 1)),
        new("Z", new Color("ff6878"), new(0, 0), new(1, 0), new(1, 1), new(2, 1)),
        new("J", new Color("6b8cff"), new(0, 0), new(0, 1), new(1, 1), new(2, 1)),
        new("L", new Color("ffad5a"), new(2, 0), new(0, 1), new(1, 1), new(2, 1))
    };

    public BlockGenerator()
    {
        _random.Randomize();
    }

    public void SetLevel(int level) => _level = Math.Max(1, level);

    public BlockShape Next()
    {
        // Keep the seven-piece bag, then add extra S/Z entries as levels rise.
        if (_bag.Count == 0)
        {
            for (var i = 0; i < Shapes.Length; i++) _bag.Add(i);
            var extraSwiggles = Math.Min(4, (_level - 1) / 2);
            for (var i = 0; i < extraSwiggles; i++)
            {
                _bag.Add(3);
                _bag.Add(4);
            }
            Shuffle(_bag);
        }

        var index = _bag[^1];
        _bag.RemoveAt(_bag.Count - 1);
        return Shapes[index];
    }

    private void Shuffle(List<int> values)
    {
        for (var i = values.Count - 1; i > 0; i--)
        {
            var j = _random.RandiRange(0, i);
            (values[i], values[j]) = (values[j], values[i]);
        }
    }
}
