using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Soft hover motion and colors for the main menu buttons.</summary>
public sealed class MenuHoverButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler
{
    private static readonly Color RestColor = new Color(.055f, .14f, .24f, .94f);
    private static readonly Color HoverColor = new Color(.10f, .25f, .33f, .98f);
    private static readonly Color RestText = new Color(.96f, .95f, .87f);
    private static readonly Color HoverText = new Color(1f, .88f, .67f);
    private Image surface;
    private Image border;
    private Text caption;
    private bool highlighted;

    public void Setup(Image buttonSurface, Image buttonBorder, Text buttonCaption)
    {
        surface = buttonSurface;
        border = buttonBorder;
        caption = buttonCaption;
    }

    private void Update()
    {
        if (!surface || !border || !caption) return;
        float t = 1f - Mathf.Exp(-8f * Time.unscaledDeltaTime);
        border.transform.localScale = Vector3.Lerp(border.transform.localScale,
            highlighted ? Vector3.one * 1.045f : Vector3.one, t);
        surface.color = Color.Lerp(surface.color, highlighted ? HoverColor : RestColor, t);
        border.color = Color.Lerp(border.color,
            highlighted ? new Color(.89f, .74f, .47f, .92f) : new Color(.47f, .74f, .77f, .55f), t);
        caption.color = Color.Lerp(caption.color, highlighted ? HoverText : RestText, t);
    }

    public void OnPointerEnter(PointerEventData eventData) => highlighted = true;
    public void OnPointerExit(PointerEventData eventData) => highlighted = false;
    public void OnSelect(BaseEventData eventData) => highlighted = true;
    public void OnDeselect(BaseEventData eventData) => highlighted = false;
}
