using System;

namespace MochiGrove.Shell.Runtime
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public int quality = 2;
        public int displayMode;
        public int width;
        public int height;
        public bool vsync = true;
        public int frameLimit = 60;
        public float shadowDistance = 110;
        public float fov = 70;
        public bool bloom = true;
        public float master = 1;
        public float music = .7f;
        public float sfx = .85f;
        public float ambience = .75f;
        public float ui = .8f;
        public bool muteWhenUnfocused = true;
        public float mouseSensitivity = 1;
        public float gamepadSensitivity = 1;
        public bool invertMouse;
        public bool invertGamepad;
        public bool rumble = true;
        public bool toggleSprint;
        public bool toggleAim;
        public bool toggleWheel;
        public int promptStyle;
        public float textScale = 1;
        public bool subtitles = true;
        public bool reducedMotion;
        public float screenShake = 1;
        public bool damageNumbers = true;
        public bool alwaysShowNeeds;
        public int captionSize = 1;
        public float captionBackground = .7f;
        public string trainingOverrides;
        public string missionOverrides;
        public string placeOverrides;
        public string channelOverrides;
    }
}
