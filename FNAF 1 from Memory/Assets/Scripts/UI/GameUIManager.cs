using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;
using System.Collections;
using System.Collections.Generic;

[RequireComponent(typeof(HallucinationController))]
public class GameUIManager : MonoBehaviour
{
    // may remove if i get events working well idk
    public static GameUIManager Singleton { get; private set; }

    [SerializeField]
    GameObject camsObject;
    VisualElement camsUI;

    [SerializeField]
    GameObject baseGameUIObject;
    VisualElement baseGameUI;

    [SerializeField]
    GameObject overlayObject;
    VisualElement overlayUI;

    Box flipContainer;
    [SerializeField]
    VisualTreeAsset flipElementAsset;
    [SerializeField]
    Sprite flipSprite;

    [SerializeField]
    Sprite camNavAsset;

    TextElement powerText;
    Box powerUseSpriteContainer;
    TextElement hourText;
    TextElement nightText;

    TextElement currentCamText;

    Image camSprite;
    Box camSpriteContainer;
    Image camNavSprite;

    [SerializeField]
    Sprite magazine;

    [SerializeField]
    private AnimatronicEnum[] animList;
    [SerializeField]
    private Animation[] jumpscareList;
    Dictionary<AnimatronicEnum, Animation> AnimJumpscareDictionary;

    [SerializeField]
    private Animation[] freddyOutageAnim;

    HallucinationController hallucinationController;

    private readonly WaitForSeconds waitForFiveSeconds = new(5f);
    private readonly WaitForSeconds waitForThreeSeconds = new(3f);

    private void Awake()
    {
        if (Singleton != null && Singleton != this)
        {
            Destroy(gameObject);
            return;
        }
        else
        {
            Singleton = this;
        }
        Debug.Log("awake");
    }

    private void Start()
    {
        Debug.Log("start");
        StartGameUI();
        StartCoroutine(StartNightDisplay(GameManager.Singleton.isNewSave));
    }

    public void BeginUIManager()
    {
        Debug.Log("UI Manager started.");
        InitUI();
    }

    private void StartGameUI()
    {
        overlayUI = overlayObject.GetComponent<UIDocument>().rootVisualElement;
        camsUI = camsObject.GetComponent<UIDocument>().rootVisualElement;
        baseGameUI = baseGameUIObject.GetComponent<UIDocument>().rootVisualElement;

        hallucinationController = GetComponent<HallucinationController>();
        InitAnimJumpDictionary();

        powerText = baseGameUI.Q<TextElement>("power-text");
        powerUseSpriteContainer = baseGameUI.Q<Box>("power-use-sprite-container");
        hourText = baseGameUI.Q<TextElement>("hour-text");
        nightText = baseGameUI.Q<TextElement>("night-text");

        flipContainer = baseGameUI.Q<Box>("flip-container");

        currentCamText = camsUI.Q<TextElement>("cam-name");
        camSpriteContainer = camsUI.Q<Box>("cam-sprite-container");
        camSprite = camsUI.Q<Image>("cam-sprite");
        camNavSprite = camsUI.Q<Image>("cam-nav-sprite");

        camNavSprite.sprite = camNavAsset;
    }

    private void InitUI()
    {
        baseGameUI.style.display = DisplayStyle.Flex;

        AddFlipElement();
        SetButtonControls();

        baseGameUI.BringToFront();

        InitHallucination();

        CamsManager.Singleton.OnCamFlip += CamFlipUIToggle;
        CamFlipUIToggle(CamsManager.Singleton.inCams);

        CamsManager.Singleton.OnCamSwitch += UpdateCamUI;

        UpdatePower(100);
        PowerManager.Singleton.Power += UpdatePower;
        PowerManager.Singleton.PowerOutage += OnOutage;

        UpdateHour(12);
        NightManager.Singleton.HourChange += UpdateHour;

        nightText.text = "Night " + GameManager.Singleton.night.ToString();

        GameManager.Singleton.KillPlayer += OnGameEnd;
        GameManager.Singleton.NightWin += OnGameEnd;
    }

    private void InitAnimJumpDictionary()
    {
        AnimJumpscareDictionary = new();

        for (var i = 0; i < animList.Count(); i++)
        {
            try
            {
                AnimJumpscareDictionary.Add(animList[i], jumpscareList[i]);
            }
            catch
            {
                Debug.LogError("GameUIManager: Error when initializing AnimJumpDictionary.");
                Debug.Break();
            }
        }
    }

    private void InitHallucination()
    {
        Box container = overlayUI.Q<Box>("hallucination-container");
        Image faceImg = overlayUI.Q<Image>("face-img");
        Box itsMeContainer = overlayUI.Q<Box>("its-me-container");

        hallucinationController.Init(container, faceImg, itsMeContainer);
    }

    public void TriggerHallucination(bool setOn)
    {
        StartCoroutine(hallucinationController.ToggleHallucination(setOn));
    }

