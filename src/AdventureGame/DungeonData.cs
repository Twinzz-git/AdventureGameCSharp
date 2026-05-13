namespace AdventureGame;

public record DungeonData(
	Room[,] Dungeon,
	int StartRow, int StartCol,
	int ExitRow, int ExitCol,
	int GrueRow, int GrueCol
);
