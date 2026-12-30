using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace GardenFight.Telemetry
{
    /// <summary>Journal texte des chargements et rechargements de configuration (journal_configuration.log, à côté de l'exécutable).</summary>
    public static class ConfigJournal
    {
        public static string Format(DateTime when, string eventName, string result, string message, IList<string> changes)
        {
            var sb = new StringBuilder();
            sb.Append(when.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)).Append(" | ").Append(eventName).Append(" | ").Append(result).Append(" | ").AppendLine(message);
            if (changes != null) foreach (var c in changes) sb.Append("    ").AppendLine(c);
            return sb.ToString();
        }

        public static void Append(string path, string text)
        {
            var dir = Path.GetDirectoryName(path); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(path, text, new UTF8Encoding(false));
        }
    }
}
