# Baboon Below

![The castle hall: the Code Machine on the left, a club in the hand, and a red carpet that leads to the glowing dungeon gate](docs/pictures/castle.jpg)

Baboon Below is a VR dungeon adventure for Meta Quest. You are a baboon, and you move by pushing off the floor and walls with your hands, like in Gorilla Tag. Fight your way down, beat the Mandrill King and win back the golden banana.

**[Download the game](../../releases/latest)** for Meta Quest 2, 3, 3S and Pro, or for a Windows PC with a VR headset.

> The game was tested on a PC with robot players, but not on a real headset yet.

## The game

The rooms, traps, enemies, loot and events change every time you go down. Between runs you return to the castle. There you spend golden bananas on upgrades that last, pick your starting weapon and put on the armor you found.

- 4 worlds, 13 kinds of enemies and 4 bosses
- 15 weapons with special moves
- 38 boons that change how you fight
- Secret rooms, climbing towers, lever puzzles and an arena
- 36 achievements, a daily run, and curses if you want it harder
- Up to 4 players: join a public game, or make up your own code and meet your friends from any Wi-Fi

| Mossy Crypt | Ember Forge |
|:---:|:---:|
| ![A slime in a mossy stone room](docs/pictures/mossy-crypt.jpg) | ![A dark tunnel with glowing lava cracks](docs/pictures/ember-forge.jpg) |
| **Crystal Deep** | **Frozen Palace** |
| ![A walking bomb and a hexer in a blue crystal cave](docs/pictures/crystal-deep.jpg) | ![A fight with a hexer on an icy marble floor](docs/pictures/frozen-palace.jpg) |
| **The dungeon gate** | **Velvet Widow, one of the bosses** |
| ![A stone baboon face with a golden portal in its mouth](docs/pictures/gate.jpg) | ![A giant purple spider, photographed in the castle hall](docs/pictures/widow.jpg) |

## Play together

The big Code Machine in the castle gives you three choices:

![Two baboons wave next to the Code Machine, which shows the code MANGO42](docs/pictures/code-machine.jpg)

- **Single player**: only you, nobody can join.
- **Public game**: play with anyone. You get a random code like MANGO42.
- **My own code**: make up a code and tell your friends. Whoever types the same code lands in your game, from any Wi-Fi in the world.

You can always see your code over the gate, on the machine and in the menu. The game asks you once before it goes online. Online play is for players aged 13 and older.

### The owner

A baboon with a floating golden crown and THE OWNER under the name is the person who made the game. Your game checks that it is really them. The golden door in the castle leads to the owner's room.

The owner can ban players who are mean or cheat; banned players can still play alone. [How bans work](https://owenjsturtz-stack.github.io/Baboon-Below/privacy.html#owner)

![The owner's room behind the golden door: a throne between coloured windows, piles of gold, a red carpet and the ban hammer stuck in a stone](docs/pictures/owner-room.jpg)

## Install it on a Quest

1. Turn on Developer Mode for your headset. [Meta explains how](https://developers.meta.com/horizon/documentation/android-apps/enable-developer-mode). Meta asks you to be at least 18 for this, so get a parent to help if you are younger.
2. Download `BaboonBelow.apk` from the [release page](../../releases/latest).
3. Connect the headset to your computer with a USB cable. Put it on and allow USB debugging.
4. Open Meta's Developer Hub app on the computer and drag the APK file into the Device Manager. [Meta's guide](https://developers.meta.com/horizon/documentation/unity/ts-mqdh-deploy-build/) shows this step.
5. In the headset, open the Library, choose **Unknown Sources** and start Baboon Below.

If you have version 1.0 on your headset, uninstall it first. The headset refuses the new version otherwise. Your old progress is lost once, but not with later updates.

## Play it on a PC with a VR headset

1. Download `BaboonBelow-PC.zip` from the [release page](../../releases/latest) and unpack the whole file.
2. Connect your headset to the PC with Quest Link, Air Link or SteamVR.
3. Start `BaboonBelow.exe`. The window stays black for a few seconds first.

The PC version needs a headset. There is no keyboard and mouse mode in the download.

## Controls

| Action | How |
|---|---|
| Move | Push off the floor and walls with your hands |
| Jump | Push down hard with both hands, or press A |
| Climb | Hold GRIP on ivy, vines and climbing walls |
| Turn | Right stick |
| Fight | Hold GRIP to take out your weapon, then swing |
| Throw | Let go while swinging, and the weapon flies back to you |
| Special move | TRIGGER, after hitting things to charge it up |
| Ground slam | Raise both hands, then smash the floor |
| Parry | Hit an enemy at the moment it glints |
| Swap weapons | Put your hand behind your shoulder and press GRIP |
| Pause, settings and map | MENU button |

If moving with your arms isn't for you, turn on stick walking in the menu. `HOW.TO.PLAY.txt` on the release page explains everything else.

## Open the project in Unity

1. Install [Git LFS](https://git-lfs.com) before you clone. The models, textures and sounds are about 1 GB.
2. Open the folder with Unity 6000.7.1f1 and Android Build Support.
3. Choose **Baboon Below > Open The Game Scene** in the menu bar and press Play.
4. Online play uses Unity's Relay and Lobby services. For your own copy, link the project to your Unity account under **Edit > Project Settings > Services**. Everything else works without it.

## Credits

Made with Unity. The font is Bangers by Vernon Adams, used under the SIL Open Font License. This game is not connected with Gorilla Tag, Another Axiom or Meta.
