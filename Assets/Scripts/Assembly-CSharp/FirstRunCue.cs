using UnityEngine;
using UnityEngine.UI;

internal sealed class FirstRunCue
{
    readonly RectTransform panel;
    readonly Text nextAction;

    public FirstRunCue(Transform hud)
    {
        var card = new GameObject("First Run Cue", typeof(RectTransform), typeof(Image),
            typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        card.layer = hud.gameObject.layer;
        panel = (RectTransform)card.transform;
        panel.SetParent(hud, false);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
        panel.anchoredPosition = new Vector2(18, 18);

        var background = card.GetComponent<Image>();
        background.color = new Color32(34, 27, 21, 242);
        background.raycastTarget = false;

        var layout = card.GetComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(16, 16, 12, 12);
        layout.spacing = 4;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        card.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var goal = AddText("Objective", font, 20, new Color32(255, 221, 160, 255));
        goal.fontStyle = FontStyle.Bold;
        goal.text = "Cross the forest on pig-powered catapults.";
        nextAction = AddText("Next Action", font, 20, Color.white);
        AddText("Controls Shortcut", font, 15, new Color32(235, 219, 199, 255))
            .text = "Hold H for all controls";
        card.SetActive(false);
    }

    public void Refresh(Variables session, bool playing)
    {
        var player = session.PLAYER.GetComponent<newMovement>();
        bool visible = playing && !player.HasRiddenCatapult;
        panel.gameObject.SetActive(visible);
        if (!visible)
        {
            return;
        }

        float width = Mathf.Clamp(((RectTransform)panel.parent).rect.width - 36, 1, 530);
        panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        nextAction.text = GetAction(player, session.catapults);
    }

    static string GetAction(newMovement player, Transform catapults)
    {
        if (player.IsOnCatapult)
        {
            return player.IsCarryingPig
                ? "Face the opposite pad and press Space to toss your pig."
                : "A pig on the opposite pad launches you. Press E to hop off and get one.";
        }

        if (!player.HasWalked)
        {
            return "Use WASD or the arrow keys to move.";
        }

        foreach (Transform catapult in catapults)
        {
            var launch = catapult.GetComponent<launcher>();
            if (launch.currentState != launcher.State.None && launch.loaded != null)
            {
                return player.IsCarryingPig
                    ? "Bring your pig to a lowered pad and press E to climb on."
                    : "Pick up a pig with Space before climbing on.";
            }
        }

        return player.IsCarryingPig
            ? "Aim at a catapult pad. Press Space again to toss your pig."
            : "Walk up to a pig and press Space to pick it up.";
    }

    Text AddText(string name, Font font, int size, Color color)
    {
        var row = new GameObject(name, typeof(RectTransform), typeof(Text));
        row.layer = panel.gameObject.layer;
        row.transform.SetParent(panel, false);
        var label = row.GetComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = color;
        label.raycastTarget = false;
        return label;
    }
}
