using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace GardenFight.Telemetry
{
    /// <summary>Journal des niveaux de difficulté réellement lus par le jeu au début de chaque vague (observation en partie réelle).</summary>
    public static class DifficultyLog
    {
        public const string Header = "date_heure;partie_id;vague;niveau;pv_x;vitesse_x;effectifs_x;graines_x;nuisibles_prevus;pv_total_prevu";

        public static string Row(DateTime when, string gameId, int wave, float level, float hp, float speed, float count, float reward, int planned, float totalHp)
        {
            string F(float v) => v.ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',');
            return string.Join(";", when.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), gameId, wave, F(level), F(hp), F(speed), F(count), F(reward), planned, F(totalHp));
        }

        public static void Append(string path, string row)
        {
            bool isNew = !File.Exists(path);
            var dir = Path.GetDirectoryName(path); if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.AppendAllText(path, (isNew ? Header + Environment.NewLine : "") + row + Environment.NewLine, new UTF8Encoding(isNew));
        }
    }
}
