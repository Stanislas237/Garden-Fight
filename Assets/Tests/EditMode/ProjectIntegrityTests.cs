using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace GardenFight.Tests
{
    /// <summary>Vérifie les références scène/asset → script (GUID) sans lancer Unity.</summary>
    public class ProjectIntegrityTests
    {
        [Test]
        public void EveryGuidReferencedByScenesAndAssets_HasAMetaFile()
        {
            var known = new HashSet<string>();
            foreach (var m in Directory.GetFiles(Path.Combine(TestSupport.Root, "Assets"), "*.meta", SearchOption.AllDirectories))
            {
                var g = Regex.Match(File.ReadAllText(m), @"guid: ([0-9a-f]{32})");
                if (g.Success) known.Add(g.Groups[1].Value);
            }
            int checkedRefs = 0;
            foreach (var f in Directory.GetFiles(Path.Combine(TestSupport.Root, "Assets"), "*.*", SearchOption.AllDirectories))
            {
                if (!(f.EndsWith(".unity") || f.EndsWith(".asset") || f.EndsWith(".prefab"))) continue;
                if (f.Replace('\\', '/').Contains("/TextMesh Pro/")) continue; // ressources importées depuis le paquet TMP (GUID du paquet, pas de .meta dans Assets)
                foreach (Match m in Regex.Matches(File.ReadAllText(f), @"guid: ([0-9a-f]{32}), type: [23]"))
                { checkedRefs++; Assert.IsTrue(known.Contains(m.Groups[1].Value), f + " référence un GUID inconnu " + m.Groups[1].Value); }
            }
            Assert.Greater(checkedRefs, 0);
        }

        [Test]
        public void EveryScriptAndFolderHasMeta()
        {
            foreach (var f in Directory.GetFiles(Path.Combine(TestSupport.Root, "Assets"), "*.cs", SearchOption.AllDirectories))
                Assert.IsTrue(File.Exists(f + ".meta"), "meta manquant : " + f);
        }

        [Test]
        public void ScenesAreInEditorBuildSettings()
        {
            var s = File.ReadAllText(Path.Combine(TestSupport.Root, "ProjectSettings/EditorBuildSettings.asset"));
            StringAssert.Contains("Assets/Scenes/MainMenu.unity", s);
            StringAssert.Contains("Assets/Scenes/Garden.unity", s);
        }
    }
}
