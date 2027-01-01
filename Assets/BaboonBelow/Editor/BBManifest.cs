using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace BB.EditorTools
{
    /// <summary>Adds the few extra things the headset needs: finding friends on the Wi-Fi, staying visible behind the Quest menu, a start picture and the rules for the network.</summary>
    public sealed class BBManifest : IPostGenerateGradleAndroidProject
    {
        const string NS = "http://schemas.android.com/apk/res/android";
        public int callbackOrder => 20000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string file = Path.Combine(path, "src/main/AndroidManifest.xml");
            if (!File.Exists(file))
            {
                Debug.LogWarning("[Baboon Below] no manifest at " + file);
                return;
            }

            var xmlDocument = new XmlDocument();
            xmlDocument.Load(file);
            var root = xmlDocument.DocumentElement;
            foreach (var part in new[] { "INTERNET", "ACCESS_NETWORK_STATE", "ACCESS_WIFI_STATE", "CHANGE_WIFI_MULTICAST_STATE" })
                Permission(xmlDocument, root, "android.permission." + part);
            // only the auto-update app may install its own updates, the normal one must never ask for that
            if (BBSetup.Auto)
            {
                foreach (var part in new[] { "REQUEST_INSTALL_PACKAGES", "UPDATE_PACKAGES_WITHOUT_USER_ACTION" })
                    Permission(xmlDocument, root, "android.permission." + part);
            }

            foreach (XmlElement xmlElement in xmlDocument.GetElementsByTagName("activity"))
            {
                bool main = false;
                foreach (XmlElement c in xmlElement.GetElementsByTagName("action"))
                {
                    if (c.GetAttribute("name", NS) == "android.intent.action.MAIN")
                        main = true;
                }

                if (!main)
                    continue;
                Meta(xmlDocument, xmlElement, "com.oculus.vr.focusaware", "true");
                xmlElement.SetAttribute("resizeableActivity", NS, "false");
                xmlElement.SetAttribute("excludeFromRecents", NS, "true");
            }

            Extras(xmlDocument, root["application"], path);
            xmlDocument.Save(file);
            NoEyes(Path.Combine(path, "xrmanifest.androidlib/AndroidManifest.xml"));
            ShopNames(Path.Combine(path, "xrmanifest.androidlib/AndroidManifest.xml"));
            Debug.Log("[Baboon Below] manifest ready");
        }

        /// <summary>What the headset reads before the game runs: the picture it shows while the game starts, and that nothing may be sent to websites without encryption.</summary>
        static void Extras(XmlDocument xmlDocument, XmlElement xmlElement, string path)
        {
            string combine = Path.Combine(path, "src/main/res/xml");
            string assets = Path.Combine(path, "src/main/assets");
            string pic = Path.Combine(Application.dataPath, "BaboonBelow/Splash.png");
            Directory.CreateDirectory(combine);
            File.WriteAllText(Path.Combine(combine, "network_security_config.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<network-security-config>\n    <base-config cleartextTrafficPermitted=\"false\" />\n</network-security-config>\n");
            xmlElement.SetAttribute("networkSecurityConfig", NS, "@xml/network_security_config");
            if (!File.Exists(pic))
            {
                Debug.LogWarning("[Baboon Below] no start picture at " + pic);
                return;
            }

            Directory.CreateDirectory(assets);
            File.Copy(pic, Path.Combine(assets, "vr_splash.png"), true);
            Meta(xmlDocument, xmlElement, "com.oculus.ossplash", "true");
        }

        /// <summary>The game never looks at your eyes, so it must not ask for it. Quest 2 and 3 cannot even do that.</summary>
        static void NoEyes(string file)
        {
            if (!File.Exists(file))
                return;
            var xmlDocument = new XmlDocument();
            xmlDocument.Load(file);
            var xmlNodes = new System.Collections.Generic.List<XmlNode>();
            foreach (var tag in new[] { "uses-feature", "uses-permission" })
            {
                foreach (XmlElement xmlElement in xmlDocument.GetElementsByTagName(tag))
                {
                    if (xmlElement.GetAttribute("name", NS).ToLowerInvariant().Contains("eye_tracking"))
                        xmlNodes.Add(xmlElement);
                }
            }

            if (xmlNodes.Count == 0)
                return;
            foreach (var xmlNode in xmlNodes)
                xmlNode.ParentNode.RemoveChild(xmlNode);
            xmlDocument.Save(file);
            Debug.Log("[Baboon Below] removed eye tracking from the app");
        }

        /// <summary>Unity writes the headsets with their secret names from before they came out. The store wants the names from the shop.</summary>
        static void ShopNames(string file)
        {
            if (!File.Exists(file))
                return;
            var xmlDocument = new XmlDocument();
            xmlDocument.Load(file);
            foreach (XmlElement entry in xmlDocument.GetElementsByTagName("meta-data"))
            {
                if (entry.GetAttribute("name", NS) == "com.oculus.supportedDevices")
                    entry.SetAttribute("value", NS, "quest2|questpro|quest3|quest3s");
            }

            xmlDocument.Save(file);
        }

        static void Permission(XmlDocument xmlDocument, XmlElement root, string name)
        {
            foreach (XmlElement xmlElement in root.GetElementsByTagName("uses-permission"))
            {
                if (xmlElement.GetAttribute("name", NS) == name)
                    return;
            }

            var element = xmlDocument.CreateElement("uses-permission");
            element.SetAttribute("name", NS, name);
            root.AppendChild(element);
        }

        static void Meta(XmlDocument xmlDocument, XmlElement xmlElement, string name, string value)
        {
            foreach (XmlElement e in xmlElement.GetElementsByTagName("meta-data"))
            {
                if (e.GetAttribute("name", NS) == name)
                {
                    e.SetAttribute("value", NS, value);
                    return;
                }
            }

            var element = xmlDocument.CreateElement("meta-data");
            element.SetAttribute("name", NS, name);
            element.SetAttribute("value", NS, value);
            xmlElement.AppendChild(element);
        }
    }
}
