using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using GardenFight.Core;
using GardenFight.Data;

namespace GardenFight.Validation
{
    public sealed class HardcodedViolation { public string File; public int Line; public string Literal; public string Text; public override string ToString() => File + ":" + Line + " nombre en dur '" + Literal + "' → " + Text.Trim(); }

    /// <summary>
    /// Détecte les nombres de réglage écrits en dur dans les scripts de gameplay.
    /// Autorisés : 0, 1, 2, 0.5. Toute autre valeur doit venir des données, ou être marquée "// TECH:" (constante technique justifiée).
    /// </summary>
    public static class HardcodedNumberScanner
    {
        private static readonly Regex Number = new Regex(@"(?<![\w.])(0[xX][0-9a-fA-F]+|\d+\.?\d*(?:[eE][+-]?\d+)?|\.\d+)[fFdDmMuUlL]*(?![\w])", RegexOptions.Compiled);
        public const string Marker = "TECH:";

        public static List<HardcodedViolation> ScanDirectory(string dir)
        {
            var all = new List<HardcodedViolation>();
            foreach (var f in Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)) all.AddRange(ScanText(File.ReadAllText(f), Path.GetFileName(f)));
            return all;
        }

        public static List<HardcodedViolation> ScanText(string text, string fileName)
        {
            var result = new List<HardcodedViolation>();
            var lines = text.Replace("\r\n", "\n").Split('\n');
            bool inBlock = false;
            for (int i = 0; i < lines.Length; i++)
            {
                string raw = lines[i];
                if (raw.Contains(Marker) || raw.TrimStart().StartsWith("using ")) { StripBlock(raw, ref inBlock); continue; }
                string code = Strip(raw, ref inBlock);
                foreach (Match m in Number.Matches(code))
                {
                    if (IsAllowed(m.Value)) continue;
                    result.Add(new HardcodedViolation { File = fileName, Line = i + 1, Literal = m.Value, Text = raw });
                }
            }
            return result;
        }

        private static bool IsAllowed(string literal)
        {
            string t = literal.TrimEnd('f', 'F', 'd', 'D', 'm', 'M', 'u', 'U', 'l', 'L');
            if (!double.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v)) return false;
            return v == 0 || v == 1 || v == 2 || v == 0.5;
        }

        private static void StripBlock(string s, ref bool inBlock) { Strip(s, ref inBlock); }

        private static string Strip(string s, ref bool inBlock)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                if (inBlock) { if (s[i] == '*' && i + 1 < s.Length && s[i + 1] == '/') { inBlock = false; i++; } continue; }
                if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '/') break;
                if (s[i] == '/' && i + 1 < s.Length && s[i + 1] == '*') { inBlock = true; i++; continue; }
                if (s[i] == '"') { i++; while (i < s.Length && s[i] != '"') { if (s[i] == '\\') i++; i++; } sb.Append(' '); continue; }
                if (s[i] == '\'') { i++; while (i < s.Length && s[i] != '\'') { if (s[i] == '\\') i++; i++; } sb.Append(' '); continue; }
                sb.Append(s[i]);
            }
            return sb.ToString();
        }
    }

    public sealed class InvalidCaseResult { public string Case; public List<string> Expected = new List<string>(); public List<string> Actual = new List<string>(); public bool Rejected; public bool Passed; }

    /// <summary>Rejoue chaque jeu de données fautif de donnees_invalides/ et vérifie qu'il est refusé avec le code attendu (ATTENDU.txt).</summary>
    public static class InvalidDatasetRunner
    {
        public static List<InvalidCaseResult> RunAll(string invalidRoot)
        {
            var results = new List<InvalidCaseResult>();
            foreach (var dir in Directory.GetDirectories(invalidRoot))
            {
                var r = new InvalidCaseResult { Case = Path.GetFileName(dir) };
                string expectedFile = Path.Combine(dir, "ATTENDU.txt");
                if (File.Exists(expectedFile))
                    foreach (var line in File.ReadAllLines(expectedFile)) if (line.StartsWith("CODE:")) r.Expected.Add(line.Substring(5).Trim());
                var load = DesignerDataLoader.Load(new DirectoryDataSource(dir));
                r.Rejected = !load.Success;
                foreach (var i in load.Report.Issues) if (i.Severity == Severity.Error) r.Actual.Add(i.Code);
                r.Passed = r.Rejected && r.Expected.Count > 0 && r.Expected.TrueForAll(c => r.Actual.Contains(c));
                results.Add(r);
            }
            return results;
        }
    }
}
