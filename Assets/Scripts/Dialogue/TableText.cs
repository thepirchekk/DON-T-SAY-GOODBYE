using System;
using System.Text;
using UnityEngine;

public static class TableText
{
    public static void SetCardLabel(TextMesh label, string text)
    {
        string wrapped = Wrap(text, text.Length > 32 ? 21 : 14);
        string[] lines = wrapped.Split('\n');
        int longest = 1;
        foreach (string line in lines)
            longest = Mathf.Max(longest, line.Length);

        label.characterSize = Mathf.Min(0.022f, Mathf.Min(0.052f / lines.Length, 0.132f / (longest * 0.62f)));
        label.text = wrapped;
    }

    public static string Wrap(string prose, int width)
    {
        var result = new StringBuilder();
        foreach (string paragraph in prose.Split('\n'))
        {
            if (result.Length > 0)
                result.Append('\n');
            int columns = 0;
            foreach (string word in paragraph.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (columns > 0)
                {
                    if (columns + 1 + word.Length > width)
                    {
                        result.Append('\n');
                        columns = 0;
                    }
                    else
                    {
                        result.Append(' ');
                        columns++;
                    }
                }
                result.Append(word);
                columns += word.Length;
            }
        }
        return result.ToString();
    }
}
