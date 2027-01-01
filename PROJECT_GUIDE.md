# Baboon Below: project guide

This guide explains where everything is and how to change the usual things. Unity version: 6000.7.1f1.

## Open, play, build

1. Open **Unity Hub**, choose the project "My project" and wait until Unity has loaded it.
2. Open the scene `Assets/BaboonBelow/BaboonBelow.unity` and press the **Play** button. Without a headset the game starts in its test mode with keyboard and mouse.
3. To make the game files, use the menu **Baboon Below** at the top of Unity. The finished files land in the folder `Builds`.
4. To install it on a Quest, plug the headset in and double-click `Builds/Install on Quest.bat`.

The game builds its world with scripts when it starts. That is why the scene looks almost empty while you edit: change the scripts, not the scene.

## Folders

| Folder | What is in it |
|---|---|
| `Assets/BaboonBelow/Scripts` | all scripts of the game, sorted by topic |
| `Assets/BaboonBelow/Editor` | tools that only run inside Unity: import rules and building |
| `Assets/BaboonBelow/Resources` | sounds, fonts, shaders and the textures of walls and floors |
| `Assets/BaboonBelow/Plugins/Android` | small Android helpers: self-updating, saving photos and videos |
| `Assets/Blender_Assets` | every 3D model: the Blender file, its textures and the file the game uses |
| `Project_Documents` | research, store rules, progress pictures and concepts |
| `Builds` | finished game files (not on GitHub) |

## How the parts work together

- `GameManager` starts everything and calls the other scripts in every frame, always in the same order.
- `ControllerInput` reads headset, controllers, keyboard or the test robot. Nothing else asks for buttons.
- `PlayerMovement` turns the movement of your hands into running, jumping and climbing.
- `DungeonRun` decides what happens in a run: next floor, next room, rewards, winning and losing.
- `World` builds the castle and the dungeon floors. The same number (seed) always gives the same floor, so all players see the same.
- `Enemy` holds what all monsters share. Every monster and boss has its own script on top of it.
- `MultiplayerManager` sends messages between the players. The kinds of messages are in `GameEvent`.
- `SaveSystem` keeps everything in `SaveData`. Never rename a field in `SaveData`, or old save files lose it.

## How to change usual things

| I want to change | Look here |
|---|---|
| how fast and strong running is | `Movement/MovementFeel.cs`. The owner can try numbers in the game: owner menu, MY POWERS, RUNNING |
| turning with the stick | `Movement/JoystickTurningSetting.cs` (OFF for new players) |
| rows of the settings menu | `UI/GameMenus.PauseMenu.cs` |
| health, damage and speed of a monster | `Enemies/EnemyType.cs` |
| what a monster does | its own script in `Enemies` or `Bosses` |
| damage and reach of a weapon | `Combat/WeaponType.cs` |
| boons and castle upgrades | `Progression/BoonType.cs`, `Progression/UpgradeType.cs` |
| colors and light of a world | `Dungeons/World.Themes.cs` |
| shapes of the rooms | `Dungeons/World.RoomShapes.cs` |
| version number | `Core/GameConstants.cs` |

## 3D models

Every model has three parts with the same name:

- the Blender file: `Assets/Blender_Assets/<group>/<Name>.blend`
- its two textures: `Assets/Blender_Assets/Textures/Resources/Tex/<Name>_a.png` (colors) and `<Name>_n.png` (bumps and shine)
- the file the game loads: `Assets/Blender_Assets/Exports/Resources/Models/<Name>.fbx`

To change a model: open the .blend file in Blender, change it, open the tab **Scripting**, choose the text **SEND TO THE GAME** and press the play button above it. Then click on the Unity window and wait a moment. Keep the names of bones and parts, because the scripts look for them.

| Model | Group | What it is |
|---|---|---|
| Baboon | Models | the player |
| Gloop, Rattler, Flapjaw, Sporeling, Shellback, Fuseling, Hexer, Skitter | Enemies | normal monsters: slime, skeleton, bat, mushroom, armored charger, walking bomb, witch, spider |
| Mimic, Guard, Wisp, Thief, Brute | Enemies | chest that bites, royal guard, ice spirit, banana thief, swamp brute |
| Mossjaw, Magmaw, Widow, King | Bosses | the four bosses |
| Items | Weapons | weapons, bananas, relics and other things to pick up |
| Gear | Weapons | armor pieces |
| Hall, Decor | Environment | parts of the castle, and decoration of the worlds |
| Props | Props | torches, chests, pots, gates, traps and other things in rooms |
| Machine, Owner, Staff, Camera | Props | code machine, owner's room, moderator rooms, film camera |

