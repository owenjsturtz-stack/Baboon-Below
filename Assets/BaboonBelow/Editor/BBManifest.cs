using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Adds the few extra things the headset needs: finding friends on the Wi-Fi, staying visible behind the Quest menu, a start picture and the rules for the network.</summary>
    public sealed class BBManifest : IPostGenerateGradleAndroidProject
    {
        const string NS = "http://schemas.android.com/apk/res/android"; public int callbackOrder => 20000;
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml"); if (!File.Exists(file)) { Debug.LogWarning("[Baboon Below] no manifest at " + file); return; }
            var x = new XmlDocument(); x.Load(file); var root = x.DocumentElement; foreach (var p in new[] { "INTERNET", "ACCESS_NETWORK_STATE", "ACCESS_WIFI_STATE", "CHANGE_WIFI_MULTICAST_STATE" }) Permission(x, root, "android.permission." + p);
            // only the auto-update app may install its own updates, the normal one must never ask for that
            if (BBSetup.Auto) foreach (var p in new[] { "REQUEST_INSTALL_PACKAGES", "UPDATE_PACKAGES_WITHOUT_USER_ACTION" }) Permission(x, root, "android.permission." + p);
            foreach (XmlElement a in x.GetElementsByTagName("activity")) { bool main = false; foreach (XmlElement c in a.GetElementsByTagName("action")) if (c.GetAttribute("name", NS) == "android.intent.action.MAIN") main = true; if (!main) continue; Meta(x, a, "com.oculus.vr.focusaware", "true"); a.SetAttribute("resizeableActivity", NS, "false"); }
            Extras(x, root["application"], path); x.Save(file); NoEyes(Path.Combine(path, "xrmanifest.androidlib/AndroidManifest.xml")); Debug.Log("[Baboon Below] manifest ready");
        }
        /// <summary>What the headset reads before the game runs: the picture it shows while the game starts, and that nothing may be sent to websites without encryption.</summary>
        static void Extras(XmlDocument x, XmlElement app, string path)
        {
            string xml = Path.Combine(path, "src/main/res/xml"), assets = Path.Combine(path, "src/main/assets"), pic = Path.Combine(Application.dataPath, "BaboonBelow/Splash.png"); Directory.CreateDirectory(xml); File.WriteAllText(Path.Combine(xml, "network_security_config.xml"), "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<network-security-config>\n    <base-config cleartextTrafficPermitted=\"false\" />\n</network-security-config>\n"); app.SetAttribute("networkSecurityConfig", NS, "@xml/network_security_config");
            if (!File.Exists(pic)) { Debug.LogWarning("[Baboon Below] no start picture at " + pic); return; } Directory.CreateDirectory(assets); File.Copy(pic, Path.Combine(assets, "vr_splash.png"), true); Meta(x, app, "com.oculus.ossplash", "true");
        }
        /// <summary>The game never looks at your eyes, so it must not ask for it. Quest 2 and 3 cannot even do that.</summary>
        static void NoEyes(string file)
        {
            if (!File.Exists(file)) return; var x = new XmlDocument(); x.Load(file); var bad = new System.Collections.Generic.List<XmlNode>(); foreach (var tag in new[] { "uses-feature", "uses-permission" }) foreach (XmlElement e in x.GetElementsByTagName(tag)) if (e.GetAttribute("name", NS).ToLowerInvariant().Contains("eye_tracking")) bad.Add(e); if (bad.Count == 0) return; foreach (var n in bad) n.ParentNode.RemoveChild(n); x.Save(file); Debug.Log("[Baboon Below] removed eye tracking from the app");
        }
        static void Permission(XmlDocument x, XmlElement root, string name)
        {
            foreach (XmlElement e in root.GetElementsByTagName("uses-permission")) if (e.GetAttribute("name", NS) == name) return; var n = x.CreateElement("uses-permission"); n.SetAttribute("name", NS, name); root.AppendChild(n);
        }
        static void Meta(XmlDocument x, XmlElement at, string name, string value)
        {
            foreach (XmlElement e in at.GetElementsByTagName("meta-data")) if (e.GetAttribute("name", NS) == name) { e.SetAttribute("value", NS, value); return; } var n = x.CreateElement("meta-data"); n.SetAttribute("name", NS, name); n.SetAttribute("value", NS, value); at.AppendChild(n);
        }
    }
}
