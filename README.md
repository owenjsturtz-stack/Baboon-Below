# Baboon Below

![The cover: a baboon holds up a hammer and the golden banana, and behind the title Old Mossjaw raises his stone fists in front of the moon](docs/pictures/hero.jpg)

Baboon Below is a VR dungeon adventure for Meta Quest. You are a baboon, and you move by pushing off the floor and walls with your hands. Fight your way down, beat the Mandrill King and win back the golden banana.

**[Download the game](../../releases/latest)** for Meta Quest 2, 3, 3S and Pro, or for a Windows PC with a VR headset.

> The game was tested on a PC with robot players, but not on a real headset yet.

## The game

![The start: a campfire at night, a wooden sign with PLAY ALONE, PLAY WITH FRIENDS, SETTINGS and QUIT, and the temple in the moonlight](docs/pictures/start.jpg)

The rooms, traps, enemies, loot and events change every time you go down. Between runs you return to the castle. There you spend golden bananas on upgrades that last, pick your starting weapon and put on the armor you found.

- 4 worlds, 13 kinds of enemies and 4 bosses: a mossy crypt, a hot forge, a crystal mine and a frozen palace
- 15 weapons with special moves
- 38 boons that change how you fight
- Secret rooms behind hollow walls, climbing towers, lever puzzles, a golden idol and an arena
- Huge bosses: Old Mossjaw waits in a ruin under the night sky, the others in high halls
- A shelf in the castle that collects a figure of every monster you beat
- 36 achievements, a daily run, and curses if you want it harder
- A film camera for photos and videos, with selfie, first person and third person view
- Up to 4 players: join a public game, or make up your own code and meet your friends from any Wi-Fi

| Mossy Crypt | Ember Forge |
|:---:|:---:|
| ![A heap of gold and a treasure chest in a mossy stone hall](docs/pictures/mossy-crypt.jpg) | ![A wooden bridge over glowing lava](docs/pictures/ember-forge.jpg) |
| **Crystal Deep** | **Frozen Palace** |
| ![Rails that lead down into the mine](docs/pictures/crystal-deep.jpg) | ![A cold hall with tall windows, pillars and the well that leads down](docs/pictures/frozen-palace.jpg) |
| **Old Mossjaw, the first boss** | **Velvet Widow, the queen of the mine** |
| ![A stone giant with a glowing heart in a ruin under the full moon](docs/pictures/boss.jpg) | ![A giant purple spider in a dark cave](docs/pictures/widow.jpg) |

## Play together

![A friend sits at the round table in the castle and waves, next to the friends board](docs/pictures/friends.jpg)

The big Code Machine in the castle gives you three choices:

- **Single player**: only you, nobody can join.
- **Public game**: play with anyone. You get a random code like MANGO42.
- **My own code**: make up a code and tell your friends. Whoever types the same code lands in your game, from any Wi-Fi in the world.

Your friends sit down at the round table in the castle while they play. There you can join them or invite them with one push.

You can always see your code over the gate, on the machine and in the menu. The game asks you once before it goes online. Online play is for players aged 13 and older.

### The owner and the moderators

A baboon with a floating golden crown and THE OWNER under the name is the person who made the game. Your game checks that it is really them. The golden door in the castle leads to the owner's room.

The owner can choose up to five moderators who help to keep the game friendly. They have a silver badge and their own rooms in a hallway of the castle. There are no codes for this: the game knows them by the Meta account on their headset, also after an update.