## Every script

All scripts are in `Assets/BaboonBelow/Scripts`. A name with a point, like `World.Ground.cs`, is one part of a bigger script: all `World.…` files together are `World`.

### Audio: music and sounds

| Script | What it does |
|---|---|
| `SoundPlayer.cs` | Sounds and layered music |

### Bosses: the four bosses

| Script | What it does |
|---|---|
| `BossEnemy.cs` | Shared parts of the three big fights: attack picking, phases, arms that reach for a point |
| `MagmawBoss.cs` | Lava worm of the Ember Forge |
| `MandrillKingBoss.Look.cs` | How the king moves his body, and what happens when he is beaten |
| `MandrillKingBoss.cs` | The Mandrill King |
| `MossjawBoss.cs` | Stone giant of the Mossy Crypt |
| `VelvetWidowBoss.Look.cs` | How the Velvet Widow moves her legs and shows her attacks |
| `VelvetWidowBoss.cs` | Velvet Widow, queen of the Crystal Deep |

### Camera: the camera you can take out: views, tablet, photos, video

| Script | What it does |
|---|---|
| `CameraController.cs` | The film camera: decides where it is, what it sees and how often it paints its picture |
| `CameraDouble.cs` | Your own baboon the way others see it: with head, hat, armor and badge |
| `CameraEar.cs` | Listens to everything the game plays while a video is being made |
| `CameraPhotos.cs` | Takes photos with the film camera and saves them as pictures |
| `CameraRecorder.cs` | Makes a video of what the film camera sees and what the game plays |
| `CameraSettings.cs` | Everything a player can change on the film camera |
| `CameraTablet.Buttons.cs` | The buttons on the camera and what they show |
| `CameraTablet.cs` | The camera you hold in your hands: a wooden frame with a live picture and buttons for everything it can do |
| `CameraView.cs` | From where the film camera looks |

### Castle: the castle: boards, training, shop, armoury, code machine

| Script | What it does |
|---|---|
| `CastleHub.Armoury.cs` | The armoury in the castle, and the baboons that live there |
| `CastleHub.Boards.cs` | The boards in the castle: upgrades, friends, looks and records |
| `CastleHub.CodeMachine.cs` | The Code Machine in the castle and the signs that show the code |
| `CastleHub.Exhibits.cs` | The show pieces of the castle: portals, armor, weapons, relics, trophies and the baboons who hang around |
| `CastleHub.Training.cs` | The training corner that teaches a new player |
| `CastleHub.cs` | The place between runs: upgrades, weapons, looks, friends and practice |
| `CodeMachineScreen.cs` | What the Code Machine shows: single player, public games and your own code |
| `NpcBaboon.cs` | Uncle Bo and other baboons that just stand around |

### Combat: weapons, hits, throwing, special attacks, things that fly

| Script | What it does |
|---|---|
| `FightingMoves.Updating.cs` | What the fighting moves do in every frame, and what follows after a kill |
| `FightingMoves.cs` | All fighting moves of the local player that use the whole body |
| `HitInfo.cs` | Everything one hit does |
| `Projectile.Flight.cs` | Moves everything that flies |
| `Projectile.Hits.cs` | What happens when something flying hits |
| `Projectile.Looks.cs` | How every flying thing looks |
| `Projectile.cs` | Anything flying through the air |
| `ProjectileKind.cs` | Everything that can fly through the air and hurt somebody |
| `SharedEffects.cs` | Small helpers that show an effect on everyone else's headset too |
| `Weapon.cs` | One weapon you own: which kind, how rare, how upgraded and its bonus powers |
| `WeaponBonus.cs` | Extra effects a weapon can have |
| `WeaponHand.Specials.cs` | Throwing, and the special attack of every weapon |
| `WeaponHand.cs` | One hand of the local player: swinging, throwing, specials |
| `WeaponKind.cs` | The kinds of weapons |
| `WeaponModel.cs` | A weapon model shown in a hand |
| `WeaponType.cs` | The values of one kind of weapon: damage, reach, speed |

### Core: start of the game, constants, tools many scripts use

