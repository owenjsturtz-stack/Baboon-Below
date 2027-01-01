using UnityEngine;

namespace BB
{
    /// <summary>Small helpers that show an effect on everyone else's headset too.</summary>
    public static class SharedEffects
    {
        public static void Send(int kind, Vector3 start, Vector3 end, Color color)
        {
            if (MultiplayerManager.Online)
                MultiplayerManager
                    .Others(MultiplayerManager.Begin(GameEvent.Effect).Byte(kind).Vector(start).Vector(end)
                    .Byte((int)(Mathf.Clamp01(color.r) * 255)).Byte((int)(Mathf.Clamp01(color.g) * 255))
                    .Byte((int)(Mathf.Clamp01(color.b) * 255)));
        }

        public static void Read(MessageBuffer message)
        {
            int k = message.Byte();
            var start = message.Vector();
            var end = message.Vector();
            var color = new Color(message.Byte() / 255f, message.Byte() / 255f, message.Byte() / 255f);
            switch (k)
            {
                case 0:
                    VisualEffects.Shock(start, end.x, color, .45f, .8f);
                    SoundPlayer.Play("slam", start, .8f);
                    break;
                case 1:
                    VisualEffects.Bolt(start, end, color, .06f);
                    SoundPlayer.Play("zap", start, .8f);
                    break;
                case 2:
                    VisualEffects.Boom(start, end.x, color);
                    SoundPlayer.Play("explode", start, .8f);
                    break;
                case 3:
                    VisualEffects.Burst(VisualEffects.T.Glow, start, 12, 1.5f, .12f, .6f, color);
                    break;
                case 4:
                    SoundPlayer.Play("ooh", start, 1, end.x);
                    break;
                case 5:
                    SoundPlayer.Play("cheer", start, 1, end.x);
                    break;
            }
        }
    }
}
