# High Poly Head - RaceMenu Patcher

This Synthesis patcher makes High Poly Head the default for eligible races and character creation presets in RaceMenu. It keeps vanilla head parts selectable wherever it cannot verify that their replacements cover the same sexes and races.

This project is a fork of EzioTheDeadPoet's [HighPolyHead-RaceMenuPatcher](https://github.com/EzioTheDeadPoet/HighPolyHead-RaceMenuPatcher).

To some this might look like a useless thing since "it is only a few clicks", well while that is correct those are clicks you can save yourself (if you love creating characters a lot even more so) or others (if you are making a collection or wabbajack modlist).

## Requirements

- An enabled `High Poly Head.esm`.
- The .NET 10 SDK to build and run this patcher in Synthesis.
- You need to have finished your NPC replacer setup.
    - It can be changed afterwards, but you should sort out all your NPC overwrites and patches before using this.
    - I highly recommend [focustense's EasyNPC Tool](https://www.nexusmods.com/skyrimspecialedition/mods/52313) for managing your NPCs.
- You need to remove all other patches you might have that address the character creation with in regards to High Poly Head.
    - This means patches that remove Vanilla headparts from character creation by tweaking heaparts in the headpart records or the race records. (Using the Vampire fix included with the High Poly Head FOMOD is fine!)
- A working Synthesis setup. [Synthesis installation guide](https://mutagen-modding.github.io/Synthesis/Installation/)
- Make sure to run Synthesis through your Mod Manager (in my case Mod Organizer 2).

## Installation

- To use a hosted copy of this fork, add it manually as a Git Repository patcher in Synthesis using its repository URL. [Git Repository patcher guide](https://mutagen-modding.github.io/Synthesis/Git-Repository-Patcher/#manual-input)
- To use a local checkout, add `High Poly Head - RaceMenu Patcher.sln` as a Local Solution patcher. [Synthesis guide for solution patchers](https://mutagen-modding.github.io/Synthesis/devs/Running-and-Debugging/)
- The original release and its `.synth` file are available from the upstream mod page. [Original Nexus Mods release](https://www.nexusmods.com/skyrimspecialedition/mods/71332)

## Usage

Well now that the patcher is imported into Synthesis only thing left is to select it (and other patchers you want to run) and to run them.  
Make sure that the generated esp is enabled in your loadorder after closing Synthesis.

## FAQ

### What does the patcher do?

- It matches head parts defined by `High Poly Head.esm` to parts defined by the base game or official DLC. It removes the `00KLH_` prefix from the High Poly Head EditorID and checks the full remaining ID and head-part type. If the match is ambiguous, it logs the issue and skips the match.
- It applies those matches to eligible race defaults and character creation presets. A preset is an NPC record with the `IsCharGenFacePreset` flag that an eligible race lists as a starting face.
- It clears the vanilla part's `Playable` flag only if the replacement is playable and covers every sex and race supported by the vanilla part. If coverage is narrower or the race lists cannot be verified, the vanilla choice remains available.
- When a race default changes, the patcher adds the original part directly to affected NPCs that lack an explicit part of that type. This keeps those NPCs consistent with their existing FaceGen and helps prevent the dark face bug. [Dark Face Bug](https://ck.uesp.net/wiki/Dark_Face_Bug)

### Why did the patcher stop on an NPC?

An NPC patching error stops the run. The error reports the NPC's EditorID and FormKey. If the patcher needs to preserve an NPC's original appearance and cannot resolve an explicit head part, it also reports that part's FormKey. Stopping prevents an incomplete run from being reported as successful after race defaults have changed.

### Can I look at the code?

The source is in this repository under the [GPL-3.0 license](License.md).

### Why did the original author make this patcher?

- Because I want to improve the quality of modded setups. Especially the ones I share in the form of Wabbajack Modlist similar to many other and collections.
- And because I am a programmer and we love to spent multiple hours on code to save ourself from having to do stuff manually. This has multiple reasons,
    - we recognized a pattern and want to automate it.
    - we are "lazy" and rather spent a lot of time one time in excitement, than maybe slightly less time but more often and more boring.
    - we like a challenge.
    - we started something and got the urge to finish it.

## Special Thanks - Credits

- Thanks to [@JanuarySnow](https://github.com/JanuarySnow) who worked for me on the [1st prototype](https://github.com/JanuarySnow/hph_replacer) of this, based on my back then still lacking knowledge of the NPC headpart problem (mainly because my test setup used a HPH NPC overhaul).
- Thanks to Noggog for creating Mutagen and Synthesis which made this possible at all.
- Thanks to my supporters listed in the [Hall of Fame](https://eziothedeadpoet.github.io/AboutMe/HALLOFFAME.html)