| Script | What it does |
|---|---|
| `AssetLoader.cs` | Loads models, textures, sounds and shaders once and keeps them |
| `AutoUpdater.cs` | The auto-update app: looks on GitHub for a newer version, loads it while you play and installs it when you say yes |
| `FrameRateGuard.cs` | Keeps the headset picture smooth |
| `GameConstants.cs` | Numbers used everywhere |
| `GameManager.Headset.cs` | Finds out whether a headset is there and starts VR |
| `GameManager.Messages.cs` | What to do with every message from the other players |
| `GameManager.cs` | Starts everything and runs the game loop |
| `Helpers.cs` | Small tools that many scripts use: random numbers, colors, curves, new objects |
| `MeshShapes.cs` | Simple meshes built in code |
| `SeededRandom.cs` | Repeatable random numbers: the same seed builds the same dungeon on every headset |
| `ShaderIds.cs` | Shader property ids |

### Dungeons: random floors, rooms, traps, the run from floor to floor

| Script | What it does |
|---|---|
| `Biome.cs` | The look of one world: colors, stones, light and sounds |
| `Breakable.cs` | Something breakable: pot, crate, barrel or cracked wall |
| `Corridor.cs` | A corridor between two rooms with a stone door in the middle |
| `CorridorPart.cs` | A piece of a corridor: from where to where, how far the wall is on the left and right, and whether there is a pit with a bridge |
| `DungeonRun.Ending.cs` | The way to the next floor, winning, losing and going home |
| `DungeonRun.Fights.cs` | Waves of monsters, and the reward after a fight |
| `DungeonRun.Rooms.cs` | What happens when somebody enters a room |
| `DungeonRun.StartAndSave.cs` | Starting a run, saving it and going on with it later |
| `DungeonRun.Sync.cs` | Keeps the run the same for everybody |
| `DungeonRun.cs` | One trip into the temple: floors, fights, winning and losing |
| `FloorEvent.cs` | Some floors have something strange going on |
| `FloorEvents.cs` | Special events that change one floor |
| `Lever.cs` | A lever you really pull with your hand |
| `LitMeshBuilder.cs` | Collects triangles, then paints torch light into every corner |
| `RewardType.cs` | What you can get after a room |
| `Room.cs` | One room of the dungeon: its plan, walking grid and everything built inside it |
| `RoomState.cs` | Whether a room is still closed, in a fight or cleared |
| `RoomType.cs` | What kind of room it is |
| `RunPhase.cs` | What is going on: castle, loading, dungeon or the end of a run |
| `RunStats.cs` | The numbers shown at the end of a run |
| `SpecialRooms.NewerRooms.cs` | The newer rooms: tower, arena, lever riddle, wishing well, smith and the prisoner |
| `SpecialRooms.OrbRush.cs` | The orb rush: collect every orb before the time is over |
| `SpecialRooms.WellSmithCaptive.cs` | The wishing well, the smith and the captive |
| `SpecialRooms.cs` | What stands inside the special rooms: chests, shop, shrine, totem, orb rush and resting place |
| `Trap.cs` | One trap in a room |
| `WallEdge.cs` | Two meters of wall: its foot, the way into the room, the side it looks to, and how many tiles it is away from the middle of that side |
| `World.CastleBuild.cs` | Builds the castle hall step by step |
| `World.CastleHall.cs` | The castle between runs: a great hall with columns, a starry ceiling, coloured windows and glowing portals |
| `World.CastleSides.cs` | The sides of the castle hall: portals, shop, ivy and light beams |
| `World.Colliders.cs` | What you can touch in the dungeon: colliders that fit the pictures |
| `World.DoorsAndCorridors.cs` | Doors, corridors and what you can see through them |
| `World.EnemyPaths.cs` | How monsters find their way |
| `World.FloorDrawing.cs` | Turns the plan of a floor into rooms, walls and doors |
| `World.FloorLayout.cs` | The map of a floor: which rooms there are, how they hang together and where they stand |
| `World.FloorTiles.cs` | Floor tiles, bridges, bars and pits |
| `World.Ground.cs` | Where somebody stands: which room, how high the floor is, and whether there is a pit |
| `World.InventedRooms.cs` | Makes up new room shapes, so that every floor is different |
| `World.ModeratorHallway.cs` | Builds the hallway with the five moderator rooms |
| `World.NewerRooms.cs` | Builds the special things of the newer room types |
| `World.OwnerRoom.cs` | Builds the golden room of the owner |
| `World.RoomBuilding.cs` | Builds the walls, torches and props of a room |
| `World.RoomShapes.cs` | The shapes of rooms: a big book of drawings, and rooms the game makes up by itself |
| `World.Themes.cs` | What rooms look like: their theme, what hangs on the walls and from the roof, and what stands and lies around |
| `World.TrapsAndHazards.cs` | Everything on the floor that hurts: traps, fire, poison and geysers |
| `World.WallsAndFloors.cs` | The bones of the dungeon: walls, roofs, tiles and corridors, built from the plans of the rooms |
| `World.cs` | Builds and runs the dungeon |

