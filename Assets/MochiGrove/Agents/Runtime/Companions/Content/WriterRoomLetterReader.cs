using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using MochiGrove.Agents.Runtime.Letters;

namespace MochiGrove.Agents.Runtime.Companions.Content
{
    /// <summary>Reads the writers' room tabby-letter template. Definitions can be built at import time.</summary>
    public static class WriterRoomLetterReader
    {
        public static LetterStorylet Read(string markdown, int revision, IWriterRoomLetterBindings bindings, bool preview = false)
        {
            if (markdown == null || bindings == null)
                throw new ArgumentNullException(markdown == null ? nameof(markdown) : nameof(bindings));
            var lines = Regex.Replace(markdown, "%%.*?%%", "", RegexOptions.Singleline).TrimStart('\uFEFF').Split('\n');
            if (lines.Length == 0 || lines[0].Trim() != "---")
                throw new FormatException("Expected the tabby-letter front matter.");
            int i = 1;
            var fields = ReadFields(lines, ref i);
            string id = Single(fields, "id");
            string status = Single(fields, "status");
            if (Single(fields, "kind") != "tabby-letter" || !InformationReadings.HasId(id) ||
                !InformationReadings.HasId(Single(fields, "role")) ||
                (!preview && (status != "xong" || markdown.Contains("TODO(author)"))))
                throw new FormatException("Expected status xong and completed letter fields outside preview.");
            if (id == "TODO(author)")
                throw new FormatException("Give preview letters a stable fixture ID.");
            string body = string.Join("\n", Section(lines, i, "Nội dung thư")).Trim();
            if (body.Length == 0)
                throw new FormatException("Missing letter body.");

            var common = new List<LetterCondition>();
            string place = Single(fields, "placeType");
            string mission = Single(fields, "mission");
            if (place != null)
                common.Add(new LetterCondition(Values(fields, "dayEvents").Count == 0
                    ? LetterConditionKind.ClosingPlace : LetterConditionKind.EventPlace, place));
            if (mission != null)
                common.Add(new LetterCondition(LetterConditionKind.Mission, mission));
            AddRange(common, LetterConditionKind.Affinity, Single(fields, "affinity"));
            AddRange(common, LetterConditionKind.Health, Single(fields, "health"));
            var events = Values(fields, "dayEvents");
            for (int index = 0; index < events.Count; index++)
                common.Add(new LetterCondition(index == 0 ? LetterConditionKind.Event : LetterConditionKind.DayEvent, events[index]));
            var additional = new Dictionary<string, List<LetterCondition>>(StringComparer.Ordinal);
            foreach (string expression in Values(fields, "conditions"))
            {
                int separator = expression.IndexOf('|');
                string group = separator > 0 ? expression.Substring(0, separator).Trim() : "";
                string predicate = separator > 0 ? expression.Substring(separator + 1).Trim() : expression;
                if (!additional.TryGetValue(group, out var predicates))
                    additional.Add(group, predicates = new List<LetterCondition>());
                predicates.Add(bindings.Condition(predicate));
            }
            var groups = additional.Count == 0
                ? (common.Count == 0 ? Array.Empty<IEnumerable<LetterCondition>>() : new[] { common.AsEnumerable() })
                : additional.Values.Select(group => common.Concat(group)).ToArray();
            const string snapshot = "snapshot:";
            var media = Values(fields, "imageAttachments").Select((value, index) =>
                    value.StartsWith(snapshot, StringComparison.Ordinal)
                        ? bindings.Media(value.Substring(snapshot.Length), LetterMediaKind.LiveSnapshot, index)
                        : bindings.Media(value, LetterMediaKind.AuthoredImage, index))
                .Concat(Values(fields, "clipAttachments").Select((value, index) => bindings.Media(value, LetterMediaKind.AuthoredClip, index)));
            var claims = Rows(lines, i, "Tin đính kèm trên bản đồ", "Mã tin", 3)
                .Select(row => bindings.Claim(row[0], row[1], row[2]));
            var replies = Rows(lines, i, "Hồi âm của người chơi", "Mã hồi âm", 4)
                .Select(row => bindings.Reply(row[0], row[1], row[2], row[3]));
            return new LetterStorylet(id, revision, bindings.TextKey(id, body), groups, media, claims, replies);
        }

        private static Dictionary<string, List<string>> ReadFields(string[] lines, ref int i)
        {
            var fields = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            List<string> active = null;
            for (; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line == "---")
                {
                    i++;
                    return fields;
                }
                if (line.Length == 0)
                    continue;
                if (line.StartsWith("- ", StringComparison.Ordinal) && active != null)
                {
                    active.Add(Unquote(line.Substring(2)));
                    continue;
                }
                int split = line.IndexOf(':');
                if (split <= 0 || !fields.TryAdd(line.Substring(0, split), active = new List<string>()))
                    throw new FormatException("Invalid or duplicate letter field: " + line);
                string scalar = Unquote(line.Substring(split + 1));
                if (scalar.Length > 0 && scalar != "[]")
                    active.Add(scalar);
            }
            throw new FormatException("Unclosed tabby-letter front matter.");
        }

        private static string Unquote(string value)
        {
            value = value.Trim();
            return value.Length >= 2 && (value[0] == '"' || value[0] == '\'') && value[0] == value[value.Length - 1]
                ? value.Substring(1, value.Length - 2) : value;
        }

        private static IReadOnlyList<string> Values(Dictionary<string, List<string>> fields, string name) =>
            fields.TryGetValue(name, out var values) ? (IReadOnlyList<string>)values : Array.Empty<string>();

        private static string Single(Dictionary<string, List<string>> fields, string name)
        {
            var values = Values(fields, name);
            if (values.Count > 1)
                throw new FormatException("Expected a single value for " + name);
            return values.Count == 1 ? values[0] : null;
        }

        private static void AddRange(List<LetterCondition> conditions, LetterConditionKind kind, string range)
        {
            if (range == null)
                return;
            var values = range.Split('-', '–');
            if (values.Length > 2 || !int.TryParse(values[0], NumberStyles.None, CultureInfo.InvariantCulture, out int start) ||
                !int.TryParse(values[values.Length - 1], NumberStyles.None, CultureInfo.InvariantCulture, out int end))
                throw new FormatException("Expected a number or inclusive range for " + kind);
            conditions.Add(new LetterCondition(kind, start, end));
        }

        private static IEnumerable<string> Section(string[] lines, int start, string title) =>
            lines.Skip(start).SkipWhile(line => line.Trim() != "## " + title).Skip(1)
                .TakeWhile(line => !line.StartsWith("## ", StringComparison.Ordinal));

        private static IEnumerable<string[]> Rows(string[] lines, int start, string title, string header, int columns)
        {
            foreach (string line in Section(lines, start, title))
            {
                string trimmed = line.Trim();
                if (!trimmed.StartsWith("|", StringComparison.Ordinal))
                    continue;
                if (!trimmed.EndsWith("|", StringComparison.Ordinal) || trimmed.Length < 2)
                    throw new FormatException("Invalid letter table row.");
                var cells = Regex.Split(trimmed.Substring(1, trimmed.Length - 2), @"(?<!\\)\|")
                    .Select(cell => cell.Trim().Replace("\\|", "|")).ToArray();
                if (cells.Length != columns)
                    throw new FormatException("Unexpected letter table columns.");
                if (cells[0] != header && !cells.All(cell => cell.All(character => character == '-' || character == ':')))
                    yield return cells;
            }
        }
    }
}
