using UnityEngine;

/// <summary>Deforms the player's sprite and draws dust at solid surface contacts.</summary>
internal sealed class PlayerSurfaceFeedback
{
    private const float ImpactThreshold = 8f;
    private const float ImpactDuration = 0.125f;
    private const float DustDuration = 0.19f;
    private static readonly float[] DustSpread = { -0.81f, -0.38f, 0.32f, 0.73f };

    private readonly SpriteRenderer source;
    private readonly Transform axis;
    private readonly Transform squash;
    private readonly SpriteRenderer[] dust = new SpriteRenderer[DustSpread.Length];
    private GameObject dustRoot;
    private Sprite dustSprite;
    private Vector2 flightAxis;
    private float flightStretch;
    private Vector2 impactNormal;
    private float impactAge = ImpactDuration;
    private float impactStrength;
    private Vector3 dustOrigin;

    public SpriteRenderer Renderer { get; }

    public PlayerSurfaceFeedback(SpriteRenderer source)
    {
        this.source = source;
        axis = new GameObject("Deformation Axis").transform;
        axis.SetParent(source.transform, false);
        squash = new GameObject("Sprite Deformation").transform;
        squash.SetParent(axis, false);

        Renderer = new GameObject("Player Visual").AddComponent<SpriteRenderer>();
        Renderer.gameObject.layer = source.gameObject.layer;
        Renderer.transform.SetParent(squash, false);
        Renderer.sprite = source.sprite;
        Renderer.color = source.color;
        Renderer.flipX = source.flipX;
        Renderer.flipY = source.flipY;
        Renderer.drawMode = source.drawMode;
        Renderer.tileMode = source.tileMode;
        Renderer.size = source.size;
        Renderer.sharedMaterials = source.sharedMaterials;
        Renderer.maskInteraction = source.maskInteraction;
        Renderer.sortingLayerID = source.sortingLayerID;
        Renderer.sortingOrder = source.sortingOrder;
        Renderer.spriteSortPoint = source.spriteSortPoint;
        Renderer.renderingLayerMask = source.renderingLayerMask;
        if (source.HasPropertyBlock())
        {
            var properties = new MaterialPropertyBlock();
            source.GetPropertyBlock(properties);
            Renderer.SetPropertyBlock(properties);
        }
        Renderer.enabled = source.enabled;
        source.enabled = false;
    }

    public void Update(Vector2 velocity, Vector2 down, bool grounded, float maxFallSpeed, float deltaTime)
    {
        if (impactAge < ImpactDuration)
        {
            float compression = impactStrength * (1f - Mathf.SmoothStep(0f, 1f, impactAge / ImpactDuration));
            SetPose(impactNormal, 1f - compression, 1f + compression * 0.58f);
        }
        else
        {
            float speed = Vector2.Dot(velocity, down);
            float target = grounded ? 0f : 0.13f * Mathf.InverseLerp(maxFallSpeed * 0.43f, maxFallSpeed * 0.95f, speed);
            float blend = 1f - Mathf.Exp(-20f * deltaTime);
            if (target > 0f)
            {
                Vector2 direction = velocity.normalized;
                if (Vector2.Dot(direction, flightAxis) < 0f) direction = -direction;
                flightAxis = Vector2.Lerp(flightAxis, direction, blend).normalized;
            }

            flightStretch = Mathf.Lerp(flightStretch, target, blend);
            if (flightStretch < 0.001f)
                squash.localScale = Vector3.one;
            else
                SetPose(flightAxis, 1f + flightStretch, 1f - flightStretch * 0.60f);
        }

        if (dustRoot != null && dustRoot.activeSelf) DrawDust();
        impactAge += deltaTime;
    }

