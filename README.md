# The Thirsting Blade

Open-world samurai game built around real sword fighting. See `CLAUDE.md` for structure and rules.

Play: run `Builds/Windows/TheThirstingBlade.exe`, or in Unity choose **Game > Open Playable Scene** and press Play.

| Key | Action |
|---|---|
| WASD, Shift | Walk, run |
| Mouse | Look. In a duel it is your sword hand: the blade guards wherever you hold it, at any angle |
| Hold left button and sweep | Cut along the sweep, in any direction. Sweep back and the next cut flows from where the blade ended, faster and heavier |
| Quick click, or F | Thrust |
| Right button during your own windup | Pull the cut back (feint) |
| Space, Q | Dodge, kick |
| E, M | Talk, take, sit down; map |
| R, H, F3, Esc | Draw or sheathe, hide help, frame meter, pause |

Wounds are shallow while a fighter keeps their **balance**. Blocks, hits and parries wear it down; when it breaks the fighter stands open, and the next cut is decisive. Two cuts thrown into the same space clash. Swinging a settled guard into the blow parries it; waving it about does not. There are no bars: balance shows in how the fighter holds the sword.

Third-party material: the ronin was made by the author in Tripo AI; the samurai is built with MakeHuman/MPFB (CC0 assets); leg animations come from the author's Mixamo files, plants from the author's `Models` folder.

## Making characters
`Tools/AssetPipeline/people.py` lists everyone; `make_human.py <name>` builds one of them on the shared body. `Body` is that bare body. It needs MPFB in `Tools/.blender` (not in git). To set it up on a new machine, set `BLENDER_USER_RESOURCES` to that folder, run `blender --online-mode --command extension install mpfb --sync --enable`, and unpack the CC0 "MakeHuman system assets" pack into `Tools/.blender/extensions/.user/blender_org/mpfb/data`.