### Effects: light, colors, sparks, numbers

| Script | What it does |
|---|---|
| `Atmosphere.cs` | Mood of the current place: fog, light on characters, and short light flashes |
| `LightSource.cs` | One light in a room |
| `VisualEffects.Updating.cs` | Moves all running effects and clears them away |
| `VisualEffects.cs` | Particles, flying chunks, shockwaves, slashes and damage numbers |

### Enemies: all monsters and how they think

| Script | What it does |
|---|---|
| `AttackTurns.cs` | Only a few enemies attack the same player at once, so fights stay fair |
| `BananaThief.cs` | Banana Thief |
| `EliteKind.cs` | Stronger versions of normal monsters |
| `Enemy.Death.cs` | What happens when a monster dies |
| `Enemy.Hits.cs` | How monsters take damage, and how the other players hear about it |
| `Enemy.Movement.cs` | Walking, chasing, turning and biting |
| `Enemy.Spawning.cs` | How monsters appear, and how their model is put together |
| `Enemy.Updating.cs` | What every monster does in every frame |
| `Enemy.cs` | A monster |
| `EnemyKind.cs` | All monsters and bosses |
| `EnemyState.cs` | What a monster is doing right now |
| `EnemyType.cs` | The values of one kind of monster: health, damage, size, speed |
| `FlapjawBat.cs` | Bat |
| `FuselingBomb.cs` | Walking bomb |
| `GloopSlime.cs` | Bouncy slime |
| `HexerWitch.cs` | Witch |
| `IceWisp.cs` | Ice spirit |
| `MimicChest.cs` | Looks exactly like a treasure chest |
| `MonsterHitBoxes.cs` | Rounded boxes around the visible body of every monster, bone by bone |
| `MonsterHitShape.cs` | The visible body of a monster as rounded boxes that move with its bones |
| `PracticeDummy.cs` | Practice dummy in the camp |
| `RattlerSkeleton.cs` | Skeleton |
| `RoyalGuard.cs` | Royal guard of the Frozen Palace |
| `ShellbackCharger.cs` | Armoured charger |
| `SkitterSpider.cs` | Spider |
| `SporelingMushroom.cs` | Mushroom |
| `SwampBrute.cs` | Swamp Brute |

### Friends: friend list, invites, blocking

| Script | What it does |
|---|---|
| `FriendData.cs` | Friends, requests and blocked players in the save file |
| `FriendsBoard.Pages.cs` | The pages for finding friends, requests and privacy |
| `FriendsBoard.cs` | The friends board in the castle |
| `FriendsManager.Network.cs` | Talks with the games of friends |
| `FriendsManager.Requests.cs` | Friend requests, invites and blocking |
| `FriendsManager.cs` | Friends: who is around, requests, invites and privacy |
| `KnownPlayer.cs` | People you know |

### Moderation: owner, moderators, bans

