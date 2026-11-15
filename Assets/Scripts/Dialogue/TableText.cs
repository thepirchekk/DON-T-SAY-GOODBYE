using System;
using System.Text;

public static class TableText
{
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
