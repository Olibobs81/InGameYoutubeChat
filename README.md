# InGameYoutubeChat

BepInEx gorilla tag mod that puts your youtube live chat on a little tablet on your wrist if it works properly.

[![GitHub Downloads](https://img.shields.io/github/downloads/Olibobs81/InGameYoutubeChat/total)](https://github.com/Olibobs81/InGameYoutubeChat)

## how to install la mod

Drop `InGameYoutubeChat.dll` into `Gorilla Tag/BepInEx/plugins/` like usual.

## how to use la mod

- press `F9` on pc to open or close the config menu. Paste a youtube livestream link, video id, or `@handle` and it should connect when you press connect.
- press left `Y` in vr (or `F8` on pc) to toggle the wrist tablet on and off.
- click **Show on PC Display** in the `F9` menu if you want a draggable chat window on your monitor too.
- stuff saves to a config file i forgot where though

## buttons on la tablet

- **pin** - makes the tablet float there where your hand was when you pressed pin
- **up** - scrolls up
- **dn** - scrolls down
- **connect** - grabs the link from your clipboard and connects to it.
- **reload** - reconnects the chat.
- **hide** - turns the tablet off.

## la notes

- works on public and unlisted streams. does not work on private or members-only chat i dont think.


## building ig idk why i need to put this

Set your Gorilla Tag install path in `Directory.Build.props` and run:

```bash
dotnet build
```

## Disclaimer
**This product is not affiliated with Another Axiom Inc. or its videogames Gorilla Tag and Orion Drift and is not endorsed or otherwise sponsored by Another Axiom. Portions of the materials contained herein are property of Another Axiom. ©2021 Another Axiom Inc.**
