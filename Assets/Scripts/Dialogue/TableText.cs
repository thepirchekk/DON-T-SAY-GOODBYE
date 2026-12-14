using System;
using System.Text;
using UnityEngine;

public static class TableText
{
    // TextMesh uses one tenth of a world unit per font pixel at characterSize 1.
    private const float FontPixelScale = 0.1f;
    public static readonly Color32 HeadingColor = new(226, 156, 174, 255);
    private static readonly string HeadingTag = $"<color=#{ColorUtility.ToHtmlStringRGB(HeadingColor)}>";

    public static void SetCardLabel(TextMesh label, string text, float characterSize = 0.0065f)
    {
        BoxCollider face = label.transform.parent.GetComponentInChildren<BoxCollider>(true);
        Vector3 size = face == null ? new Vector3(0.15f, 0.06f, 0f)
            : Vector3.Scale(face.size, face.transform.localScale);
        Fit(label, text, size.x - 0.027f, size.y - 0.013f, characterSize);
    }

    public static void SetStatus(TextMesh label, string text, float multiplier = 1f)
    {
        label.alignment = TextAlignment.Center;
        Fit(label, text, 0.61f, 0.183f, 0.0056f * multiplier);
    }

    public static void SetReading(TextMesh label, string text, float multiplier)
    {
        label.alignment = TextAlignment.Left;
        label.richText = true;
        Fit(label, text, 0.61f, 0.183f, 0.0055f * multiplier, highlightHeading: true);
    }

    public static void Fit(TextMesh label, string text, float width, float height, float characterSize,
        bool highlightHeading = false)
    {
        if (string.IsNullOrEmpty(text))
        {
            label.text = "";
            return;
        }

        Font font = label.font;
        font.RequestCharactersInTexture(text + " ", label.fontSize, label.fontStyle);
        Renderer renderer = label.GetComponent<Renderer>();
        SetWrapped(label, text, width, characterSize, highlightHeading);
        Vector3 bounds = renderer.localBounds.size;
        if (bounds.x <= width && bounds.y <= height)
            return;

        // Reflow at each size. Keeping line breaks from the largest font can
        // squeeze a short caption into several unnecessarily small lines.
        float low = characterSize * Mathf.Min(width / Mathf.Max(width, bounds.x), height / Mathf.Max(height, bounds.y));
        float high = characterSize;
        for (int step = 0; step < 6; step++)
        {
            float candidate = (low + high) * 0.5f;
            SetWrapped(label, text, width, candidate, highlightHeading);
            bounds = renderer.localBounds.size;
            if (bounds.x <= width && bounds.y <= height)
                low = candidate;
            else
                high = candidate;
        }
        SetWrapped(label, text, width, low, highlightHeading);
    }

    private static void SetWrapped(TextMesh label, string text, float width, float characterSize, bool highlightHeading)
    {
        label.characterSize = characterSize;
        label.text = Wrap(label, text, width / (characterSize * FontPixelScale), highlightHeading);
    }

    public static void PositionPanel(Transform panel, Transform head, float distance, float verticalOffset = 0f)
    {
        Vector3 horizontal = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (horizontal.sqrMagnitude < 0.001f)
            horizontal = Vector3.forward;
        float pitch = Mathf.Clamp(Vector3.SignedAngle(horizontal, head.forward, head.right), -15f, 22f);
        Quaternion rotation = Quaternion.LookRotation(horizontal, Vector3.up) * Quaternion.Euler(pitch, 0f, 0f);
        panel.SetPositionAndRotation(head.position + rotation * new Vector3(0f, verticalOffset, distance), rotation);
    }

    private static string Wrap(TextMesh label, string text, float width, bool highlightHeading)
    {
        Font font = label.font;
        int fontSize = label.fontSize;
        FontStyle style = label.fontStyle;
        float space = font.GetCharacterInfo(' ', out var spaceInfo, fontSize, style) ? spaceInfo.advance : fontSize * 0.3f;

        var result = new StringBuilder(text.Length + 16);
        string[] paragraphs = text.Replace("\r", "").Split('\n');
        for (int i = 0; i < paragraphs.Length; i++)
        {
            if (i > 0)
                result.Append('\n');
            bool isHeading = highlightHeading && i == 0;
            if (isHeading)
                result.Append(HeadingTag);
            float usedWidth = 0;
            foreach (string word in paragraphs[i].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                float wordWidth = 0;
                foreach (char character in word)
                    wordWidth += font.GetCharacterInfo(character, out var glyph, fontSize, style) ? glyph.advance : fontSize * 0.55f;

                if (usedWidth > 0 && usedWidth + space + wordWidth > width)
                {
                    result.Append('\n');
                    usedWidth = 0;
                }

                if (usedWidth > 0)
                {
                    result.Append(' ');
                    usedWidth += space;
                }

                result.Append(word);
                usedWidth += wordWidth;
            }
            if (isHeading)
                result.Append("</color>");
        }

        return result.ToString();
    }
}
