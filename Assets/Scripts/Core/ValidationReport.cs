using System.Collections.Generic;
using System.Text;

namespace GardenFight.Core
{
    public enum Severity { Info, Warning, Error }

    /// <summary>Un problème détecté, formulé pour être compris par un non-programmeur.</summary>
    public sealed class ValidationIssue
    {
        public Severity Severity;
        public string Code;     // identifiant stable, ex. ENEMY_ID_DUP (utilisé par les tests)
        public string File;     // fichier source (nuisibles.csv...)
        public int Line;        // ligne du fichier, 0 si non applicable
        public string Message;  // explication en français
        public string Hint;     // comment corriger

        public override string ToString()
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(Severity == Severity.Error ? "ERREUR" : Severity == Severity.Warning ? "AVERT." : "INFO").Append("] ");
            sb.Append(Code).Append(" — ");
            if (!string.IsNullOrEmpty(File)) sb.Append(File).Append(Line > 0 ? " (ligne " + Line + ")" : "").Append(" : ");
            sb.Append(Message);
            if (!string.IsNullOrEmpty(Hint)) sb.Append(" → ").Append(Hint);
            return sb.ToString();
        }
    }

    public sealed class ValidationReport
    {
        private readonly List<ValidationIssue> _issues = new List<ValidationIssue>();

        public IReadOnlyList<ValidationIssue> Issues => _issues;
        public int ErrorCount { get; private set; }
        public int WarningCount { get; private set; }
        public bool HasErrors => ErrorCount > 0;

        public void Add(Severity severity, string code, string file, int line, string message, string hint = null)
        {
            _issues.Add(new ValidationIssue { Severity = severity, Code = code, File = file, Line = line, Message = message, Hint = hint });
            if (severity == Severity.Error) ErrorCount++;
            else if (severity == Severity.Warning) WarningCount++;
        }

        public void Error(string code, string file, int line, string message, string hint = null) => Add(Severity.Error, code, file, line, message, hint);
        public void Warning(string code, string file, int line, string message, string hint = null) => Add(Severity.Warning, code, file, line, message, hint);
        public void Info(string code, string file, string message) => Add(Severity.Info, code, file, 0, message);

        public bool HasCode(string code)
        {
            for (int i = 0; i < _issues.Count; i++) if (_issues[i].Code == code) return true;
            return false;
        }

        public string ToText()
        {
            var sb = new StringBuilder();
            sb.AppendLine("Rapport de validation : " + ErrorCount + " erreur(s), " + WarningCount + " avertissement(s).");
            foreach (var i in _issues) sb.AppendLine(i.ToString());
            return sb.ToString();
        }
    }
}
