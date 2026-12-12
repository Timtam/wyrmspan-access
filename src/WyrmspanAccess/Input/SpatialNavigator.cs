using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WyrmspanAccess.Input;

/// <summary>
/// Repairs the game's gamepad navigation. Some screens cannot be left with the stick (the setup
/// screen wraps around its card rows and never reaches the resources), so after an arrow press the
/// mod checks the result: if the selection did not move, or moved against the pressed direction,
/// it selects the nearest control in that direction on the same panel itself.
/// </summary>
internal static class SpatialNavigator
{
    private const int CheckAfterFrames = 4;

    private static Vector2 _direction;
    private static int _pressFrame = -1;
    private static GameObject _before;
    private static Vector2 _beforePosition;

    /// <summary>An arrow press is still being checked; the focus announcement waits for the result.</summary>
    public static bool Pending => _pressFrame >= 0;

    /// <summary>Called by the keyboard bridge when an arrow key went to the game.</summary>
    public static void ArrowPressed(Vector2 direction)
    {
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy)
        {
            _pressFrame = -1;
            SelectSomething();
            return;
        }

        _direction = direction;
        _pressFrame = Time.frameCount;
        _before = selected;
        _beforePosition = ScreenPosition(selected);
    }

    public static void Tick()
    {
        if (_pressFrame < 0 || Time.frameCount < _pressFrame + CheckAfterFrames)
            return;
        _pressFrame = -1;

        if (_before == null || EventSystem.current == null)
            return;
        GameObject now = EventSystem.current.currentSelectedGameObject;
        // The minimize button hides the whole task window; the arrows never stop on it.
        bool stuck = now == null || now == _before || IsMinimizeButton(now);
        bool wrapped = !stuck && Vector2.Dot(ScreenPosition(now) - _beforePosition, _direction) < 0f;
        if (!stuck && !wrapped)
            return;

        GameObject target = FindNearest(_before, _beforePosition, _direction);
        if (target == null)
        {
            if (now != _before && IsMinimizeButton(now))
                EventSystem.current.SetSelectedGameObject(_before);
            return;
        }

        Plugin.Logger.LogInfo($"[Nav] {(stuck ? "stuck" : "wrapped")}, moving to {target.name}");
        EventSystem.current.SetSelectedGameObject(target);
    }

    /// <summary>
    /// Nothing is selected (for example after a popup closed): select the first control of the
    /// effect screen, of a popup, or the first card in the hand, in this order.
    /// </summary>
    private static void SelectSomething()
    {
        if (EventSystem.current == null)
            return;
        foreach (string rootName in new[] { "GameScoring_Panel", "EffectScreen", "TooltipLayer_Game(Clone)", "PlayerHand_Container", "HUDCanvas" })
        {
            GameObject root = GameObject.Find(rootName);
            if (root == null)
                continue;
            foreach (Selectable selectable in root.GetComponentsInChildren<Selectable>(false))
            {
                if (selectable != null && selectable.IsInteractable() && UI.Visibility.IsShown(selectable.gameObject) && !IsMinimizeButton(selectable.gameObject))
                {
                    Plugin.Logger.LogInfo($"[Nav] nothing selected, selecting {UI.UiText.PathOf(selectable.gameObject)}");
                    EventSystem.current.SetSelectedGameObject(selectable.gameObject);
                    return;
                }
            }
        }
    }

    private static GameObject FindNearest(GameObject from, Vector2 origin, Vector2 direction)
    {
        Component panel = PanelOf(from);
        GameObject best = null;
        float bestScore = float.MaxValue;
        foreach (Selectable selectable in Selectable.allSelectablesArray)
        {
            if (selectable == null || selectable.gameObject == from || !selectable.IsInteractable() || !selectable.isActiveAndEnabled
                || IsMinimizeButton(selectable.gameObject))
                continue;
            GameObject candidate = selectable.gameObject;
            if (PanelOf(candidate) != panel || !UI.Visibility.IsShown(candidate))
                continue;

            Vector2 offset = ScreenPosition(candidate) - origin;
            float along = Vector2.Dot(offset, direction);
            if (along < 10f)
                continue;
            float across = Mathf.Abs(offset.x * direction.y - offset.y * direction.x);
            float score = along + 2f * across;
            if (score < bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    public static bool IsMinimizeButton(GameObject target)
    {
        Transform current = target == null ? null : target.transform;
        for (int i = 0; i < 4 && current != null; i++, current = current.parent)
        {
            if (current.name.StartsWith("MinimizeButton"))
                return true;
        }

        return false;
    }

    private static Component PanelOf(GameObject target) => target.GetComponentInParent<MonsterCouch.View.UI.Panel>();

    private static Vector2 ScreenPosition(GameObject target)
    {
        Transform transform = target.transform;
        Canvas canvas = target.GetComponentInParent<Canvas>();
        Camera camera = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            camera = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
        Vector3 world = transform.position;
        if (transform is RectTransform rect)
            world = rect.TransformPoint(rect.rect.center);
        return RectTransformUtility.WorldToScreenPoint(camera, world);
    }
}
