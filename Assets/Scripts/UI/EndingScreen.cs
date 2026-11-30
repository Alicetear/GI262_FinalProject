using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Both endings share the scene transition and keep their own composition.
public sealed class EndingScreen : MonoBehaviour
{
    private CanvasGroup content;
    private Image blackout;
    private bool leaving;
    private Material sunrise;
    private float sunriseStart;

    public static EndingScreen Show(GameObject panel, bool victory, float fadeIn)
    {
        if (!panel) panel = new GameObject(victory ? "Victory Panel" : "Game Over", typeof(RectTransform));
        panel.transform.SetParent(null, false);
        foreach (Canvas other in FindObjectsByType<Canvas>())
            if (other.gameObject.scene == panel.scene && other.isRootCanvas)
                other.enabled = false;

        foreach (Transform child in panel.transform) child.gameObject.SetActive(false);
        if (panel.TryGetComponent<Image>(out var oldArtwork)) oldArtwork.enabled = false;
        panel.SetActive(true);
        if (!panel.TryGetComponent<Canvas>(out var canvas)) canvas = panel.AddComponent<Canvas>();
        canvas.enabled = true;
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var scaler = panel.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(960, 540);
        scaler.matchWidthOrHeight = 0.5f;
        panel.AddComponent<GraphicRaycaster>();
        var screen = panel.AddComponent<EndingScreen>();
        screen.Build(victory, fadeIn);
        return screen;
    }

    private void Build(bool won, float fadeIn)
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        content = gameObject.AddComponent<CanvasGroup>();
        content.alpha = 0;
        content.interactable = false;
        Button restart = null;
        if (won) BuildSunrise();
        else restart = BuildDefeat();
        blackout = Block("Fade to black", transform, 0, 0, 1, 1, Color.clear);
        blackout.raycastTarget = false;
        StartCoroutine(Reveal(fadeIn, restart));
    }

    private void BuildSunrise()
    {
        var rect = Area("Seventh morning", transform, 0, 0, 1, 1);
        var image = rect.gameObject.AddComponent<RawImage>();
        var template = Resources.Load<Material>("Victory/SeventhMorning");
        var panelImage = GetComponent<Image>();
        var artwork = panelImage ? panelImage.overrideSprite : null;
        image.texture = artwork ? artwork.texture : template.mainTexture;
        image.raycastTarget = false;
        var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectRatio = (float)image.texture.width / image.texture.height;
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        sunrise = new Material(template);
        image.material = sunrise;
        sunriseStart = Time.unscaledTime;
        var title = Label("Victory title", transform, .08f, .10f, .92f, .235f, "VICTORY", 62, new Color32(249,235,207,255));
        title.fontStyle = FontStyles.Bold;
        title.characterSpacing = 9;
        title.alignment = TextAlignmentOptions.Center;
        var caption = Label("Nights survived", transform, .08f, .052f, .92f, .105f, "SEVEN NIGHTS SURVIVED", 15, new Color32(242,198,135,255));
        caption.characterSpacing = 5;
        caption.alignment = TextAlignmentOptions.Center;
    }

    private void Update()
    {
        if (sunrise) sunrise.SetFloat("_Elapsed", Time.unscaledTime - sunriseStart);
    }

    private void OnDestroy()
    {
        if (sunrise) Destroy(sunrise);
    }

    private Button BuildDefeat()
    {
        Color accent = new Color32(214, 112, 92, 255);
        var shade = Block("Field shadow", transform, 0, 0, 1, 1, Color.white);
        var gradient = shade.gameObject.AddComponent<EndingGradient>();
        gradient.left = new Color32(37, 16, 18, 251);
        gradient.right = new Color32(10, 15, 20, 24);
        Block("Top matte", transform, 0, .95f, 1, 1, new Color32(14, 16, 17, 240));
        Block("Bottom matte", transform, 0, 0, 1, .05f, new Color32(14, 16, 17, 240));
        Block("Rule", transform, .072f, .635f, .29f, .639f, accent);
        int night = GameManager.Instance.CurrentNight;
        Label("Night", transform, .072f, .65f, .52f, .72f, $"OUTPOST 7   /   NIGHT {night:00}", 16, accent);
        Label("Result", transform, .068f, .465f, .56f, .625f, "GAME OVER", 68, new Color32(247, 237, 216, 255));
        Label("Outcome", transform, .073f, .37f, .54f, .46f,
            "The barricade has fallen.", 20, new Color32(225, 219, 206, 255));

        var restart = ActionButton("Restart", "RESTART", .072f, .247f, new Color32(108, 50, 42, 255), SceneManager.GetActiveScene().name);
        ActionButton("Main Menu", "MAIN MENU", .26f, .435f, new Color32(52, 52, 50, 255), "MainMenu");
        return restart;
    }

    private IEnumerator Reveal(float duration, Button restart)
    {
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            content.alpha = Mathf.SmoothStep(0, 1, t / duration);
            yield return null;
        }
        content.alpha = 1;
        content.interactable = true;
        if (restart) restart.Select();
    }

    public IEnumerator FadeOut(float duration)
    {
        for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
        {
            blackout.color = Color.Lerp(Color.clear, Color.black, t / duration);
            yield return null;
        }
        blackout.color = Color.black;
    }

    private Button ActionButton(string name, string caption, float left, float right, Color color, string scene)
    {
        var face = Block(name, transform, left, .205f, right, .305f, color);
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;
        Label("Caption", face.transform, .05f, .1f, .95f, .9f, caption, 18, Color.white).alignment = TextAlignmentOptions.Center;
        button.onClick.AddListener(() => {
            if (leaving) return;
            leaving = true;
            NightAudio.PlayMenuClick();
            content.interactable = false;
            RunCheckpoint.ResumeRequested = false;
            Time.timeScale = 1;
            SceneManager.LoadScene(scene);
        });
        return button;
    }

    private static RectTransform Area(string name, Transform parent, float x, float y, float right, float top)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(right, top);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static Image Block(string name, Transform parent, float x, float y, float right, float top, Color color)
    {
        var image = Area(name, parent, x, y, right, top).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TextMeshProUGUI Label(string name, Transform parent, float x, float y, float right, float top, string value, int size, Color color)
    {
        var label = Area(name, parent, x, y, right, top).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = value;
        label.enableAutoSizing = true;
        label.fontSizeMax = size;
        label.fontSizeMin = 10;
        label.fontStyle = name == "Result" ? FontStyles.Bold : FontStyles.Normal;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }
}

internal sealed class EndingGradient : BaseMeshEffect
{
    internal Color32 left, right;
    public override void ModifyMesh(VertexHelper mesh)
    {
        var vertex = new UIVertex();
        for (int i = 0; i < mesh.currentVertCount; i++)
        {
            mesh.PopulateUIVertex(ref vertex, i);
            vertex.color = vertex.position.x < graphic.rectTransform.rect.center.x ? left : right;
            mesh.SetUIVertex(vertex, i);
        }
    }
}
