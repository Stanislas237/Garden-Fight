using System.IO;
using GardenFight.Data;

namespace GardenFight.Tests
{
    /// <summary>Accès aux vraies données du dépôt (le répertoire courant de l'éditeur Unity est la racine du projet).</summary>
    public static class TestSupport
    {
        public static string Root => Directory.GetCurrentDirectory();
        public static string DataDir => Path.Combine(Root, "donnees");
        public static string InvalidDir => Path.Combine(Root, "donnees_invalides");

        public static GameData LoadValid()
        {
            var r = DesignerDataLoader.Load(new DirectoryDataSource(DataDir));
            if (!r.Success) throw new System.Exception(r.Report.ToText());
            return r.Data;
        }

        /// <summary>Copie en mémoire des fichiers de donnees/ pour fabriquer des variantes.</summary>
        public static InMemoryDataSource LoadFiles()
        {
            var src = new InMemoryDataSource();
            foreach (var f in DesignerDataLoader.AllFiles) src.Files[f] = File.ReadAllText(Path.Combine(DataDir, f));
            return src;
        }
    }
}
