using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using GardenFight.Core;

namespace GardenFight.Data
{
    public sealed class CsvRow
    {
        public int Line;
        public string[] Cells;
    }

    public sealed class CsvTable
    {
        public string FileName;
        public List<string> Headers = new List<string>();
        public List<CsvRow> Rows = new List<CsvRow>();
        public int IndexOf(string header) => Headers.IndexOf(header);
    }

    /// <summary>
    /// Lecteur CSV compatible Excel : séparateur ';' ou ',' ou tabulation détecté sur l'en-tête, guillemets,
    /// BOM UTF-8, lignes vides et lignes de commentaire (#) ignorées.
    /// </summary>
    public static class CsvParser
    {
        public static CsvTable Parse(string text, string fileName, ValidationReport report)
        {
            var table = new CsvTable { FileName = fileName };
            if (text == null) text = "";
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);

            char delimiter = DetectDelimiter(text);
            var cells = new List<string>();
            var cur = new StringBuilder();
            bool inQuotes = false;
            int line = 1, rowStartLine = 1;
            bool rowHasContent = false;
            bool headerDone = false;

            void EndCell() { cells.Add(cur.ToString()); cur.Clear(); }
            void EndRow()
            {
                EndCell();
                bool allEmpty = true;
                foreach (var c in cells) if (c.Trim().Length > 0) { allEmpty = false; break; }
                bool comment = cells.Count > 0 && cells[0].TrimStart().StartsWith("#");
                if (!allEmpty && !comment)
                {
                    if (!headerDone)
                    {
                        foreach (var h in cells) table.Headers.Add(h.Trim().ToLowerInvariant());
                        headerDone = true;
                    }
                    else table.Rows.Add(new CsvRow { Line = rowStartLine, Cells = cells.ToArray() });
                }
                cells.Clear();
                rowHasContent = false;
            }

            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (!rowHasContent) { rowStartLine = line; rowHasContent = true; }
                if (inQuotes)
                {
                    if (c == '"')
                    {
                        if (i + 1 < text.Length && text[i + 1] == '"') { cur.Append('"'); i++; }
                        else inQuotes = false;
                    }
                    else { if (c == '\n') line++; cur.Append(c); }
                }
                else if (c == '"') inQuotes = true;
                else if (c == delimiter) EndCell();
                else if (c == '\n') { EndRow(); line++; }
                else if (c != '\r') cur.Append(c);
            }
            if (inQuotes) report.Error("CSV_QUOTE_OPEN", fileName, rowStartLine, "Un guillemet n'est pas refermé.", "Vérifiez les guillemets de la cellule indiquée.");
            if (cur.Length > 0 || cells.Count > 0) EndRow();
            return table;
        }

        private static char DetectDelimiter(string text)
        {
            int idx = 0;
            while (idx < text.Length)
            {
                int end = text.IndexOf('\n', idx);
                if (end < 0) end = text.Length;
                string l = text.Substring(idx, end - idx).Trim();
                idx = end + 1;
                if (l.Length == 0 || l.StartsWith("#")) continue;
                int semi = Count(l, ';'), comma = Count(l, ','), tab = Count(l, '\t');
                if (semi >= comma && semi >= tab && semi > 0) return ';';
                if (tab > comma && tab > 0) return '\t';
                return semi == 0 && comma == 0 && tab == 0 ? ';' : ',';
            }
            return ';';
        }

        private static int Count(string s, char c) { int n = 0; foreach (char x in s) if (x == c) n++; return n; }
    }

    /// <summary>Lecture typée des cellules d'une table, avec messages d'erreur pour non-programmeur.</summary>
    public sealed class TableReader
    {
        private readonly CsvTable _table;
        private readonly ValidationReport _report;
        public bool HeadersOk { get; }

        public TableReader(CsvTable table, ValidationReport report, string[] required, string[] optional)
        {
            _table = table; _report = report;
            HeadersOk = true;
            foreach (var h in required)
                if (table.IndexOf(h) < 0)
                {
                    HeadersOk = false;
                    report.Error("CSV_COLUMN_MISSING", table.FileName, 1, "La colonne obligatoire '" + h + "' est absente.", "Ajoutez la colonne '" + h + "' dans l'en-tête (voir docs/GUIDE_IMPORT.md).");
                }
            var known = new HashSet<string>(required);
            foreach (var o in optional) known.Add(o);
            foreach (var h in table.Headers)
                if (!known.Contains(h)) report.Warning("CSV_COLUMN_UNKNOWN", table.FileName, 1, "La colonne '" + h + "' est inconnue et sera ignorée.");
        }

        public string Raw(CsvRow row, string col)
        {
            int i = _table.IndexOf(col);
            if (i < 0 || i >= row.Cells.Length) return "";
            return row.Cells[i].Trim();
        }

        public string Str(CsvRow row, string col, bool required = true)
        {
            string v = Raw(row, col);
            if (required && v.Length == 0) Empty(row, col);
            return v;
        }

        public float Float(CsvRow row, string col, bool required = true, float fallback = 0f)
        {
            string v = Raw(row, col);
            if (v.Length == 0) { if (required) Empty(row, col); return fallback; }
            if (float.TryParse(v.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) return f;
            _report.Error("CSV_BAD_NUMBER", _table.FileName, row.Line, "Colonne '" + col + "' : '" + v + "' n'est pas un nombre.", "Écrivez un nombre, par exemple 12 ou 0,5.");
            return fallback;
        }

        public int Int(CsvRow row, string col, bool required = true, int fallback = 0)
        {
            string v = Raw(row, col);
            if (v.Length == 0) { if (required) Empty(row, col); return fallback; }
            if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) return n;
            _report.Error("CSV_BAD_INTEGER", _table.FileName, row.Line, "Colonne '" + col + "' : '" + v + "' n'est pas un nombre entier.", "Écrivez un entier sans décimale, par exemple 50.");
            return fallback;
        }

        public bool Bool(CsvRow row, string col, bool required = true, bool fallback = false)
        {
            string v = Raw(row, col).ToLowerInvariant();
            if (v.Length == 0) { if (required) Empty(row, col); return fallback; }
            if (v == "true" || v == "1" || v == "oui" || v == "vrai") return true;
            if (v == "false" || v == "0" || v == "non" || v == "faux") return false;
            _report.Error("CSV_BAD_BOOL", _table.FileName, row.Line, "Colonne '" + col + "' : '" + v + "' n'est pas oui/non.", "Utilisez true/false (ou oui/non).");
            return fallback;
        }

        /// <summary>Énumération facultative : cellule vide = valeur par défaut, sans erreur.</summary>
        public T EnumOptional<T>(CsvRow row, string col, T fallback) where T : struct
        {
            return Raw(row, col).Length == 0 ? fallback : Enum(row, col, fallback);
        }

        public T Enum<T>(CsvRow row, string col, T fallback) where T : struct
        {
            string v = Raw(row, col);
            if (v.Length == 0) { Empty(row, col); return fallback; }
            if (System.Enum.TryParse(v, true, out T e) && System.Enum.IsDefined(typeof(T), e)) return e;
            _report.Error("CSV_BAD_ENUM", _table.FileName, row.Line, "Colonne '" + col + "' : '" + v + "' n'est pas une valeur autorisée.", "Valeurs possibles : " + string.Join(", ", System.Enum.GetNames(typeof(T))) + ".");
            return fallback;
        }

        private void Empty(CsvRow row, string col)
        {
            _report.Error("CSV_REQUIRED_EMPTY", _table.FileName, row.Line, "La cellule obligatoire '" + col + "' est vide.", "Renseignez une valeur dans la colonne '" + col + "'.");
        }
    }
}
