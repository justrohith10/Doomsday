larp (release build) for GTA VI, Xbox Series files.

1. configure.cmd   once: asks for the game's folder (the one with game_scarlett_master.exe).
                   Run it again to change it.
2. series-x.cmd    starts the game; it sees an Xbox Series X.
   series-s.cmd    the same, as an Xbox Series S.
                   Either keeps the intro video with -Intro: series-x.cmd -Intro

options.ini        the frame-rate cap and the game's budget for streamed textures (lower it for a
                   card whose memory fills); read at each launch, the file explains each line.

Gamepads: Xbox pads, and DualShock 4 and DualSense pads over USB or Bluetooth.

In the game: F9 shows the performance panel (frame rate and time, memory); F10 the settings menu:
the upscaler (DLSS or FSR) with its mode and sharpening, frame generation (by DLSS or FSR) and
Reflex, kept for the next launch.

What runs write stays here: cache\ (translated shaders, made during the first runs, so the first
loads are slow), data\ (the game's saves and settings), logs\play.log. To hand on a problem:
logs\play.log. bin\ is the program; BUILD.txt says which build it is.

To update: unpack the new package into a new folder and move data\ (and cache\, game-dir.txt) over;
options.ini comes with the package, so set your values again.

Needs Windows 10/11 x64 and an NVIDIA card with a current driver.
