# Orbit Salvage

**Orbit Salvage** is a single-player 2D arcade game built for a Week 1 Unity assignment. Pilot a salvage ship, recover falling equipment, and dodge debris. The goal is to beat your best score as the field gets busier.

## Getting started

1. Install **Unity 6.3 LTS (6000.3.30f1)** through Unity Hub.
2. Clone the repository or download and extract it using **Code → Download ZIP** on GitHub.
3. In Unity Hub, use **Add project from disk** and pick the folder containing `Assets`, `Packages`, and `ProjectSettings`.
4. In the Editor, open `Assets/Scenes/SampleScene.unity` and click **▶ Play**.
5. Click **Start Run** or press **Enter**.

## Controls

| Action | Input |
| --- | --- |
| Steer left or right | **← / →** or **A / D** |
| Start a run | **Start Run** button or **Enter** |
| Restart after game over | **Play Again** button or **Enter** |

## Gameplay

| Object | How to recognize it | Result on contact |
| --- | --- | --- |
| Battery | Teal, gently rocking | **+1 point** |
| Satellite part | Gold glow, wobbling panels | **+3 points** |
| Debris | Red glow, tumbling | **−1 life** |

- Each run starts with **three lives** and a score of **zero**. Letting any object pass is safe.
- As the score rises, new objects fall faster and spawn closer together.
- At zero lives, the game shows your final score and best score. **Play Again** resets the current run. The best score is stored locally with Unity's `PlayerPrefs`.
- The moving starfield, pulsing exhaust, and ship tilt give visual feedback as you steer. Score popups, a damage flash, a soft engine hum, and separate pickup, impact, launch, and game-over sounds make events easier to recognize.

## How it works

| Project file | Responsibility |
| --- | --- |
| [SampleScene.unity](Assets/Scenes/SampleScene.unity) | Entry scene with the camera, 2D lighting, and the Orbit Salvage controller. |
| [OrbitSalvage.cs](Assets/OrbitSalvage.cs) | Reads keyboard input through Unity Input System, moves the ship, spawns objects, tracks score and lives, saves the best score, and draws the HUD. It also generates the sprites and sounds at runtime. |
| [SalvageItem.cs](Assets/SalvageItem.cs) | Animates each object and reports contact with the ship through a 2D trigger. |

In Play Mode, the controller creates the ship and three starting objects. The ship uses a `Rigidbody2D` and `BoxCollider2D`. Each falling object uses a `Rigidbody2D` and a trigger `CircleCollider2D`. When a trigger overlaps the ship, the controller applies the object's effect and logs the current score and lives to the Unity Console.

## Quick demo

1. Start a run and move in both directions.
2. Catch a battery and a satellite part. Check the on-screen score and the Console.
3. Let an object pass, then hit debris. Check that only the hit costs a life.
4. Use up all three lives and choose **Play Again**. Check that the score resets, lives return to three, and the best score carries over.
