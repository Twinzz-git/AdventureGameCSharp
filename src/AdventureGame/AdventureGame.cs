namespace AdventureGame;

public class AdventureGame
{
	public readonly string GO_NORTH   = "W";
	public readonly string GO_SOUTH   = "S";
	public readonly string GO_EAST    = "D";
	public readonly string GO_WEST    = "A";
	public readonly string GET_LAMP   = "L";
	public readonly string GET_KEY    = "K";
	public readonly string OPEN_CHEST = "O";
	public readonly string QUIT       = "Q";

	private Adventurer adventurer = null!;
	private Room[,] dungeon = null!;
	private int aRow;
	private int aCol;
	private int grueRow;
	private int grueCol;
	private int exitRow;
	private int exitCol;
	private bool isChestOpen;
	private bool hasPlayerQuit;
	private bool isAdventureAlive;
	private bool hasPlayerWon;
	private string lastDirection = null!;

	public AdventureGame() { }

	public void Start()
	{
		Init();

		ShowGameStartScreen();

		string input;

		do
		{
			ShowScene();

			do
			{
				ShowInputOptions();
				input = GetInput();
			}
			while (!IsValidInput(input));

			ProcessInput(input);

			UpdateGameState();
		}
		while (!IsGameOver());

		ShowGameOverScreen();
	}

	private void Init()
	{
		adventurer = new Adventurer();

		string dungeonPath = Path.Combine(AppContext.BaseDirectory, "res", "DungeonTemplate.txt");
		DungeonData data   = DungeonLoader.Load(dungeonPath);

		dungeon = data.Dungeon;
		aRow    = data.StartRow;
		aCol    = data.StartCol;
		grueRow = data.GrueRow;
		grueCol = data.GrueCol;
		exitRow = data.ExitRow;
		exitCol = data.ExitCol;

		isChestOpen     = false;
		hasPlayerQuit   = false;
		isAdventureAlive = true;
		hasPlayerWon    = false;
		lastDirection   = string.Empty;
	}

	private void ShowGameStartScreen()
	{
		Console.WriteLine("Welcome to Adventure Game!");
	}

	private void ShowScene()
	{
		var r = dungeon[aRow, aCol];

		if (adventurer.HasLamp() || r.IsLit())
			Console.WriteLine(r.GetDescription());
		else
			Console.WriteLine("This room is pitch black!");
	}

	private void ShowInputOptions()
	{
		string options = ""
			+ $"GO NORTH [{GO_NORTH}] | GO EAST [{GO_EAST}] | GET LAMP [{GET_LAMP}] | OPEN CHEST [{OPEN_CHEST}]\n"
			+ $"GO SOUTH [{GO_SOUTH}] | GO WEST [{GO_WEST}] | GET KEY  [{GET_KEY}] | QUIT       [{QUIT}]\n"
			+ $"> ";

		Console.Write(options);
	}

	private string GetInput()
	{
		return Console.ReadLine()!.ToUpper();
	}

	private bool IsValidInput(string input)
	{
		string[] validInputs = { GO_NORTH, GO_SOUTH, GO_EAST, GO_WEST, GET_LAMP, GET_KEY, OPEN_CHEST, QUIT };

		if (!validInputs.Contains(input))
		{
			Console.WriteLine("ERROR: Invalid input. Please try again.");
			return false;
		}

		return true;
	}

	private void ProcessInput(string input)
	{
		Room r = dungeon[aRow, aCol];

		if (!adventurer.HasLamp() && !r.IsLit() && input != lastDirection)
		{
			Console.WriteLine("You got eaten alive by the Grue!");
			isAdventureAlive = false;
		}
		else if (input == GO_NORTH)
			GoNorth(r);
		else if (input == GO_SOUTH)
			GoSouth(r);
		else if (input == GO_EAST)
			GoEast(r);
		else if (input == GO_WEST)
			GoWest(r);
		else if (input == GET_LAMP)
			GetLamp(r);
		else if (input == GET_KEY)
			GetKey(r);
		else if (input == OPEN_CHEST)
			OpenChest(r);
		else
			Quit();
	}

	private void UpdateGameState()
	{
		// Win: player reached the exit after opening the chest
		if (isChestOpen && aRow == exitRow && aCol == exitCol)
		{
			hasPlayerWon = true;
			return;
		}

		if (!isAdventureAlive || hasPlayerWon) return;

		// Grue pursues the moment the chest is opened
		if (isChestOpen)
			MoveGrue();
	}

	private bool IsGameOver()
	{
		return hasPlayerWon || hasPlayerQuit || !isAdventureAlive;
	}

	private void ShowGameOverScreen()
	{
		if (hasPlayerWon)
			Console.WriteLine("You escaped the dungeon with the treasure! You win!");
		else if (!isAdventureAlive)
			Console.WriteLine("The Grue caught you in the dark!");
		else if (hasPlayerQuit)
			Console.WriteLine("You quit the game.");

		Console.WriteLine("Game Over!");
	}

