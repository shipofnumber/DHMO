namespace DHMO.Modules;

public class RuleDataEntry(string name, DataSaver saver, LobbyRule[] defaultValue, string? defaultSource = null, bool shouldWrite = true) : DataEntry<LobbyRule[]>(name, saver, defaultValue, defaultSource, shouldWrite)
{
    public override LobbyRule[] Parse(string str)
    {
        if (str == "Empty") return [];

        var strings = str.Split('|');
        LobbyRule[] result = new LobbyRule[strings.Length];
        for (int i = 0; i < result.Length; i++)
        {
            var rule = strings[i].Split(',');

            string title = CompactEncoder.DecodeString(rule[0]);
            string content = CompactEncoder.DecodeString(rule[1]);

            result[i] = new(title, content);
        }

        return result;
    }

    protected override bool Equals(LobbyRule[] val1, LobbyRule[] val2)
    {
        if (ReferenceEquals(val1, val2)) return true;

        if (val1 == null || val2 == null) return false;
        if (val1.Length != val2.Length) return false;

        for (int i = 0; i < val1.Length; i++)
        {
            var r1 = val1[i];
            var r2 = val2[i];
            if (r1.Title != r2.Title || r1.Content != r2.Content)
            {
                return false;
            }
        }
        return true;
    }


    protected override string Serialize(LobbyRule[] value)
    {
        if (value.Length == 0) return "Empty";
        StringBuilder builder = new();
        foreach (var rule in value)
        {
            string encodeTitle = CompactEncoder.EncodeString(rule.Title);
            string encodeContent = CompactEncoder.EncodeString(rule.Content);

            if (builder.Length > 0) builder.Append('|');
            builder.Append(encodeTitle + ',' + encodeContent);
        }
        return builder.ToString();
    }
}