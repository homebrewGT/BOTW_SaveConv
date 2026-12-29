# BOTW_SaveConv

Converts Breath of the Wild saves between Switch and Wii U. Both consoles must be on the same game update version.

**Window:** run `BOTW_SaveConv.exe`, pick the folder containing `option.sav`, and click Convert.

**Command line:** `BOTW_SaveConv.exe <save folder> [output folder] [--force]` (use `mono` on Linux/macOS).

Originals are never modified. `--force` converts saves with an unrecognized version.

Hero's Path conversion and version detection are based on [BotW Save Manager](https://github.com/DeltaJordan/BotW-Save-Manager) by Jordan Zeotni.
