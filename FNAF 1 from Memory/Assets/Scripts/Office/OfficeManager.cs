using System;
using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class OfficeManager : MonoBehaviour
{
    public static OfficeManager Singleton { get; private set; }

    [SerializeField]
    BtnController[] buttons;

    public event Action<bool, bool, bool> BtnPressed;

    public DoorController leftDoor;
    public DoorController rightDoor;

    public bool isLDoorBtnDisabled;
    public bool isRDoorBtnDisabled;

    [SerializeField]
    Sprite lightNormalBtn;
    [SerializeField]
    Sprite lightPressedBtn;
    [SerializeField]
    Sprite doorNormalBtn;
    [SerializeField]
    Sprite doorPressedBtn;

    [SerializeField]
    SpriteRenderer officeSprite;

    [SerializeField]
    Material officeMaterial;
    [SerializeField]
    Sprite outageOffice;

    [SerializeField]
    RawImage officeOverlayImg;
    [SerializeField]
    Camera officeOverlayCam;

    [SerializeField]
    SpriteRenderer officeOverlayRenderer;

    [SerializeField]
    float baseSpeed;

    [SerializeField]
    float maxCameraAngle;

    // this should have a min of -1 max of 1 where max is the left edge and min is right edge of sprite
    float cameraAngle;

    void Awake()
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
    }

    private void Start()
    {
        PowerManager.Singleton.PowerOutage += OnOutage;
        AIManager.Singleton.GFreddyInOffice += GFreddyToggle;

        AssignButtons();
    }

    private void AssignButtons()
    {
        foreach (BtnController btn in buttons)
        {
            Sprite pressed;
            Sprite normal;

            pressed = btn.isLight ? lightPressedBtn : doorPressedBtn;
            normal = btn.isLight ? lightNormalBtn : doorNormalBtn;

            btn.InitBtn(pressed, normal);
        }
    }

    public void ButtonPressed(bool isLeft, bool isLight, bool isPressed)
    {
        BtnPressed.Invoke(isLeft, isLight, isPressed);
    }

    private void OnDisable()
    {
        PowerManager.Singleton.PowerOutage -= OnOutage;
        AIManager.Singleton.GFreddyInOffice -= GFreddyToggle;
    }

    // mouse position set
    void Update()
    {
        if (Mouse.current == null)
        {
            return;
        }

        MouseScreenCheck();
    }

    void MouseScreenCheck()
    {
        // change this to ONLY be controlled by shader ??
        if (CamsManager.Singleton.inCams)
        {
            return;
        }

        Vector2 mousePos = GameManager.Singleton.mousePos;

        float minLeftPos = (float)(Screen.width * 0.2);
        float minRightPos = (float)Screen.width - minLeftPos;

        float transformSpeed;

        if (Mathf.Abs(cameraAngle) <= maxCameraAngle)
        {
            if (mousePos.x <= minLeftPos
                && cameraAngle > -maxCameraAngle)
            {
                transformSpeed = baseSpeed * Mathf.Abs(mousePos.x - minLeftPos);
                cameraAngle += -transformSpeed * Time.deltaTime;
            }

            if (mousePos.x >= minRightPos
                && cameraAngle < maxCameraAngle)
            {
                transformSpeed = baseSpeed * Mathf.Abs(mousePos.x - minRightPos);
                cameraAngle += transformSpeed * Time.deltaTime;
            }
        }
        else
        {
            if (cameraAngle > maxCameraAngle)
            {
                cameraAngle = maxCameraAngle;
            }
            if (cameraAngle < -maxCameraAngle)
            {
                cameraAngle = -maxCameraAngle;
            }
        }

        officeMaterial.SetFloat("_camera_angle", cameraAngle);
    }

    public void DoorLightView(bool isLeft, bool isOn)
    {
        if (isLeft)
        {
            leftDoor.SetSprites(true, isOn);
        }
        else
        {
            rightDoor.SetSprites(true, isOn);
        }
    }

    public void GFreddyToggle(bool toggle)
    {
        if (toggle)
        {
            officeOverlayRenderer.sprite = GameManager.Singleton.Anims[(int)AnimatronicEnum.GoldenFreddy].mugshot;
        }
        else
        {
            officeOverlayRenderer.sprite = null;
        }
    }

    private void OnOutage()
    {
        // Play outage animation (opening doors)

        officeSprite.sprite = outageOffice;
    }

    public IEnumerator FreddyOutageAnim(float time, int freddyStage)
    {
        WaitForSeconds waitTime = new(time);

        Debug.Log(waitTime);

        yield return waitTime;
    }
}
