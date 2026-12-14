# The Forgotten Village

Open the repository root in Unity Hub with Unity **6000.0.80f1**. Allow the first asset import to finish.

## Full game

Open `Assets/Scenes/rpgpp_lt_scene_1.0.unity` and press Play. For a player build, keep this scene first among enabled scenes, followed by all six houses. The village and house transitions depend on this list.

## Ending demo

In Unity, select **Forgotten Village → Play Abandoned House demo**. This shortcut seeds simulated progress for the ending. Use the village scene for a fresh playthrough.

## Raspberry Pi

Follow the [setup and play guide](RASPBERRY_PI_SETUP_AND_PLAY_GUIDE.md) for hardware setup. The [service README](raspberry_pi/README.md) and [API reference](raspberry_pi/API.md) describe the recognition server.

## Verification

After Unity imports the project on Windows, run **Verification/Compile.ps1** in PowerShell to check C# compilation. In Unity Test Runner, run the Edit Mode test **StartupSceneHasLiveCameraAndAllSixBuildDestinations** to check scene wiring.

From the **raspberry_pi** directory, install dependencies with **python -m pip install -r requirements-dev.txt**, then run **python -m pytest tests -q**.

## Submission materials

- [Final presentation](Final_Presentation/Mechatronics_Final_Presentation.pptx) and [PDF preview](Final_Presentation/Presentation_Preview.pdf)
- [Game script](Game_Script.md), [class diagrams](The_Forgotten_Village_Class_Diagrams_Exact_Format.md) and [team roles](team_division.md)
- [Technical verification](Final_Presentation/Technical_Verification.md) records the earlier demo configuration. The current build starts in the village.