    public IEnumerator StartNightDisplay(bool isNewSave)
    {
        if (baseGameUI == null)
        {
            Debug.LogError("baseGameUI is null");
        }

        baseGameUI.style.display = DisplayStyle.None;
        camsUI.style.display = DisplayStyle.None;
        overlayUI.style.display = DisplayStyle.Flex;

        overlayUI.BringToFront();

        Image introImg = overlayUI.Q<Image>("intro-img");
        yield return new WaitUntil(() => introImg != null);

        TextElement main = overlayUI.Q<TextElement>("intro-main-text");
        yield return new WaitUntil(() => main != null);

        TextElement sub = overlayUI.Q<TextElement>("intro-sub-text");
        yield return new WaitUntil(() => sub != null);

        overlayUI.style.display = DisplayStyle.Flex;
        Box nightIntroBox = overlayUI.Q<Box>("night-intro-container");
        yield return new WaitUntil(() => nightIntroBox != null);

        Image fullImg = overlayUI.Q<Image>("full-overlay-img");
        yield return new WaitUntil(() => fullImg != null);

        fullImg.style.display = DisplayStyle.None;

        nightIntroBox.style.display = DisplayStyle.Flex;

        Debug.Log("Setting style to flex");

        // Starts with newspaper on new game, or ignores and goes straight to 12 AM - night # otherwise. I think fades out but doesn't fade in?
        if (isNewSave)
        {
            Debug.Log("Is a new save.");
            introImg.sprite = magazine;
            introImg.style.color = new Color(0, 0, 0, 0);
            introImg.style.display = DisplayStyle.Flex;

            main.text = "12 AM";
            sub.text = "Night " + GameManager.Singleton.night.ToString();

            float elapsed = 0;

            while (elapsed < 0.5f)
            {
                elapsed += Time.deltaTime;
                float alpha = Mathf.Lerp(0f, 255f, 0.2f);
                introImg.style.color = new Color(0, 0, 0, alpha);
                Debug.Log("looping first alpha stuck");
                yield return null;
            }

            yield return waitForFiveSeconds;

            float elapsed2 = 0;

            while (elapsed2 < 0.5f)
            {
                elapsed2 += Time.deltaTime;
                float alpha = Mathf.Lerp(255f, 0f, 0.2f);
                introImg.style.color = new Color(0, 0, 0, alpha);
                yield return null;
            }
        }
        else
        {
            main.text = "12 AM";
            sub.text = "Night " + GameManager.Singleton.night.ToString();
        }

        introImg.style.display = DisplayStyle.None;
        main.style.display = DisplayStyle.Flex;
        sub.style.display = DisplayStyle.Flex;

        // check where they're at

        yield return waitForFiveSeconds;

        float textElapsed = 0f;

        while (textElapsed < 0.8f)
        {
            textElapsed += Time.deltaTime;

            float intensity = Mathf.Clamp01(textElapsed / 0.8f);
            float textAlpha = Mathf.Lerp(255f, 0f, intensity);
            main.style.color = new Color(255, 255, 255, textAlpha);
            sub.style.color = new Color(255, 255, 255, textAlpha);
            Debug.Log("looping second alpha stuck. TextAlpha: " + textAlpha);
            Debug.Log(main.style.color);
            yield return new WaitForEndOfFrame();
        }

        yield return waitForThreeSeconds;

        float bgElapsed = 0f;

        while (bgElapsed < 0.8f)
        {
            bgElapsed += Time.deltaTime;

            float intensity = Mathf.Clamp01(textElapsed / 0.8f);
            float bgAlpha = Mathf.Lerp(255f, 0f, intensity);
            overlayUI.style.backgroundColor = new Color(255, 255, 255, bgAlpha);
            main.style.color = new Color(255, 255, 255, bgAlpha);
            sub.style.color = new Color(255, 255, 255, bgAlpha);
            yield return null;
        }

        overlayUI.style.display = DisplayStyle.None;
        nightIntroBox.style.display = DisplayStyle.Flex;
        main.style.display = DisplayStyle.None;
        sub.style.display = DisplayStyle.None;
        overlayUI.style.backgroundColor = new Color(0, 0, 0, 255f);

        GameManager.Singleton.BeginNight();
    }

    void AddFlipElement()
    {
        var flip = flipElementAsset.Instantiate();
        FlipElement element = flip.Q<FlipElement>();
        element.SetFlipSprite(flipSprite);

        element.RegisterCallback<PointerEnterEvent>(FlipPointerEnter);

        flipContainer.Add(element);
    }

    private void FlipPointerEnter(PointerEnterEvent evt)
    {
        CamsManager.Singleton.FlipCam();
    }

