using Godot;

public partial class Main : Node2D
{
    private const float CellSize = 28f;
    private const float BoardX = 54f;
    private const float BoardY = 50f;
    private const double HorizontalRepeatDelay = 0.12;
    private const double SoftDropRepeatDelay = 0.06;
    private GameArena _arena;
    private Label _status;
    private bool _leftHeld;
    private bool _rightHeld;
    private bool _downHeld;
    private double _horizontalRepeatTimer;
    private double _softDropRepeatTimer;

    public override void _Ready()
    {
        _arena = new GameArena();
        AddChild(_arena);
        _arena.Changed += QueueRedraw;
        _arena.GameOver += QueueRedraw;
        _status = new Label { Position = new Vector2(350, 55) };
        _status.AddThemeFontSizeOverride("font_size", 20);
        AddChild(_status);
        _arena.StartGame();
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (!_arena.IsAlive) return;

        _horizontalRepeatTimer -= delta;
        _softDropRepeatTimer -= delta;

        if (_horizontalRepeatTimer <= 0.0)
        {
            // Prefer the most predictable result when both directions are held.
            if (_leftHeld) _arena.MoveLeft();
            else if (_rightHeld) _arena.MoveRight();
            if (_leftHeld || _rightHeld) _horizontalRepeatTimer = HorizontalRepeatDelay;
        }

        if (_downHeld && _softDropRepeatTimer <= 0.0)
        {
            _arena.SoftDrop();
            _softDropRepeatTimer = SoftDropRepeatDelay;
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event is not InputEventKey key) return;

        if (key.Keycode == Key.R && key.Pressed && !key.Echo)
        {
            _arena.StartGame();
            ResetHeldInput();
            return;
        }

        if (IsKey(key, Key.A, Key.Left)) _leftHeld = key.Pressed;
        if (IsKey(key, Key.D, Key.Right)) _rightHeld = key.Pressed;
        if (IsKey(key, Key.S, Key.Down)) _downHeld = key.Pressed;

        if (!key.Pressed || key.Echo || !_arena.IsAlive) return;

        if (IsKey(key, Key.A, Key.Left))
        {
            _arena.MoveLeft();
            _horizontalRepeatTimer = HorizontalRepeatDelay;
        }
        else if (IsKey(key, Key.D, Key.Right))
        {
            _arena.MoveRight();
            _horizontalRepeatTimer = HorizontalRepeatDelay;
        }
        else if (IsKey(key, Key.S, Key.Down))
        {
            _arena.SoftDrop();
            _softDropRepeatTimer = SoftDropRepeatDelay;
        }
        else if (key.Keycode is Key.W or Key.Up) _arena.Rotate();
        else if (key.Keycode == Key.Space) _arena.HardDrop();
    }

    private static bool IsKey(InputEventKey key, Key first, Key second)
    {
        return key.Keycode == first || key.Keycode == second;
    }

    private void ResetHeldInput()
    {
        _leftHeld = false;
        _rightHeld = false;
        _downHeld = false;
        _horizontalRepeatTimer = 0;
        _softDropRepeatTimer = 0;
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(BoardX - 8, BoardY - 8, CellSize * GameArena.Width + 16, CellSize * GameArena.Height + 16), new Color("182235"));
        for (var y = 0; y < GameArena.Height; y++) for (var x = 0; x < GameArena.Width; x++)
        {
            var color = _arena.GetCell(x, y);
            DrawCell(x, y, _arena.Occupied[x, y] ? color : new Color("243149"));
        }
        if (_arena.IsAlive)
            for (var i = 0; i < _arena.ActiveShape.Cells.Length; i++)
            {
                var point = _arena.GetActiveCell(i);
                if (point.Y >= 0) DrawCell(point.X, point.Y, _arena.ActiveShape.Color);
            }

        _status.Text = $"SCORE  {_arena.Score}\nHIGH   {_arena.HighScore}\nLEVEL  {_arena.Speed.Level}\n\nA/D or Left/Right  Move\nW or Up            Rotate\nS or Down          Soft drop\nSpace              Hard drop\nR                  Restart";
        if (!_arena.IsAlive) _status.Text += "\n\nGAME OVER\nPress R to restart";
    }

    private void DrawCell(int x, int y, Color color)
    {
        var rect = new Rect2(BoardX + x * CellSize + 1, BoardY + y * CellSize + 1, CellSize - 2, CellSize - 2);
        DrawRect(rect, color);
        DrawLine(rect.Position, rect.Position + new Vector2(rect.Size.X, 0), color.Lightened(0.25f), 1);
    }
}