	// ---- Movement -------------------------------------------------------

	private void GoNorth(Room r)
	{
		if (r.HasNorth())
		{
			aRow -= 1;
			lastDirection = GO_SOUTH;
		}
		else
		{
			Console.WriteLine("You cannot go north!\a");
		}
	}

	private void GoSouth(Room r)
	{
		if (r.HasSouth())
		{
			aRow += 1;
			lastDirection = GO_NORTH;
		}
		else
		{
			Console.WriteLine("You cannot go south!\a");
		}
	}

	private void GoEast(Room r)
	{
		if (r.HasEast())
		{
			aCol += 1;
			lastDirection = GO_WEST;
		}
		else
		{
			Console.WriteLine("You cannot go east!\a");
		}
	}

	private void GoWest(Room r)
	{
		if (r.HasWest())
		{
			aCol -= 1;
			lastDirection = GO_EAST;
		}
		else
		{
			Console.WriteLine("You cannot go west!\a");
		}
	}

	// ---- Item actions ---------------------------------------------------

	private void GetLamp(Room r)
	{
		if (r.HasLamp())
		{
			Console.WriteLine("You got the lamp!");
			adventurer.SetLamp(true);
			r.SetLamp(false);
		}
		else
		{
			Console.WriteLine("There is no lamp in this room.");
		}
	}

	private void GetKey(Room r)
	{
		if (r.HasKey())
		{
			Console.WriteLine("You got the key!");
			adventurer.SetKey(true);
			r.SetKey(false);
		}
		else
		{
			Console.WriteLine("There is no key in this room.");
		}
	}

	private void OpenChest(Room r)
	{
		if (r.HasChest())
		{
			if (adventurer.HasKey())
			{
				Console.WriteLine("You found the treasure! A terrible growl echoes through the dungeon — the Grue is coming for you! Find the exit!");
				isChestOpen = true;
			}
			else
			{
				Console.WriteLine("You do not have the key!");
			}
		}
		else
		{
			Console.WriteLine("There is no chest in this room.");
		}
	}

	private void Quit()
	{
		Console.WriteLine("You quit the game!");
		hasPlayerQuit = true;
	}

	// ---- Grue pursuit ---------------------------------------------------

	private void MoveGrue()
	{
		var result = GrueNextStep();
		if (result.HasValue)
			(grueRow, grueCol) = result.Value.Step;

		if (grueRow == aRow && grueCol == aCol)
		{
			Console.WriteLine("The Grue has found you! You are devoured!");
			isAdventureAlive = false;
			return;
		}

		int distance = result.HasValue ? result.Value.Distance : int.MaxValue;
		if (distance == 1)
			Console.WriteLine("*** The Grue is RIGHT BEHIND YOU! ***");
		else if (distance <= 3)
			Console.WriteLine($"The Grue is very close! ({distance} steps away)");
		else if (distance <= 6)
			Console.WriteLine($"You hear the Grue growling nearby. ({distance} steps away)");
		else
			Console.WriteLine($"A distant growl echoes through the dungeon. ({distance} steps away)");
	}

	private ((int Row, int Col) Step, int Distance)? GrueNextStep()
	{
		if (grueRow == aRow && grueCol == aCol) return null;

		var dist   = new Dictionary<(int, int), int>();
		var parent = new Dictionary<(int, int), (int, int)>();
		var pq     = new PriorityQueue<(int Row, int Col), int>();

		dist[(grueRow, grueCol)]   = 0;
		parent[(grueRow, grueCol)] = (-1, -1);
		pq.Enqueue((grueRow, grueCol), 0);

		while (pq.Count > 0)
		{
			var (r, c) = pq.Dequeue();

			if (r == aRow && c == aCol) break;

			int d = dist[(r, c)];
			foreach (var neighbor in Neighbors(r, c))
			{
				int nd = d + 1;
				if (!dist.TryGetValue(neighbor, out int existing) || nd < existing)
				{
					dist[neighbor]   = nd;
					parent[neighbor] = (r, c);
					pq.Enqueue(neighbor, nd);
				}
			}
		}

		if (!parent.ContainsKey((aRow, aCol))) return null;

		int distance = dist[(aRow, aCol)];

		// Trace back from adventurer to find grue's first step
		(int Row, int Col) current = (aRow, aCol);
		while (parent[current] != (grueRow, grueCol))
			current = parent[current];
		return (current, distance);
	}

	private IEnumerable<(int, int)> Neighbors(int row, int col)
	{
		var room = dungeon[row, col];
		if (room.HasNorth()) yield return (row - 1, col);
		if (room.HasSouth()) yield return (row + 1, col);
		if (room.HasEast())  yield return (row, col + 1);
		if (room.HasWest())  yield return (row, col - 1);
	}
}