| Script | What it does |
|---|---|
| `AirSteps.cs` | An owner power: hold a trigger and a glowing step appears under that hand |
| `BanHammer.cs` | Only the owner can hold it |
| `BanList.Enforcing.cs` | Sends banned players home and shares the list between the players |
| `BanList.cs` | Who may not play online, and until when |
| `ChestBadge.cs` | The badge on the chest: OWNER in gold, MODERATOR in silver |
| `GameOwner.Messages.cs` | What the owner's game tells the others, and how they check that it is really the owner |
| `GameOwner.Powers.cs` | What the owner can do to other players |
| `GameOwner.cs` | There is exactly one owner |
| `InvisibleBarrier.cs` | An invisible wall in a doorway |
| `ModeratorHallway.cs` | The hallway with the five moderator rooms |
| `ModeratorMenus.Keypad.cs` | The keypad at the doors and the sign with the moderator's name |
| `ModeratorMenus.Menu.cs` | The small menu of the moderators |
| `ModeratorMenus.RoomBoard.cs` | The board with the five rooms |
| `ModeratorMenus.cs` | Everything about moderators that you press: the keypad at their doors, the small menu, the sign and the owner's board |
| `Moderators.Messages.cs` | What players tell each other about moderators, and how that is checked |
| `Moderators.OnlineShelf.cs` | Loads and saves the papers of the moderators online |
| `Moderators.Papers.cs` | The moderators' papers: how they look, how they get from headset to headset, and how a moderator is recognised |
| `Moderators.RoomCodes.cs` | New codes for the five rooms, and removing a moderator |
| `Moderators.SignIn.cs` | How a moderator gets a room with a one-time code |
| `Moderators.Team.cs` | What the owner and the moderators can change |
| `Moderators.Updating.cs` | What is checked again and again |
| `Moderators.cs` | The owner's five moderators |
| `OwnerKey.cs` | The open half of the owner's key |
| `OwnerMenu.Pages.cs` | The pages of the owner's menu |
| `OwnerMenu.cs` | The owner's menu: a board in your left hand that you press with your right hand |
| `OwnerRoom.cs` | The owner's own room in the castle |
| `SignatureCheck.Curve.cs` | The mathematics behind the signatures |
| `SignatureCheck.cs` | Signatures that only the owner of the game can make and everybody can check (Ed25519 with SHA-512, after the public domain TweetNaCl) |

### Movement: running on the hands, turning with the stick

| Script | What it does |
|---|---|
| `HandCollision.cs` | Moves a hand through the world without letting it go into walls or floors |
| `JoystickTurningSetting.cs` | The setting "Joystick Turning" |
| `MovementFeel.cs` | The numbers that decide how running on your hands feels |
| `PlayerMovement.Body.cs` | The body: falling, sliding over the floor, ducking, and not going through walls |
| `PlayerMovement.Hands.cs` | How the hands push, hold and climb |
| `PlayerMovement.Safety.cs` | Remembers the last good place to stand, and brings you back there when you fall out of the world |
| `PlayerMovement.cs` | Running on your hands |
| `TrackedHand.cs` | One hand of the player and what it touches |

### Multiplayer: messages between players, online games, codes

| Script | What it does |
|---|---|
| `CodeWords.cs` | Random codes for public games, and a filter for words nobody wants to read |
| `GameEvent.cs` | Everything that can happen in a game and that all headsets must agree on |
| `MessageBuffer.cs` | A small box of bytes for messages |
| `MultiplayerManager.Connecting.cs` | Opening, joining and leaving a game |
| `MultiplayerManager.Traffic.cs` | Sends and receives the messages |
| `MultiplayerManager.cs` | Multiplayer |
| `OnlineLobby.BanShelf.cs` | The online shelf where the ban list is kept |
| `OnlineLobby.Joining.cs` | Finding and joining a game, with a code or at random |
| `OnlineLobby.KeepingOpen.cs` | Keeps the own game open and on the list |
| `OnlineLobby.ModeratorShelf.cs` | The online shelf with the papers of the moderators |
| `OnlineLobby.Requests.cs` | Talks with Unity's online service |
| `OnlineLobby.cs` | Every shared game has a code, and everybody with the same code plays together |

### Player: the baboon, reading the controllers

| Script | What it does |
|---|---|
| `BaboonModel.cs` | The baboon body: follows a head and two hands |
| `ControllerInput.cs` | One place for all controls: headset, keyboard and mouse, or the automatic test player |
| `Cosmetics.cs` | All fur colors and hats a baboon can wear |
| `HandInput.cs` | What one controller does right now |
| `Player.Health.cs` | Damage, healing, being knocked out and getting up again |
| `Player.Poses.cs` | Sends the own movement and shows the movement of the others smoothly |
| `Player.cs` | One player: you, or a friend in the same game |

### Progression: boons, upgrades, armor, relics, loot, achievements

