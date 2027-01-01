using System;
using System.Collections.Generic;

namespace BB
{
    /// <summary>Everything the game remembers. The names of the fields are the names in the save file, so never rename them.</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 2;
        public int golden;
        public int runs;
        public int wins;
        public int bestFloor;
        public int curse;
        public int maxCurse;
        public int kills;
        public int bossKills;
        public int slams;
        public int parries;
        public int bananasTotal;
        public int bestCombo;
        public int dailyDone;
        public int dailyBest;
        public int deaths;
        public int revives;
        public int thrown;
        public int bestLoop;
        public int climbDay;
        public float playTime, bestTime;
        public int[] up = new int[12];
        public int[] kindKills = new int[24];
        public int[] worn = new int[4];
        public int level = 1;
        public int xp;
        public int xpTotal;
        public int realms = 1;
        public int invites;
        public int events;
        public int thieves;
        public string uid = "";
        public List<int> weapons = new List<int> { 0, 1 };
        public List<int> feats = new List<int>();
        public List<int> hats = new List<int> { 0 };
        public List<int> seenBoons = new List<int>();
        public List<int> gear = new List<int>();
        public List<int> seenGear = new List<int>();
        public List<int> relics = new List<int>();
        public List<int> seenKinds = new List<int>();
        public FriendData friends = new FriendData();
        /// <summary>The last code you typed, and the key for online play. The key is empty until you play online for the first time.</summary>
        public string myCode = "";
        public string online = "";
        public int net;
        public int startWeapon = 1;
        public int fur;
        public int hat;
        public string name = "";
        public bool tutorial;
        // settings
        public float music = .6f;
        public float sfx = 1f;
        public float vignette = .5f;
        public float weaponPitch = 45f;
        /// <summary>"Joystick Turning" in the settings. OFF for everybody until they switch it on.</summary>
        public bool joystickTurning;
        /// <summary>How the stick turns: 0 smooth, 1 steps of 45 degrees, 2 steps of 30 degrees.</summary>
        public int turn = 1;
        public int res;
        /// <summary>Also shows my life in front of my eyes. Normally it is only on the wrist.</summary>
        public bool healthInView;
        public bool leftHanded;
        /// <summary>Only for the owner: other numbers for the feeling of running, 0 means normal.</summary>
        public float ownerPush, ownerTopSpeed, ownerFloorGrip;
        public bool toggle;
        public bool easy;
        /// <summary>Numbers that fly out of a monster when it gets hit.</summary>
        public bool hitNumbers;
        public bool haptics = true;
        /// <summary>A locked copy of my rights lies online, so this Meta account keeps them after a new installation.</summary>
        public bool ownerKept, roomKept;
        public bool badge = true;
        public CameraSettings camera = new CameraSettings();
        public SavedRun run = new SavedRun();
    }
}
