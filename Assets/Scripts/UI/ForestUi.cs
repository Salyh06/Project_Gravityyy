using UnityEngine;

/// <summary>Qiuro artwork and the shared interface palette.</summary>
internal static class ForestUi
{
    public static readonly Color Ink = new Color32(24, 34, 53, 255);
    public static readonly Color Paper = new Color32(255, 238, 217, 255);
    public static readonly Color SoftPaper = new Color32(198, 212, 233, 255);
    public static readonly Color Mist = new Color32(157, 190, 227, 255);
    public static readonly Color Copper = new Color32(247, 174, 138, 255);
    public static readonly Color Rule = new Color32(103, 122, 156, 255);
    public static readonly Color Shadow = new Color32(13, 20, 35, 255);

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

    public static void DrawSheet(Texture2D artwork, Rect rect, float alpha)
    {
        Fill(new Rect(rect.x + 4f, rect.y + 5f, rect.width, rect.height), Fade(Shadow, alpha * 0.52f));
        if (artwork == null)
        {
            Fill(rect, Fade(Ink, alpha * 0.95f));
            return;
        }

        // The atlas has a 64-pixel vine frame on the left.
        const float sourceCap = 18f;
        float cap = Mathf.Min(33f, Mathf.Min(rect.width, rect.height) * 0.33f);
        Fill(new Rect(rect.x + 8f, rect.y + 8f, rect.width - 16f, rect.height - 16f), Fade(Ink, alpha * 0.97f));
        Color previous = GUI.color;
        GUI.color = Fade(Color.white, alpha);

        for (int row = 0; row < 3; row++)
        {
            float height = row == 1 ? rect.height - 2f * cap : cap;
            float y = row == 0 ? rect.y : row == 1 ? rect.y + cap : rect.yMax - cap;
            float sourceY = row == 0 ? 64f - sourceCap : row == 1 ? sourceCap : 0f;
            float sourceHeight = row == 1 ? 64f - 2f * sourceCap : sourceCap;
            DrawHorizontalSlices(artwork, new Rect(rect.x, y, rect.width, height),
                new Rect(0f, sourceY, 64f, sourceHeight), sourceCap, cap);
        }

        GUI.color = previous;
    }

    public static void DrawWoodlandButton(Texture2D artwork, Rect face, float hover, float alpha,
        bool pressed, bool primary)
    {
        if (artwork == null)
        {
            Fill(face, Fade(Ink, alpha * (primary ? 0.92f : 0.7f)));
            Fill(new Rect(face.x, face.yMax - 1f, face.width, 1f), Fade(Rule, alpha));
            return;
        }

        const float crestStart = 23f;
        const float crestEnd = 40f;
        const float sourceWidth = 64f;
        const float sourceHeight = 32f;
        float pixel = Mathf.Min((face.height + 12f) / sourceHeight, face.width / sourceWidth);
        float height = sourceHeight * pixel;
        Rect plate = new Rect(face.x, face.center.y - height * 0.66f, face.width, height);
        float row = pressed ? 0f : hover > 0.25f ? 32f : 64f;
        Color previous = GUI.color;
        Color rest = primary ? Color.white : new Color(0.90f, 0.90f, 0.94f);
        GUI.color = Fade(Color.Lerp(rest, Color.white, hover), alpha);

        // Draw both ends and the crown at the same scale as the atlas. Only the wood spans the gaps.
        float leftEnd = plate.x + crestStart * pixel;
        float rightStart = plate.xMax - (sourceWidth - crestEnd) * pixel;
        float crestX = plate.center.x + (crestStart - sourceWidth * 0.5f) * pixel;
        float crestWidth = (crestEnd - crestStart) * pixel;
        float woodY = plate.y + 11f * pixel;
        float woodHeight = 17f * pixel;
        Rect wood = new Rect(43f, row + 4f, 1f, 17f);
        if (crestX > leftEnd)
            DrawRegion(artwork, new Rect(leftEnd, woodY, crestX - leftEnd, woodHeight), wood);
        if (rightStart > crestX + crestWidth)
            DrawRegion(artwork, new Rect(crestX + crestWidth, woodY, rightStart - crestX - crestWidth, woodHeight), wood);
        DrawRegion(artwork, new Rect(plate.x, plate.y, leftEnd - plate.x, height),
            new Rect(0f, row, crestStart, sourceHeight));
        DrawRegion(artwork, new Rect(crestX, plate.y, crestWidth, height),
            new Rect(crestStart, row, crestEnd - crestStart, sourceHeight));
        DrawRegion(artwork, new Rect(rightStart, plate.y, plate.xMax - rightStart, height),
            new Rect(crestEnd, row, sourceWidth - crestEnd, sourceHeight));
        GUI.color = previous;
    }

    public static void DrawFocusGauge(Texture2D artwork, Rect rect, float fraction, Color fill)
    {
        float inset = 5f;
        float top = 3f;
        float bottom = 4f;
        if (artwork != null)
        {
            Color previous = GUI.color;
            GUI.color = Color.white;
            DrawHorizontalSlices(artwork, rect, new Rect(0f, 0f, 64f, 16f), 12f, 13f);
            GUI.color = previous;
            inset = 6f;
        }
        else
        {
            Fill(rect, Rule);
        }

        var interior = new Rect(rect.x + inset, rect.y + top, rect.width - 2f * inset, rect.height - top - bottom);
        Fill(interior, Shadow);
        Fill(new Rect(interior.x, interior.y, interior.width * Mathf.Clamp01(fraction), interior.height), fill);
    }

    public static void DrawSprite(Sprite sprite, Rect rect, float alpha)
    {
        if (sprite == null) return;

        Color previous = GUI.color;
        GUI.color = Fade(Color.white, alpha);
        DrawRegion(sprite.texture, rect, sprite.rect);
        GUI.color = previous;
    }

    private static void DrawHorizontalSlices(Texture2D artwork, Rect destination, Rect source, float sourceCap, float cap)
    {
        DrawRegion(artwork, new Rect(destination.x, destination.y, cap, destination.height),
            new Rect(source.x, source.y, sourceCap, source.height));
        DrawRegion(artwork, new Rect(destination.x + cap, destination.y, destination.width - 2f * cap, destination.height),
            new Rect(source.x + sourceCap, source.y, source.width - 2f * sourceCap, source.height));
        DrawRegion(artwork, new Rect(destination.xMax - cap, destination.y, cap, destination.height),
            new Rect(source.xMax - sourceCap, source.y, sourceCap, source.height));
    }

    private static void DrawRegion(Texture2D artwork, Rect destination, Rect source)
    {
        Rect uv = new Rect(source.x / artwork.width, source.y / artwork.height,
            source.width / artwork.width, source.height / artwork.height);
        GUI.DrawTextureWithTexCoords(destination, artwork, uv);
    }
}
