# Conditions Met

A real-time strategy game for PC VR, made with Unity 6 and OpenXR. You die at your desk, wake up inside the game you played for
ten years, and lead its people with your own hands. If the Hall of your village falls, you die and return to an earlier moment.

Web page: https://lukascs.github.io/conditions-met/

**State: in development.** Four peoples with two missions each, seven gifts, saving. An automatic player wins all eight missions in the real
game, but nobody has worn a headset with it yet and no person has played a whole mission. There is no download yet.

It is made first for the Meta Quest 2 with Touch controllers, connected to a Windows PC. Other OpenXR headsets and bare hands come second.

## Open it

1. Unity 6000.6.7f1 with Windows build support. Open the folder `game`.
2. Tests and builds: `pwsh tools/check.ps1 -Core` (no Unity needed) and `pwsh tools/unity.ps1 -Task All`.
3. While you work: `pwsh tools/check.ps1 -Module All` (does everything compile), `pwsh tools/check.ps1 -Missions` (the missions, no Unity needed).
4. Run a build with `-flat` to use mouse and keyboard instead of a headset. `F` and `G` do what your people does with its hands, `M` opens the menu.

The voice files are not in this repository. Without them the game shows captions only.

No licence has been chosen yet, so all rights are reserved. The TextMesh Pro files in `game/Assets/TextMesh Pro` belong to Unity,
and the Liberation Sans font in that folder has its own licence.
