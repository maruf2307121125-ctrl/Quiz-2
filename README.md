# Cube Puzzle Game - Multi-Level Edition

## Unity version
Created for Unity 6.0.23f1. The project uses the built-in 3D primitives and Unity UI.

## Scenes
- `Assets/CubePuzzle/CubePuzzle.unity` - Level 1 (the original layout)
- `Assets/CubePuzzle/Level2.unity` - Level 2 (more walls and moving obstacles)
- `Assets/CubePuzzle/Level3.unity` - Level 3 (densest layout and shortest timer)

All three scenes are enabled in Build Settings.

## Controls
- W / A / S / D or Arrow Keys: Move the cube
- R: Restart the current level
- N: Continue to the next level after winning Level 1 or Level 2

## Gameplay
- Touch the green destination pad to win.
- Touch a moving obstacle to lose.
- The timer reaching zero also causes a loss.
- Level 1 time limit: 90 seconds
- Level 2 time limit: 75 seconds
- Level 3 time limit: 65 seconds

## Opening the project
1. Extract the ZIP file.
2. In Unity Hub, choose **Add** and select the extracted `CubePuzzleGame` folder.
3. Open it with Unity 6.0.23f1.
4. Open `Assets/CubePuzzle/CubePuzzle.unity` if it is not already open.
5. Press Play.

The UI canvas is created by the editor helper for the original scene. The runtime code also creates the same UI for later scenes when they are loaded.

## Notes
The original Level 1 maze, cube movement, collision handling, timer, win/lose logic, and restart behavior are retained. Levels 2 and 3 reuse the same gameplay systems with progressively more walls, hazards, and reduced time limits.
