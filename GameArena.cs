using Godot;
using System;

public partial class GameArena : Node
{
	public const int Width = 10;
	public const int Height = 20;

	public event Action Changed;
	public event Action GameOver;

	public Color[,] Map { get; } = new Color[Width, Height];
	public bool[,] Occupied { get; } = new bool[Width, Height];
	public BlockShape ActiveShape { get; private set; }
	public Vector2I ActivePosition { get; private set; }
	public int ActiveRotation { get; private set; }
	public int Score { get; private set; }
	public int HighScore { get; private set; }
	public bool IsAlive { get; private set; }
	public Speed Speed { get; } = new();

	private readonly BlockGenerator _generator = new();

	public void StartGame()
	{
		Array.Clear(Map, 0, Map.Length);
		Array.Clear(Occupied, 0, Occupied.Length);
		Score = 0;
		HighScore = 0;
		IsAlive = true;
		Speed.Reset();
		_generator.SetLevel(1);
		SpawnNext();
		Changed?.Invoke();
	}

	public override void _Process(double delta)
	{
		if (IsAlive && Speed.Tick(delta)) TryMove(new Vector2I(0, 1));
	}

	public void MoveLeft() => TryMove(new Vector2I(-1, 0));
	public void MoveRight() => TryMove(new Vector2I(1, 0));
	public void SoftDrop() { if (TryMove(new Vector2I(0, 1))) AddScore(1); }

	public void HardDrop()
	{
		if (!IsAlive) return;
		var distance = 0;
		while (CanPlace(ActiveShape, ActivePosition + new Vector2I(0, 1), ActiveRotation))
		{
			ActivePosition += new Vector2I(0, 1);
			distance++;
		}
		AddScore(distance * 2);
		LockPiece();
	}

	public void Rotate()
	{
		if (!IsAlive) return;
		var next = (ActiveRotation + 1) % 4;
		// Clamp only the rotated footprint to the board edge. Unlike wall kicks,
		// this never adds arbitrary horizontal movement and cannot accumulate drift.
		var candidatePosition = ClampRotationPosition(next);
		if (!CanPlace(ActiveShape, candidatePosition, next)) return;

		ActivePosition = candidatePosition;
		ActiveRotation = next;
		Changed?.Invoke();
	}

	public Color GetCell(int x, int y) => Map[x, y];

	public Vector2I GetActiveCell(int index)
	{
		return ActivePosition + RotateCell(ActiveShape.Cells[index], ActiveRotation);
	}

	private bool TryMove(Vector2I offset, bool notify = true)
	{
		if (!IsAlive) return false;
		var next = ActivePosition + offset;
		if (CanPlace(ActiveShape, next, ActiveRotation))
		{
			ActivePosition = next;
			if (notify) Changed?.Invoke();
			return true;
		}
		if (offset.Y > 0) LockPiece();
		return false;
	}

	private void LockPiece()
	{
		for (var i = 0; i < ActiveShape.Cells.Length; i++)
		{
			var cell = GetActiveCell(i);
			if (cell.Y >= 0 && cell.Y < Height)
			{
				Map[cell.X, cell.Y] = ActiveShape.Color;
				Occupied[cell.X, cell.Y] = true;
			}
		}

		var cleared = ClearLines();
		if (cleared > 0)
		{
			var points = cleared switch { 1 => 100, 2 => 300, 3 => 500, _ => 800 };
			AddScore(points);
			Speed.AddLines(cleared);
			_generator.SetLevel(Speed.Level);
		}
		SpawnNext();
	}

	private void SpawnNext()
	{
		ActiveShape = _generator.Next();
		ActivePosition = new Vector2I(3, 0);
		ActiveRotation = 0;
		if (!CanPlace(ActiveShape, ActivePosition, ActiveRotation))
		{
			IsAlive = false;
			GameOver?.Invoke();
		}
		Changed?.Invoke();
	}

	private int ClearLines()
	{
		var cleared = 0;
		for (var y = Height - 1; y >= 0; y--)
		{
			var full = true;
			for (var x = 0; x < Width; x++) if (!Occupied[x, y]) { full = false; break; }
			if (!full) continue;
			cleared++;
			for (var pull = y; pull > 0; pull--)
				for (var x = 0; x < Width; x++)
				{
					Map[x, pull] = Map[x, pull - 1];
					Occupied[x, pull] = Occupied[x, pull - 1];
				}
			for (var x = 0; x < Width; x++)
			{
				Map[x, 0] = Colors.Transparent;
				Occupied[x, 0] = false;
			}
			y++;
		}
		return cleared;
	}

	private bool CanPlace(BlockShape shape, Vector2I position, int rotation)
	{
		foreach (var cell in shape.Cells)
		{
			var point = position + RotateCell(cell, rotation);
			if (point.X < 0 || point.X >= Width || point.Y >= Height) return false;
			if (point.Y >= 0 && Occupied[point.X, point.Y]) return false;
		}
		return true;
	}

	private static Vector2I RotateCell(Vector2I cell, int rotation)
	{
		var result = cell;
		for (var i = 0; i < rotation; i++) result = new Vector2I(-result.Y, result.X);
		return result;
	}

	private Vector2I ClampRotationPosition(int rotation)
	{
		var minX = int.MaxValue;
		var maxX = int.MinValue;
		var minY = int.MaxValue;

		foreach (var cell in ActiveShape.Cells)
		{
			var rotated = RotateCell(cell, rotation);
			minX = Math.Min(minX, rotated.X);
			maxX = Math.Max(maxX, rotated.X);
			minY = Math.Min(minY, rotated.Y);
		}

		var x = ActivePosition.X;
		var y = ActivePosition.Y;
		if (x + minX < 0) x = -minX;
		if (x + maxX >= Width) x = Width - 1 - maxX;
		if (y + minY < 0) y = -minY;
		return new Vector2I(x, y);
	}

	private void AddScore(int points)
	{
		Score += points;
		if (IsAlive) HighScore = Math.Max(HighScore, Score);
		Changed?.Invoke();
	}
}
