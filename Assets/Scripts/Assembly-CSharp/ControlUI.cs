using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ControlUI : MonoBehaviour
{
    GameObject won, lost, lives, levels, enter, title, help;
    float timeStarted;
    const float IntroCueDuration = 3.5f;
    Variables settings;
    newMovement playerMovement;
    float introElapsed;
    bool completedLevel1Cue;
    string activeCueText;
    GUIStyle cueBoxStyle;
    Texture2D cueBackgroundTex;
    // Start is called before the first frame update
    void Start()
    {
        won = transform.Find("YouWonAnim").gameObject;
        lost = transform.Find("YouLostAnim").gameObject;
        lives = transform.Find("Lives").gameObject;
        levels = transform.Find("Levels").gameObject;
        enter = transform.Find("Enter").gameObject;
        title = transform.Find("TitleScreenAnim").gameObject;
        help = transform.Find("ControlsMenu").gameObject;
        won.SetActive(false);
        lost.SetActive(false);
        lives.SetActive(true);
        levels.SetActive(true);
        enter.SetActive(false);
        title.SetActive(true);
        help.SetActive(true);
        timeStarted = Time.time;
        ResolveSceneReferences();
    }

    void Update()
    {
        ResolveSceneReferences();
        activeCueText = ComputeLevel1CueText();
    }

    void OnGUI()
    {
        if (string.IsNullOrEmpty(activeCueText))
        {
            return;
        }
        EnsureCueStyles();
        cueBoxStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * 0.024f), 14, 24);
        GUIContent content = new GUIContent(activeCueText);
        float maxWidth = Mathf.Min(Screen.width - 40f, 680f);
        float height = Mathf.Max(42f, cueBoxStyle.CalcHeight(content, maxWidth));
        float x = (Screen.width - maxWidth) * 0.5f;
        float y = Screen.height - height - Mathf.Max(20f, Screen.height * 0.04f);
        GUI.Box(new Rect(x, y, maxWidth, height), content, cueBoxStyle);
    }

    void OnDestroy()
    {
        if (cueBackgroundTex != null)
        {
            Destroy(cueBackgroundTex);
            cueBackgroundTex = null;
        }
    }

    void ResolveSceneReferences()
    {
        if (settings == null)
        {
            GameObject controllerObj = GameObject.Find("Controller");
            if (controllerObj != null)
            {
                settings = controllerObj.GetComponent<Variables>();
            }
        }
        if (playerMovement == null && settings != null && settings.PLAYER != null)
        {
            playerMovement = settings.PLAYER.GetComponent<newMovement>();
        }
    }

    bool IsOverlayActive()
    {
        return (title != null && title.activeSelf)
            || (help != null && help.activeSelf)
            || (won != null && won.activeSelf)
            || (lost != null && lost.activeSelf);
    }

    bool HasPigOnCatapult()
    {
        if (settings == null || settings.catapults == null)
        {
            return false;
        }
        foreach (Transform catapult in settings.catapults)
        {
            launcher catLauncher = catapult.GetComponent<launcher>();
            if (catLauncher == null)
            {
                continue;
            }
            if (catLauncher.loaded != null && catLauncher.loaded.GetComponent<pigController>() != null)
            {
                return true;
            }
            if (HasPigChild(catLauncher.lScale) || HasPigChild(catLauncher.rScale))
            {
                return true;
            }
        }
        return false;
    }

    static bool HasPigChild(GameObject scaleObj)
    {
        if (scaleObj == null)
        {
            return false;
        }
        foreach (Transform child in scaleObj.transform)
        {
            if (child.GetComponent<pigController>() != null)
            {
                return true;
            }
        }
        return false;
    }

    bool HasLaunchingPig()
    {
        if (settings == null)
        {
            return false;
        }
        foreach (Transform child in settings.transform)
        {
            pigController pig = child.GetComponent<pigController>();
            if (pig != null && pig.CurrentState == pigController.PigState.launching)
            {
                return true;
            }
        }
        return false;
    }

    string ComputeLevel1CueText()
    {
        if (completedLevel1Cue || IsOverlayActive() || settings == null || settings.currentLvl != 1)
        {
            return null;
        }
        if (HasPigOnCatapult() || (playerMovement != null && playerMovement.IsOnCatapult))
        {
            completedLevel1Cue = true;
            return null;
        }
        if (playerMovement != null && playerMovement.IsHoldingPig)
        {
            introElapsed = IntroCueDuration;
            return playerMovement.IsAimingPigAtCatapult
                ? "In position \u2014 press Space to toss the pig onto the catapult."
                : "Carry the pig to a catapult and aim the arc onto a pan.";
        }
        if (HasLaunchingPig())
        {
            return null;
        }
        if (introElapsed < IntroCueDuration)
        {
            introElapsed += Time.deltaTime;
            return "Cross the forest on pig-powered catapults.";
        }
        if (playerMovement != null && playerMovement.IsNearPig())
        {
            return "Press Space to pick up the pig.";
        }
        return "Walk to a pig (WASD / Arrows) and press Space to pick it up.";
    }

    void EnsureCueStyles()
    {
        if (cueBackgroundTex == null)
        {
            cueBackgroundTex = new Texture2D(1, 1);
            cueBackgroundTex.SetPixel(0, 0, new Color(0.08f, 0.11f, 0.10f, 0.78f));
            cueBackgroundTex.Apply();
        }
        if (cueBoxStyle == null)
        {
            cueBoxStyle = new GUIStyle(GUI.skin.box);
            cueBoxStyle.alignment = TextAnchor.MiddleCenter;
            cueBoxStyle.wordWrap = true;
            cueBoxStyle.padding = new RectOffset(18, 18, 10, 10);
            cueBoxStyle.normal.textColor = Color.white;
            cueBoxStyle.normal.background = cueBackgroundTex;
        }
    }



    public void Won()
    {
        lives.SetActive(false);
        levels.SetActive(false);
        won.SetActive(true);
        enter.SetActive(true);
    }
    public void Lost()
    {
        lives.SetActive(false);
        levels.SetActive(false);
        lost.SetActive(true);
        enter.SetActive(true);
    }

    public void UpdateLevel(int lvl)
    {
        levels.SetActive(true);
        levels.GetComponent<Level>().level = lvl;
    }

    public void UpdateLives(int newLives)
    {
        lives.SetActive(true);
        lives.GetComponent<UILives>().lives = newLives;
    }

    public void Playing(){
        won.SetActive(false);
        lost.SetActive(false);
        lives.SetActive(true);
        levels.SetActive(true);
        enter.SetActive(false);
        title.SetActive(true);
        help.SetActive(true);
        introElapsed = 0f;
        completedLevel1Cue = false;
        activeCueText = null;
    }

    public void Help(bool set)
    {
        help.SetActive(set);
    }
    public void Title(bool set){
        title.SetActive(set);
    }

}
