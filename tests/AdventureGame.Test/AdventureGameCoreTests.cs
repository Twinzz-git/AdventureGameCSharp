using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Xunit;
using AdventureGame;

namespace AdventureGame.Tests
{
    public class AdventureGameCoreTests
    {
        // ---- Reflection helpers -------------------------------------------------

        private static T GetField<T>(object target, string name)
        {
            var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f);
            return (T)f!.GetValue(target)!;
        }

        private static void SetField<T>(object target, string name, T value)
        {
            var f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(f);
            f!.SetValue(target, value);
        }

        private static object? Call(object target, string name, params object?[] args)
        {
            var m = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.NotNull(m);
            return m!.Invoke(target, args);
        }

        private static string CaptureOut(Action act)
        {
            var sw       = new StringWriter();
            var original = Console.Out;
            Console.SetOut(sw);
            try { act(); }
            finally { Console.SetOut(original); }
            return sw.ToString();
        }

        private static string Const(object g, string field) =>
            (string)g.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public)!.GetValue(g)!;

        // ---- Dungeon layout (9×9) after Init() ----------------------------------
        //
        //  #########      rows 0 & 8: all walls
        //  # # # # #      row 1: rooms at cols 1,3,5,7
        //  #       #      row 2: rooms at cols 1-7
        //  # # # # #      row 3: rooms at cols 1,3,5,7   key at [3,3]
        //  #       #      row 4: rooms at cols 1-7
        //  # # # # #      row 5: rooms at cols 1,3,5,7
        //  #       #      row 6: rooms at cols 1-7       lamp at [6,1], chest at [6,7]
        //  # # # # #      row 7: rooms at cols 1,3,5,7   start at [7,1]
        //  #########
        //
        //  exit  = [1,7]   grue starts = [1,1]

        // ---- Test cases ---------------------------------------------------------

        [Fact]
        public void Init_SetsExpectedWorldAndState()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Player starts at [7,1]
            Assert.Equal(7, GetField<int>(g, "aRow"));
            Assert.Equal(1, GetField<int>(g, "aCol"));

            // Grue starts at [1,1]
            Assert.Equal(1, GetField<int>(g, "grueRow"));
            Assert.Equal(1, GetField<int>(g, "grueCol"));

            // Exit at [1,7]
            Assert.Equal(1, GetField<int>(g, "exitRow"));
            Assert.Equal(7, GetField<int>(g, "exitCol"));

            var dungeon = GetField<Room[,]>(g, "dungeon");

            // Start room [7,1]: lit, only north exit
            var startRoom = dungeon[7, 1];
            Assert.True(startRoom.IsLit());
            Assert.True(startRoom.HasNorth());
            Assert.False(startRoom.HasSouth());
            Assert.False(startRoom.HasEast());
            Assert.False(startRoom.HasWest());

            // Lamp room [6,1]: lit, has lamp
            Assert.True(dungeon[6, 1].IsLit());
            Assert.True(dungeon[6, 1].HasLamp());

            // Key room [3,3]: dark, has key
            Assert.False(dungeon[3, 3].IsLit());
            Assert.True(dungeon[3, 3].HasKey());

            // Chest room [6,7]: lit, has chest
            Assert.True(dungeon[6, 7].IsLit());
            Assert.True(dungeon[6, 7].HasChest());

            // Exit room [1,7]: lit, marked as exit
            Assert.True(dungeon[1, 7].IsLit());
            Assert.True(dungeon[1, 7].HasExit());

            Assert.False(GetField<bool>(g, "isChestOpen"));
            Assert.False(GetField<bool>(g, "hasPlayerQuit"));
            Assert.True(GetField<bool>(g, "isAdventureAlive"));
            Assert.False(GetField<bool>(g, "hasPlayerWon"));
            Assert.Equal(string.Empty, GetField<string>(g, "lastDirection"));
        }

        [Fact]
        public void ShowScene_PrintsDescriptionIfLit_OtherwisePitchBlack()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Start in [7,1] (lit) — should show room description
            var out1 = CaptureOut(() => Call(g, "ShowScene"));
            Assert.Contains("dungeon entrance", out1);

            // Move north to [6,1] (lamp room, lit)
            var GO_NORTH = Const(g, "GO_NORTH");
            Call(g, "ProcessInput", GO_NORTH);

            // Move north again to [5,1] (dark, no lamp)
            Call(g, "ProcessInput", GO_NORTH);
            var out2 = CaptureOut(() => Call(g, "ShowScene"));
            Assert.Contains("pitch black", out2);
        }

        [Fact]
        public void Movement_UpdatesPositionAndLastDirection()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            var GO_NORTH = Const(g, "GO_NORTH");
            var GO_SOUTH = Const(g, "GO_SOUTH");

            // [7,1] → North → [6,1]
            Call(g, "ProcessInput", GO_NORTH);
            Assert.Equal(6, GetField<int>(g, "aRow"));
            Assert.Equal(1, GetField<int>(g, "aCol"));
            Assert.Equal(GO_SOUTH, GetField<string>(g, "lastDirection"));

            // [6,1] → South → [7,1]
            Call(g, "ProcessInput", GO_SOUTH);
            Assert.Equal(7, GetField<int>(g, "aRow"));
            Assert.Equal(1, GetField<int>(g, "aCol"));
            Assert.Equal(GO_NORTH, GetField<string>(g, "lastDirection"));
        }

        [Fact]
        public void InvalidMove_PrintsErrorAndPositionUnchanged()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // [7,1] has no east exit
            var GO_EAST = Const(g, "GO_EAST");
            var output  = CaptureOut(() => Call(g, "ProcessInput", GO_EAST));
            Assert.Contains("cannot go east", output);
            Assert.Equal(7, GetField<int>(g, "aRow"));
            Assert.Equal(1, GetField<int>(g, "aCol"));
        }

        [Fact]
        public void GetLamp_WorksAndRemovesItemFromRoom()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            var GO_NORTH = Const(g, "GO_NORTH");
            var GET_LAMP = Const(g, "GET_LAMP");

            // Move to [6,1] (lamp room)
            Call(g, "ProcessInput", GO_NORTH);
            var dungeon  = GetField<Room[,]>(g, "dungeon");
            var lampRoom = dungeon[6, 1];
            Assert.True(lampRoom.HasLamp());

            var output = CaptureOut(() => Call(g, "ProcessInput", GET_LAMP));
            Assert.Contains("You got the lamp!", output);
            Assert.True(GetField<Adventurer>(g, "adventurer").HasLamp());
            Assert.False(lampRoom.HasLamp());
        }

        [Fact]
        public void GetKey_WorksAndRemovesItemFromRoom()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Teleport player to key room [3,3] via reflection and give lamp
            SetField(g, "aRow", 3);
            SetField(g, "aCol", 3);
            GetField<Adventurer>(g, "adventurer").SetLamp(true);

            var GET_KEY = Const(g, "GET_KEY");
            var dungeon = GetField<Room[,]>(g, "dungeon");
            Assert.True(dungeon[3, 3].HasKey());

            var output = CaptureOut(() => Call(g, "ProcessInput", GET_KEY));
            Assert.Contains("You got the key!", output);
            Assert.True(GetField<Adventurer>(g, "adventurer").HasKey());
            Assert.False(dungeon[3, 3].HasKey());
        }

        [Fact]
        public void OpenChest_NoKey_ShowsWarning_DoesNotEndGame()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Teleport to chest room [6,7]
            SetField(g, "aRow", 6);
            SetField(g, "aCol", 7);

            var OPEN_CHEST = Const(g, "OPEN_CHEST");
            var output     = CaptureOut(() => Call(g, "ProcessInput", OPEN_CHEST));
            Assert.Contains("do not have the key", output);
            Assert.False(GetField<bool>(g, "isChestOpen"));
            Assert.True(GetField<bool>(g, "isAdventureAlive"));

            Assert.False((bool)Call(g, "IsGameOver")!);
        }

        [Fact]
        public void OpenChest_WithKey_SetsPursuitFlag_DoesNotWinYet()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Give key and teleport to chest room [6,7]
            GetField<Adventurer>(g, "adventurer").SetKey(true);
            SetField(g, "aRow", 6);
            SetField(g, "aCol", 7);

            var OPEN_CHEST = Const(g, "OPEN_CHEST");
            var output     = CaptureOut(() => Call(g, "ProcessInput", OPEN_CHEST));
            Assert.Contains("treasure", output);
            Assert.True(GetField<bool>(g, "isChestOpen"));

            // The game is NOT over — player must now reach the exit
            Assert.False((bool)Call(g, "IsGameOver")!);
            Assert.False(GetField<bool>(g, "hasPlayerWon"));
        }

        [Fact]
        public void ReachingExit_AfterChestOpen_WinsGame()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            SetField(g, "isChestOpen", true);
            SetField(g, "aRow", 1);
            SetField(g, "aCol", 7); // at exit [1,7]

            CaptureOut(() => Call(g, "UpdateGameState"));
            Assert.True(GetField<bool>(g, "hasPlayerWon"));
            Assert.True((bool)Call(g, "IsGameOver")!);
        }

        [Fact]
        public void ReachingExit_BeforeChestOpen_DoesNotWin()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // isChestOpen stays false
            SetField(g, "aRow", 1);
            SetField(g, "aCol", 7); // at exit [1,7]

            CaptureOut(() => Call(g, "UpdateGameState"));
            Assert.False(GetField<bool>(g, "hasPlayerWon"));
            Assert.False((bool)Call(g, "IsGameOver")!);
        }

        [Fact]
        public void Grue_Pursuit_KillsWhenItReachesPlayer()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Open chest and place grue one step from player
            SetField(g, "isChestOpen", true);
            SetField(g, "aRow", 4);
            SetField(g, "aCol", 3);  // player at [4,3]
            SetField(g, "grueRow", 3);
            SetField(g, "grueCol", 3); // grue one step north at [3,3]

            // UpdateGameState: [4,3] is not exit → grue moves [3,3]→[4,3] → collision
            var output = CaptureOut(() => Call(g, "UpdateGameState"));
            Assert.Contains("devoured", output);
            Assert.False(GetField<bool>(g, "isAdventureAlive"));
            Assert.True((bool)Call(g, "IsGameOver")!);
        }

        [Fact]
        public void Grue_WinCheckBeforePursuit_PlayerAtExitSurvives()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            // Grue adjacent to exit, chest open, player at exit
            SetField(g, "isChestOpen", true);
            SetField(g, "aRow", 1);
            SetField(g, "aCol", 7); // player at exit
            SetField(g, "grueRow", 2);
            SetField(g, "grueCol", 7); // grue one step away

            // Win check fires before grue moves → player wins
            CaptureOut(() => Call(g, "UpdateGameState"));
            Assert.True(GetField<bool>(g, "hasPlayerWon"));
            Assert.True(GetField<bool>(g, "isAdventureAlive")); // not devoured
        }

        [Fact]
        public void Grue_Death_WhenInDarkRoomNoLampAndNotBacktracking()
        {
            var g = new AdventureGame();
            Call(g, "Init");

            var GO_NORTH = Const(g, "GO_NORTH");
            var GO_SOUTH = Const(g, "GO_SOUTH");
            var GO_EAST  = Const(g, "GO_EAST");

            // Go north to [6,1] (lit lamp room), then north to [5,1] (dark)
            // No lamp: lastDirection after arriving at [5,1] is GO_SOUTH
            Call(g, "ProcessInput", GO_NORTH); // → [6,1]
            Call(g, "ProcessInput", GO_NORTH); // → [5,1], lastDirection = GO_SOUTH

            // Press something other than GO_SOUTH while in dark without lamp → Grue kills
            var out1 = CaptureOut(() => Call(g, "ProcessInput", GO_NORTH));
            Assert.Contains("eaten alive", out1);
            Assert.False(GetField<bool>(g, "isAdventureAlive"));
            Assert.True((bool)Call(g, "IsGameOver")!);

            // Backtracking (pressing GO_SOUTH) should be allowed
            Call(g, "Init");
            Call(g, "ProcessInput", GO_NORTH); // → [6,1]
            Call(g, "ProcessInput", GO_NORTH); // → [5,1] dark, lastDirection = GO_SOUTH
            var out2 = CaptureOut(() => Call(g, "ProcessInput", GO_SOUTH)); // backtrack
            Assert.DoesNotContain("eaten alive", out2);
            Assert.True(GetField<bool>(g, "isAdventureAlive"));
        }

        [Fact]
        public void Quit_SetsFlagAndEndsGame()
        {
            var g    = new AdventureGame();
            Call(g, "Init");

            var QUIT   = Const(g, "QUIT");
            var output = CaptureOut(() => Call(g, "ProcessInput", QUIT));

            Assert.Contains("quit the game", output);
            Assert.True(GetField<bool>(g, "hasPlayerQuit"));
            Assert.True((bool)Call(g, "IsGameOver")!);
        }

        [Theory]
        [InlineData("X")]
        [InlineData("")]
        [InlineData(" north ")]
        public void IsValidInput_InvalidInputs_PrintError_AndReturnFalse(string raw)
        {
            var g = new AdventureGame();
            Call(g, "Init");

            var outText = CaptureOut(() =>
            {
                var result = (bool)Call(g, "IsValidInput", raw)!;
                Assert.False(result);
            });

            Assert.Contains("Invalid input", outText);
        }

        [Fact]
        public void ShowGameStartAndGameOver_SideEffectsArePrinted()
        {
            var g = new AdventureGame();

            var startOut = CaptureOut(() => Call(g, "ShowGameStartScreen"));
            Assert.Contains("Welcome to Adventure Game!", startOut);

            var endOut = CaptureOut(() => Call(g, "ShowGameOverScreen"));
            Assert.Contains("Game Over!", endOut);
        }

        [Fact]
        public void Start_FullHappyPath_WinByReachingExit()
        {
            // Path: get lamp → get key → open chest → reach exit
            // W=go north, S=go south, D=go east, A=go west
            //
            //  W        [7,1]→[6,1]  pick up lamp
            //  L
            //  W        [6,1]→[5,1]
            //  W        [5,1]→[4,1]
            //  W        [4,1]→[3,1]
            //  W        [3,1]→[2,1]
            //  D        [2,1]→[2,2]
            //  D        [2,2]→[2,3]
            //  S        [2,3]→[3,3]  pick up key
            //  K
            //  W        [3,3]→[2,3]
            //  D        [2,3]→[2,4]
            //  D        [2,4]→[2,5]
            //  D        [2,5]→[2,6]
            //  D        [2,6]→[2,7]
            //  S        [2,7]→[3,7]
            //  S        [3,7]→[4,7]
            //  S        [4,7]→[5,7]
            //  S        [5,7]→[6,7]  open chest (grue starts pursuing from [1,1])
            //  O
            //  W        [6,7]→[5,7]
            //  W        [5,7]→[4,7]
            //  W        [4,7]→[3,7]
            //  W        [3,7]→[2,7]
            //  W        [2,7]→[1,7]  EXIT → win
            var inputs = string.Join(Environment.NewLine,
                new[] { "W","L","W","W","W","W","D","D","S","K","W","D","D","D","D","S","S","S","S","O","W","W","W","W","W" })
                + Environment.NewLine;
            Console.SetIn(new StringReader(inputs));

            var outWriter   = new StringWriter();
            var originalOut = Console.Out;
            Console.SetOut(outWriter);

            try
            {
                var g = new AdventureGame();
                g.Start();
            }
            finally
            {
                Console.SetOut(originalOut);
            }

            var output = outWriter.ToString();
            Assert.Contains("Welcome to Adventure Game!", output);
            Assert.Contains("You got the lamp!",  output);
            Assert.Contains("You got the key!",   output);
            Assert.Contains("treasure",           output);
            Assert.Contains("You win!",           output);
            Assert.Contains("Game Over!",         output);
        }
    }
}
