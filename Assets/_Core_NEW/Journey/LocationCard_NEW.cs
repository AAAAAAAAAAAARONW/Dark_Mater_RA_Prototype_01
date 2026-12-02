using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A place's title, as a documentary or a film puts one up when the scene arrives somewhere
/// (2 Dec, for Las Campanas): low on the left, a green bar draws up (no line across: it read as a stray mark); a small tag ("LOCATION");
/// the name types on in the HUD's terminal letters; the place under it; then the coordinates,
/// their digits scrambling until each settles. Holds, then goes the way it came.
///
/// Made whole at run time on the HUD's own canvas (the spectrum's), so on the wall it is the
/// wall's like the rest of the HUD; its letters are the HUD's own, found on the texts already
/// there (the terminal face for the name and numbers, the plain one for the place). Show() puts
/// one up; Hide() takes it down early. Nothing to wire.
/// </summary>
public class LocationCard_NEW : MonoBehaviour
{
    public struct Lines { public string tag, title, place, data; }

    static readonly Color Green = new Color(0.2f, 0.95f, 0.62f, 1f);
    static readonly Color Dim = new Color(0.2f, 0.95f, 0.62f, 0.6f);
    static readonly Color White = new Color(1f, 1f, 1f, 0.9f);
    const string Scramble = "0123456789#%&*+=<>/";

    Lines _lines;
    float _clock, _hold, _out = -1f, _size = 1f;
    RectTransform _root;
    Image _bar;
    TextMeshProUGUI _tag, _title, _place, _data;
    CanvasGroup _group;
    readonly System.Random _rng = new System.Random(2380);

    /// <summary>Puts the card up for hold seconds (after it has drawn in). Null if there is no HUD canvas.</summary>
    public static LocationCard_NEW Show(Lines lines, float hold, int layer, float size = 1f)
    {
        Canvas canvas = null;
        var hud = FindObjectOfType<SpectrumHUD_NEW>();
        if (hud != null) canvas = hud.GetComponentInParent<Canvas>();
        if (canvas == null) canvas = FindObjectOfType<Canvas>();
        if (canvas == null) { Debug.LogWarning("[LocationCard_NEW] No canvas to put the place's title on."); return null; }
        canvas = canvas.rootCanvas;

        var go = new GameObject("Location card", typeof(RectTransform), typeof(CanvasGroup));
        go.layer = canvas.gameObject.layer;
        var card = go.AddComponent<LocationCard_NEW>();
        card._lines = lines;
        card._hold = hold;
        card._size = Mathf.Max(0.1f, size);
        card.Build(canvas.transform as RectTransform);
        return card;
    }

    /// <summary>Takes it down now, the way it came.</summary>
    public void Hide()
    {
        if (_out < 0f) _out = _clock;
    }

    void Build(RectTransform canvas)
    {
        _root = (RectTransform)transform;
        _root.SetParent(canvas, false);
        _root.anchorMin = _root.anchorMax = new Vector2(0.05f, 0.14f);
        _root.pivot = new Vector2(0f, 0f);
        _root.anchoredPosition = Vector2.zero;
        _root.SetAsLastSibling();
        _group = GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;

        float h = canvas.rect.height * _size;
        TMP_FontAsset terminal = FindFont("PCap"), plain = FindFont("Gontserrat");

        _bar = NewImage("Bar", Green);
        _bar.rectTransform.pivot = new Vector2(0f, 0f);
        _bar.rectTransform.anchoredPosition = Vector2.zero;
        _bar.rectTransform.sizeDelta = new Vector2(0.004f * h, 0f);

        float x = 0.018f * h;
        _tag = NewText("Tag", terminal, 0.017f * h, Dim, new Vector2(x, 0.165f * h));
        _title = NewText("Title", terminal, 0.05f * h, Green, new Vector2(x, 0.1f * h));
        _place = NewText("Place", plain, 0.024f * h, White, new Vector2(x, 0.06f * h));
        _data = NewText("Data", terminal, 0.019f * h, Dim, new Vector2(x, 0.022f * h));
        _group.alpha = 1f;
        Refresh();
    }