    public void Impact(Collision2D collision, Vector2 incomingVelocity)
    {
        if (impactAge < ImpactDuration) return;

        float speed = ImpactThreshold;
        ContactPoint2D surface = default;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint2D contact = collision.GetContact(i);
            float approach = -Vector2.Dot(incomingVelocity, contact.normal);
            float relativeSpeed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, contact.normal));
            float candidate = Mathf.Max(approach, relativeSpeed);
            if (candidate <= speed) continue;

            speed = candidate;
            surface = contact;
        }
        if (speed <= ImpactThreshold) return;

        impactNormal = surface.normal;
        impactStrength = Mathf.Lerp(0.075f, 0.15f, Mathf.InverseLerp(ImpactThreshold, 34f, speed));
        impactAge = 0f;
        flightStretch = 0f;
        SetPose(impactNormal, 1f - impactStrength, 1f + impactStrength * 0.58f);
        ShowDust(surface.point);
    }

    public void Reset()
    {
        squash.localScale = Vector3.one;
        flightStretch = 0f;
        flightAxis = Vector2.zero;
        impactAge = DustDuration;
        if (dustRoot != null) dustRoot.SetActive(false);
    }

    public void Dispose()
    {
        if (source != null && Renderer != null) source.enabled = Renderer.enabled;
        if (axis != null) Object.Destroy(axis.gameObject);
        if (dustRoot != null) Object.Destroy(dustRoot);
        if (dustSprite != null) Object.Destroy(dustSprite);
    }

    private void SetPose(Vector2 worldDirection, float along, float across)
    {
        Vector2 localDirection = source.transform.InverseTransformDirection(worldDirection);
        float angle = Mathf.Atan2(localDirection.y, localDirection.x) * Mathf.Rad2Deg;
        // Rotating back after the scale keeps the sprite's existing tumble orientation.
        axis.localRotation = Quaternion.Euler(0f, 0f, angle);
        squash.localScale = new Vector3(along, across, 1f);
        Renderer.transform.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    private void ShowDust(Vector2 contact)
    {
        if (dustRoot == null)
        {
            dustRoot = new GameObject("Surface Dust");
            dustRoot.transform.SetParent(source.transform, true);
            dustSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0f, 0f, 1f, 1f), new Vector2(.5f, .5f), 1f);
            for (int i = 0; i < dust.Length; i++)
            {
                var pixel = new GameObject("Dust Pixel").AddComponent<SpriteRenderer>();
                pixel.transform.SetParent(dustRoot.transform, false);
                pixel.sprite = dustSprite;
                pixel.sortingLayerID = Renderer.sortingLayerID;
                pixel.sortingOrder = Renderer.sortingOrder - 1;
                dust[i] = pixel;
            }
        }

        dustOrigin = new Vector3(contact.x, contact.y, source.transform.position.z) + (Vector3)impactNormal * 0.10f;
        dustRoot.SetActive(true);
        DrawDust();
    }

    private void DrawDust()
    {
        if (impactAge >= DustDuration)
        {
            dustRoot.SetActive(false);
            return;
        }

        float t = impactAge / DustDuration;
        float travel = 1f - (1f - t) * (1f - t);
        var tangent = new Vector2(-impactNormal.y, impactNormal.x);
        for (int i = 0; i < dust.Length; i++)
        {
            Vector2 drift = tangent * (DustSpread[i] * (0.18f + travel))
                + impactNormal * ((0.26f + (i % 3) * 0.09f) * travel - 0.12f * t * t);
            SpriteRenderer pixel = dust[i];
            pixel.transform.SetPositionAndRotation(dustOrigin + (Vector3)drift, Quaternion.identity);
            float size = (i % 2 == 0 ? 0.18f : 0.23f) * Mathf.Lerp(1f, 0.55f, t);
            pixel.transform.localScale = new Vector3(size, size, 1f);
            Color color = i % 2 == 0 ? new Color32(194, 165, 120, 255) : new Color32(157, 146, 116, 255);
            color.a = 0.85f * (1f - Mathf.SmoothStep(0f, 1f, t));
            pixel.color = color;
        }
    }
}