    void CamFlipUIToggle(bool toggle)
    {
        if (toggle)
        {
            camsUI.SetEnabled(true);
            camsUI.style.display = DisplayStyle.Flex;
        }
        else
        {
            camsUI.SetEnabled(false);
            camsUI.style.display = DisplayStyle.None;
        }
    }

    void SetButtonControls()
    {
        foreach (CamData data in CamsManager.Singleton.camDataArr)
        {
            Button button = new()
            {
                name = data.cam.ToString().ToLower().Replace(" ", "-") + "-btn",
                text = data.CamName
            };

            button.clicked += () => CamsManager.Singleton.SwitchCam(data.cam);
            button.clicked += () => Debug.Log("Button " + button.name + "pressed");
            button.pickingMode = PickingMode.Position;
            camNavSprite.Add(button);
        }

        if (camNavSprite.childCount < CamsManager.Singleton.camDataArr.Length)
        {
            Debug.LogError("GameUIManager: Not enough buttons for all cams.");
            Debug.Break();
        }
    }

    void UpdateCamUI(CamEnum cam, AnimatronicEnum[] anims, EventData[] events, int foxyStage)
    {
        if (cam == CamEnum.Invalid || cam == CamEnum.None || cam == CamEnum.Max)
        {
            Debug.LogError("GameUIManager: Invalid cam switch attempted.");
            return;
        }

        camSpriteContainer.Clear();

        CamData camData = CamsManager.Singleton.EnumCamsDictionary[cam];
        currentCamText.text = camData.CamName;
        List<Sprite> animSprites = new();

        if (cam == CamEnum.PirateCove)
        {
            return;
        }

        if (cam == CamEnum.LHallway
            && anims.Contains(AnimatronicEnum.Foxy))
        {
            // Play foxy running anim
            Debug.LogError("Play Foxy running anim, unimplemented rn");
            return;
        }

        foreach (AnimSpriteData spriteData in camData.animSpriteDataArr)
        {
            if (anims.Contains(spriteData.anim))
            {
                animSprites.Add(spriteData.sprite);
            }
        }

        foreach (EventData e in events)
        {
            if (e.eventType != EventType.Single)
            {
                Debug.LogError("GameUIManager: wrong event type.");
                Debug.Break();
            }

            Sprite spriteRoll = e.EventRoll();

            if (spriteRoll != null)
            {
                for (var i = 0; i < anims.Length; i++)
                {
                    if (anims[i] == e.animsInvolved[0])
                    {
                        animSprites[i] = spriteRoll;
                        break;
                    }
                }
            }
        }

        foreach (Sprite sprite in animSprites)
        {
            Image animSprite = new()
            {
                sprite = sprite,
                scaleMode = ScaleMode.ScaleToFit,
                pickingMode = PickingMode.Ignore
            };

            camSpriteContainer.Add(animSprite);
        }
    }

    private void UpdatePower(int newPower) 
    {
        powerText.text = newPower.ToString() + "%";
    }

    private void UpdateHour(int newHour)
    {
        hourText.text = newHour.ToString() + " AM";
    }

    public void PlayJumpscare(AnimatronicEnum anim, bool isCamUp)
    {
        Debug.Log("You just got JUMPSCARED by " + anim + "!!! LOSER!!!!");
        TriggerHallucination(false);

        if (isCamUp)
        {
            // pull cam down forcefully
            CamsManager.Singleton.FlipCam();
        }

        // play jumpscare

        // end game
        GameManager.Singleton.OnKillPlayer();
    }

    private void OnOutage()
    {
        TriggerHallucination(false);
        baseGameUI.SetEnabled(false);
        baseGameUI.style.display = DisplayStyle.None;
    }

    private void OnDisable()
    {
        flipContainer.UnregisterCallback<PointerEnterEvent>(FlipPointerEnter);
        CamsManager.Singleton.OnCamFlip -= CamFlipUIToggle;
        CamsManager.Singleton.OnCamSwitch -= UpdateCamUI;
        PowerManager.Singleton.Power -= UpdatePower;
        PowerManager.Singleton.PowerOutage -= OnOutage;
        NightManager.Singleton.HourChange -= UpdateHour;
        GameManager.Singleton.KillPlayer -= OnGameEnd;
        GameManager.Singleton.NightWin -= OnGameEnd;
    }

    private void OnGameEnd()
    {
        TriggerHallucination(false);
        flipContainer.UnregisterCallback<PointerEnterEvent>(FlipPointerEnter);
        CamsManager.Singleton.OnCamFlip -= CamFlipUIToggle;
        CamsManager.Singleton.OnCamSwitch -= UpdateCamUI;
        PowerManager.Singleton.Power -= UpdatePower;
        PowerManager.Singleton.PowerOutage -= OnOutage;
        NightManager.Singleton.HourChange -= UpdateHour;
        GameManager.Singleton.KillPlayer -= OnGameEnd;
        GameManager.Singleton.NightWin -= OnGameEnd;
    }
}