    void Update()
    {
        _clock += Time.deltaTime;
        Refresh();
        if (_out >= 0f && _clock - _out > 0.9f) Destroy(gameObject);
        else if (_out < 0f && _clock > 3.2f + _hold) Hide();
    }

    void Refresh()
    {
        float h = ((RectTransform)_root.parent).rect.height * _size;
        float t = _clock;

        // In: the bar draws up, the tag, the name typing, the place, the numbers.
        float bar = Smooth(0f, 0.45f, t);
        _bar.rectTransform.sizeDelta = new Vector2(0.004f * h, (string.IsNullOrEmpty(_lines.tag) ? 0.155f : 0.19f) * h * bar);
        _tag.text = Typed(_lines.tag, Smooth(0.45f, 0.9f, t));
        _title.text = Typed(_lines.title, Smooth(0.7f, 1.9f, t), true);
        _place.alpha = Smooth(1.6f, 2.3f, t) * White.a;
        _place.text = _lines.place;
        _data.text = Decoding(_lines.data, Smooth(2.0f, 3.2f, t));

        // Out: everything fades together, the bar last, shrinking back down.
        if (_out >= 0f)
        {
            float o = Smooth(0f, 0.6f, t - _out);
            _group.alpha = 1f - Smooth(0.3f, 0.9f, t - _out);
            _tag.alpha = _title.alpha = _data.alpha = 1f - o;
            _place.alpha = (1f - o) * White.a;
        }
    }

    /// <summary>The first share of text, with a block cursor while it types.</summary>
    static string Typed(string s, float share, bool cursor = false)
    {
        if (string.IsNullOrEmpty(s)) return "";
        int n = Mathf.Clamp(Mathf.FloorToInt(s.Length * share + 0.001f), 0, s.Length);
        string shown = s.Substring(0, n);
        return cursor && share > 0f && share < 1f ? shown + "█" : shown;
    }

    /// <summary>Digits not yet settled shown as a random sign each frame; letters, spaces and signs as they are.</summary>
    string Decoding(string s, float share)
    {
        if (string.IsNullOrEmpty(s) || share <= 0f) return "";
        var b = new StringBuilder(s.Length);
        int settled = Mathf.FloorToInt(s.Length * share);
        for (int i = 0; i < s.Length; i++)
        {
            char c = s[i];
            bool digit = char.IsDigit(c);
            if (i < settled || !digit) b.Append(i < settled || share >= 1f || !char.IsLetter(c) ? c : ' ');
            else b.Append(Scramble[_rng.Next(Scramble.Length)]);
        }
        return b.ToString();
    }

    static float Smooth(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - from) / Mathf.Max(1e-3f, to - from)));

    Image NewImage(string name, Color colour)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.gameObject.layer = gameObject.layer;
        img.rectTransform.SetParent(_root, false);
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = Vector2.zero;
        img.color = colour;
        img.raycastTarget = false;
        return img;
    }

    TextMeshProUGUI NewText(string name, TMP_FontAsset font, float size, Color colour, Vector2 at)
    {
        var tmp = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        tmp.gameObject.layer = gameObject.layer;
        RectTransform rt = tmp.rectTransform;
        rt.SetParent(_root, false);
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = at;
        rt.sizeDelta = new Vector2(size * 40f, size * 1.4f);
        if (font != null) tmp.font = font;
        tmp.fontSize = size;
        tmp.color = colour;
        tmp.alignment = TextAlignmentOptions.BottomLeft;
        tmp.enableWordWrapping = false;
        tmp.characterSpacing = 4f;
        tmp.raycastTarget = false;
        tmp.text = "";
        return tmp;
    }

    /// <summary>A font already in use in the scene whose name has this in it; else null (TMP's default).</summary>
    static TMP_FontAsset FindFont(string part)
    {
        var seen = new HashSet<TMP_FontAsset>();
        foreach (TMP_Text t in Resources.FindObjectsOfTypeAll<TMP_Text>())
            if (t.font != null && seen.Add(t.font) && t.font.name.Contains(part)) return t.font;
        return null;
    }
}