The owner and the moderators can ban players who are mean or cheat; banned players can still play alone. [How bans work](https://owenjsturtz-stack.github.io/Baboon-Below/privacy.html#owner)

![The owner's room behind the golden door: purple walls, piles of gold, a red carpet and the big ban hammer in the hand](docs/pictures/owner-room.jpg)

## The camera

![The camera in the castle: a wooden frame with a live picture, and buttons for the view, FOV, smoothing and distance](docs/pictures/camera.jpg)

Press the left stick in to take it out, and once more to put it away. If the left stick turns you, press the right one in.

| Button | What it does |
|---|---|
| Selfie, first person, third person | From where the camera looks |
| FOV | How much fits into the picture, from 50 to 100 |
| Smoothing | How calm the picture is, from 0 to 100 |
| Distance | How far away the third person view is, from 1 to 5 |
| Lens or from front | Selfie: the lens on the front or the back. Third person: your back or your face |
| Follow | The camera flies along with you |
| Shape | Wide, or tall for phones |
| Photo and timer | Takes a photo now, or after 3 or 10 seconds. The trigger of the hand that holds the camera works too |
| Video (Quest) | Starts and stops a video with the sound of the game |
| Window (PC) | Shows the film in the game window, so that a screen recorder can record it |

Hold the camera by its ropes. Let go and it stays in the air. Photos are saved in *Pictures/Baboon Below* and videos in *Movies/Baboon Below*. They stay on your device.

> Videos on the Quest have not been tried on a real headset yet.

## Install it on a Quest

1. Turn on Developer Mode for your headset. [Meta explains how](https://developers.meta.com/horizon/documentation/android-apps/enable-developer-mode). Meta asks you to be at least 18 for this, so get a parent to help if you are younger.
2. Download `BaboonBelow.apk` from the [release page](../../releases/latest). If the game should [update itself](#the-app-that-updates-itself), take `BaboonBelow-AutoUpdate.apk` instead.
3. Connect the headset to your computer with a USB cable. Put it on and allow USB debugging.
4. Open Meta's Developer Hub app on the computer and drag the APK file into the Device Manager. [Meta's guide](https://developers.meta.com/horizon/documentation/unity/ts-mqdh-deploy-build/) shows this step.
5. In the headset, open the Library, choose **Unknown Sources** and start Baboon Below.

If you have version 1.0 on your headset, uninstall it first. The headset refuses the new version otherwise. Your old progress is lost once, but not with later updates.

### The app that updates itself

`BaboonBelow-AutoUpdate.apk` is the same game, but you don't need a cable for updates. You only need one of the two apps.

- Install it like the normal app. If you already have the normal app, install it over that one and your progress stays.
- Every time you start it, it looks here on GitHub for a new version. It loads the new version while you play (about 400 MB) and asks you before it installs it.
- The first time, the headset asks if Baboon Below may install apps. Allow it, otherwise the game can't update itself.
- For the update the game closes. Wait a minute, then start it again.

Looking for updates tells GitHub your internet address. [More about that](https://owenjsturtz-stack.github.io/Baboon-Below/privacy.html#updates)

## Play it on a PC with a VR headset

1. Download `BaboonBelow-PC.zip` from the [release page](../../releases/latest) and unpack the whole file.
2. Connect your headset to the PC with Quest Link, Air Link or SteamVR.
3. Start `BaboonBelow.exe`. The window stays black for a few seconds first.

The PC version needs a headset. There is no keyboard and mouse mode in the download.

## Controls

| Action | How |
|---|---|
| Move | Push off the floor and walls with your hands |
| Hop | Push off the floor hard with both hands |
| Climb | Hold GRIP on ivy, vines and climbing walls |
| Turn | Turn your body. Or switch on *Joystick Turning* in the settings, then the right stick turns you |
| Fight | Hold GRIP to take out your weapon, then swing |
| Throw | Let go while swinging, and the weapon flies back to you |
| Special move | TRIGGER, after hitting things to charge it up |
| Ground slam | Raise both hands, then smash the floor. It also stops the shockwave of a boss |
| Parry | Hit an enemy at the moment it glints |
| Swap weapons | Put your hand behind your shoulder and press GRIP |
| Camera | Press the left stick in |
| Pause, settings and map | MENU button |
| See your health | Look at the green beads on your wrist. Each one is a part of your health |

Your hands do all the moving, there is no jump button and no walking with the stick. `HOW.TO.PLAY.txt` on the release page explains everything else.

## Open the project in Unity

1. Install [Git LFS](https://git-lfs.com) before you clone. The models, textures and sounds are about 1 GB.
2. Open the folder with Unity 6000.7.1f1 and Android Build Support.
3. Choose **Baboon Below > Open The Game Scene** in the menu bar and press Play.
4. Online play uses Unity's Relay and Lobby services. For your own copy, link the project to your Unity account under **Edit > Project Settings > Services**. Everything else works without it.

## Credits

Made with Unity. The font is Bangers by Vernon Adams, used under the SIL Open Font License. This game is not connected with Gorilla Tag, Another Axiom or Meta.
