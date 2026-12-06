# Orbit Salvage

Orbit Salvage is a 2D arcade game built in Unity for a Week 1 game development mini-project. Pilot a salvage ship, recover equipment, and dodge debris as the pace picks up.

## Play

1. Install **Unity 6.3 LTS (6000.3.30f1)** and add this repository's folder as a project in Unity Hub.
2. Open **Assets → Scenes → SampleScene** in the Unity Editor.
3. Press **Play**, then click **Start Run** or press **Enter**.

Use **← / →** or **A / D** to steer.

| Object | Effect |
| --- | --- |
| Battery | +1 point |
| Satellite part | +3 points |
| Debris | −1 life |

You start with three lives. Missed objects carry no penalty. The run ends when you lose your last life. **Play Again** starts a fresh run, and your best score is saved locally.

## Project

- **Assets/OrbitSalvage.cs** handles controls, spawning, scoring, the HUD, and audio.
- **Assets/SalvageItem.cs** animates falling objects and detects catches with 2D triggers.
- **Assets/Scenes/SampleScene.unity** is the game scene.

The game includes a moving starfield, animated pickups, a mechanical engine hum, and sound cues for collisions, launch, and game over. Current score and lives are also logged to the Unity Console on contact.
