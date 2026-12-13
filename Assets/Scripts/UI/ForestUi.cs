using UnityEngine;

/// <summary>Shared colors and simple pixel shapes for Project Gravity's interface.</summary>
internal static class ForestUi
{
    public static readonly Color Ink = new Color32(22, 30, 28, 255);
    public static readonly Color Paper = new Color32(238, 224, 190, 255);
    public static readonly Color SoftPaper = new Color32(174, 181, 146, 255);
    public static readonly Color Moss = new Color32(160, 176, 115, 255);
    public static readonly Color Copper = new Color32(232, 158, 107, 255);
    public static readonly Color Rule = new Color32(116, 123, 96, 255);
    public static readonly Color Shadow = new Color32(10, 15, 14, 255);

    public static Color Fade(Color color, float opacity)
    {
        color.a *= opacity;
        return color;
    }

    public static void Fill(Rect rect, Color color)
    {
        if (rect.width <= 0f || rect.height <= 0f || color.a <= 0f) return;

        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    public static void DrawSheet(Rect rect, float alpha)
    {
        Fill(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), Fade(Shadow, alpha * 0.6f));
        Fill(rect, Fade(Ink, alpha * 0.96f));
        Fill(new Rect(rect.x, rect.y, rect.width, 1f), Fade(Rule, alpha * 0.8f));
    }

    public static void DrawMenuRow(Rect rect, float hover, float alpha, bool primary)
    {
        Fill(rect, Fade(Moss, alpha * (primary ? 0.09f + 0.11f * hover : 0.14f * hover)));
        Fill(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), Fade(Rule, alpha * (0.38f + 0.32f * hover)));
        if (primary || hover > 0.01f)
        {
            float width = Mathf.Lerp(6f, 13f, hover);
            Fill(new Rect(rect.x + 11f, rect.center.y - 1f, width, 2f), Fade(Moss, alpha * (primary ? 1f : hover)));
        }
    }

    public static void DrawSprite(Sprite sprite, Rect rect, float alpha)
    {
        if (sprite == null) return;

        Texture2D texture = sprite.texture;
        Rect source = sprite.rect;
        Rect uv = new Rect(source.x / texture.width, source.y / texture.height,
            source.width / texture.width, source.height / texture.height);
        Color previous = GUI.color;
        GUI.color = Fade(Color.white, alpha);
        GUI.DrawTextureWithTexCoords(rect, texture, uv, true);
        GUI.color = previous;
    }
}
