using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WyrmspanAccess.Input;

/// <summary>
/// Repairs the game's gamepad navigation and holds it inside the current area (see
/// <see cref="Areas"/>). After an arrow press the mod checks the result: if the selection did not
/// move, moved against the pressed direction or left the area, it selects the nearest control in
/// that direction inside the area itself, or stays. An arrow pressed outside every area brings the
/// selection back to the decision or the sanctuary.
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
        GameObject eggButton = StartingEggButton();
        if (eggButton != null && selected != eggButton)
        {
            _pressFrame = -1;
            Plugin.Logger.LogInfo("[Nav] starting egg decision, selecting the egg panel");
            EventSystem.current.SetSelectedGameObject(eggButton);
            return;
        }
        if (selected == null || !selected.activeInHierarchy || Areas.Of(selected) == null)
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
        bool stuck = now == null || now == _before || IsMinimizeButton(now) || Areas.Of(now) != Areas.Of(_before);
        bool wrapped = !stuck && Vector2.Dot(ScreenPosition(now) - _beforePosition, _direction) < 0f;
        if (!stuck && !wrapped)
            return;

        GameObject target = FindNearest(_before, _beforePosition, _direction);
        if (target == null)
        {
            // The edge of the area: stay and say the item again.
            if (now != _before && _before.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(_before);
            UI.FocusAnnouncer.Repeat();
            return;
        }

        Plugin.Logger.LogInfo($"[Nav] {(stuck ? "stuck" : "wrapped")}, moving to {target.name}");
        EventSystem.current.SetSelectedGameObject(target);
    }

    /// <summary>
    /// "Lay your starting egg" is answered on the egg panel, which the arrows never reach from the
    /// rest of the HUD. The game usually selects it itself, but not always; while that decision is
    /// open this returns the egg panel's button, otherwise null.
    /// </summary>
    private static GameObject StartingEggButton()
    {
        if (EventSystem.current == null)
            return null;
        GameObject effectScreen = GameObject.Find("View/MainCanvas/EffectScreen");
        GameObject eggButton = GameObject.Find("View/MainCanvas/HUDCanvas/ItemsPanel_Switcher/ItemsPanel/EggPanel/Button_Secondary-Conditional");
        if (effectScreen == null || eggButton == null || !eggButton.activeInHierarchy)
            return null;
        for (int i = 0; i < effectScreen.transform.childCount; i++)
        {
            GameObject child = effectScreen.transform.GetChild(i).gameObject;
            if (child.activeInHierarchy && child.name.Contains("SetupEgg"))
                return eggButton;
        }
        return null;
    }

    /// <summary>
    /// Nothing is selected (for example after a popup closed) or a control outside every area: select
    /// the first control of the final scoring, the decision window, a popup or the pause menu; else
    /// the game goes to the sanctuary (as with M).
    /// </summary>
    private static void SelectSomething()
    {
        if (EventSystem.current == null)
            return;
        foreach (string rootName in new[] { "GameScoring_Panel", "EffectScreen", "TooltipLayer_Game(Clone)", "PauseMenu_Panel" })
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

        Plugin.Logger.LogInfo("[Nav] outside every area, going to the sanctuary");
        KeyboardBridge.PressSanctuary();
    }

    private static GameObject FindNearest(GameObject from, Vector2 origin, Vector2 direction)
    {
        string area = Areas.Of(from);
        GameObject best = null;
        float bestScore = float.MaxValue;
        foreach (Selectable selectable in Selectable.allSelectablesArray)
        {
            if (selectable == null || selectable.gameObject == from || !selectable.IsInteractable() || !selectable.isActiveAndEnabled
                || IsMinimizeButton(selectable.gameObject))
                continue;
            GameObject candidate = selectable.gameObject;
            if (Areas.Of(candidate) != area || !UI.Visibility.IsShown(candidate))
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

    internal static Vector2 ScreenPosition(GameObject target)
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
