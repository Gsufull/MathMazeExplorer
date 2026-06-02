namespace MathMazeExplorer.Models;

/// <summary>
/// Переліки (Enums) для ролей, вікових груп, типів задач, складності та елементів лабіринту.
/// </summary>
public enum UserRole { Player, Admin }
public enum AgeGroup { Kids, Teens, Adults }
public enum PuzzleType { Arithmetic, Equations, Logic }
public enum Difficulty { Easy, Medium, Hard }
public enum ActionType { Move, SolveAttempt, Fail, LevelComplete }
public enum CellType { Empty, Wall, Player, Goal, PuzzleGate, Key, LockedDoor }