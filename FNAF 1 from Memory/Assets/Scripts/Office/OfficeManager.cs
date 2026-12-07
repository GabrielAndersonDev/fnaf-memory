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
        GameManager.Singleton.interact.performed += OnMouseClick;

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
        GameManager.Singleton.interact.performed -= OnMouseClick;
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

    private void OnMouseClick(InputAction.CallbackContext context)
    {
        if (CamsManager.Singleton.inCams)
        {
            return;
        }

        if (context.ReadValue<float>() == 0f)
        {
            RectTransform rectTransform = officeOverlayImg.rectTransform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, GameManager.Singleton.mousePos, null, out Vector2 localClickPos);

            localClickPos.x = (rectTransform.rect.xMin * -1) - (localClickPos.x * -1);
            localClickPos.y = (rectTransform.rect.yMin * -1) - (localClickPos.y * -1);

            Vector2 viewportClick = new(localClickPos.x / rectTransform.rect.size.x, localClickPos.y / rectTransform.rect.size.y);

            LayerMask layer = LayerMask.GetMask("OfficeButtons");

            Ray ray = officeOverlayCam.ViewportPointToRay(new Vector3(viewportClick.x, viewportClick.y, 0f));
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, layer);

            if (hit)
            {
                Debug.Log("Hit: " + hit.collider.name);

                if (hit.collider == null) return;

                if (hit.collider.TryGetComponent(out BtnController btn))
                {
                    btn.ButtonPressed();
                }
            }
            else
            {
                Debug.Log("No hit");
            }
        }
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