| Script | What it does |
|---|---|
| `Achievement.cs` | Goals that pay out golden bananas once |
| `ArmorPiece.cs` | One piece of armor you own: its kind, how rare it is and its bonus powers |
| `ArmorStat.cs` | What armor can do for you |
| `ArmorType.cs` | One kind of helmet, chest plate, bracers or charm |
| `BoonFamily.cs` | The families of boons |
| `BoonKind.cs` | All boons a player can choose during a run |
| `BoonType.cs` | One boon: its name, text, family and highest level |
| `CurseRules.cs` | Extra difficulty you can switch on after your first win |
| `Loot.cs` | Bananas, golden bananas and hearts that lie around and fly to you |
| `PlayerArmor.cs` | The armor you wear and the pieces lying in your armoury |
| `PlayerLevel.cs` | Experience: every fight makes your baboon a little stronger, for good |
| `Relic.cs` | Rare treasures |
| `Rewards.MorePrizes.cs` | The newer prizes |
| `Rewards.cs` | Prizes you choose or pick up with your hands |
| `RunInventory.cs` | What you carry during one run: weapons, boons and bananas |
| `UpgradeKind.cs` | Upgrades from the castle that stay forever |
| `UpgradeType.cs` | One castle upgrade: its name, price and highest level |

### SaveSystem: the save file

| Script | What it does |
|---|---|
| `SaveData.cs` | Everything the game remembers |
| `SaveSystem.cs` | Reads and writes the save file, and keeps a backup of it |
| `SavedRun.cs` | A run you stopped in the middle, so you can go on another day |

### Testing: robots that play and check the game

| Script | What it does |
|---|---|
| `TestRobot.Badges.cs` | Picture test for the badges |
| `TestRobot.Camera.cs` | Test steps for the film camera, used in scripts for the test robot: film on, film view third, film fov 90, film shot NAME  |
| `TestRobot.Castle.cs` | The robot in the castle: walking to the gate and trying what stands there |
| `TestRobot.DoorTests.cs` | Runs through doors on the hands and checks that nobody gets lost |
| `TestRobot.Feel.cs` | Measures how running feels, on an empty test floor: "feel run 5", "feel slide 5", "feel jump 5", "feel wall 5" |
| `TestRobot.Fighting.cs` | How the robot fights |
| `TestRobot.FloorChecks.cs` | Checks many floors: every room can be reached and nothing overlaps |
| `TestRobot.Floors.cs` | Robot tests for floors and rooms |
| `TestRobot.Friends.cs` | Tests the menus, taking a break, and playing with a friend |
| `TestRobot.HandTests.cs` | Tests that use only the hands: running, climbing and reaching |
| `TestRobot.Hitboxes.cs` | Robot tests for hitboxes |
| `TestRobot.Moderators.cs` | Robot tests for the moderators |
| `TestRobot.Pictures.cs` | Takes pictures of monsters and rooms to check how they look |
| `TestRobot.Playing.cs` | The robot plays a dungeon run: finds rooms, opens doors, takes rewards |
| `TestRobot.Script.cs` | Runs a list of test steps, one after the other |
| `TestRobot.Turning.cs` | Tests "Joystick Turning" with a pretend headset and pretend controllers, so the whole way from the stick to the turning body is checked |
| `TestRobot.cs` | A simple robot that plays the game to test it |
| `TestSettings.cs` | Settings for automatic test runs (only used in the editor and in test builds) |

### UI: menus, buttons, health bar, map

| Script | What it does |
|---|---|
| `GameMenus.Hands.cs` | How fingers press buttons and pick things up |
| `GameMenus.PauseMenu.cs` | The pause menu with settings and help |
| `GameMenus.cs` | Signs, buttons and messages in the world |
| `HUD.Updating.cs` | Moves the health bar, the rings and the map |
| `HUD.cs` | Everything that floats in your view: health, bananas, map, boss bar, screen tints |
| `Interactable.cs` | Something in the world you can reach for: a weapon on a stand, a boon tablet, a chest |
| `LoadingScreen.cs` | The sign you see while a place is being built: its name, a tip and three hopping bananas |
| `PushButton.cs` | A button you push with your hand, point at and pull the trigger, or click with the mouse |

### Editor tools (`Assets/BaboonBelow/Editor`)

| Script | What it does |
|---|---|
| `BBImport.cs` | Picks the right import settings for everything inside the Baboon Below folder |
| `BBManifest.cs` | Adds the few extra things the headset needs: finding friends on the Wi-Fi, staying visible behind the Quest menu, a start picture and the rules for the network |
| `BBOpen.cs` | Opens the game together with the project, lets Play always start the game, and shows the camp in the scene while you are editing |
| `BBSetup.Builds.cs` | Makes the game files: Quest, the auto-update app, Windows and the test build |
| `BBSetup.cs` | Menu: Baboon Below |
| `BBShaders.cs` | Makes sure every version of the game's shaders that is needed ends up in the app, and writes down which ones did |
