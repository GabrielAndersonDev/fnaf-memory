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
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(officeOverlayImg.rectTransform, GameManager.Singleton.mousePos, Camera.main, out Vector2 localPoint))
            {
                Debug.LogError("Failed to convert mouse position to local point in RawImage");
                return;
            }

            Debug.Log("LocalPoint pre-alt: " + localPoint);

            Vector2 uv = Rect.PointToNormalized(officeOverlayImg.rectTransform.rect, localPoint);

            Rect uvRect = officeOverlayImg.uvRect;
            uv = new Vector2(
                uvRect.x + (uv.x * uvRect.width),
                uvRect.y + (uv.y * uvRect.height)
            );

            float xPos = uv.x;
            float yPos = uv.y;
            float fov = officeMaterial.GetFloat("_fov");
            float margin = officeMaterial.GetFloat("_margin");
            float verticalStrength = officeMaterial.GetFloat("_vertical_strength");

            float adjustedX = ((Mathf.Tan((xPos - 0.5f) * fov) + cameraAngle) / Mathf.Tan(fov)) + 0.5f;
            float adjustedY = Mathf.Lerp(1f, ((Mathf.Cos((adjustedX + 0.5f) * Mathf.PI) * 0.5f) + 0.5f), Mathf.Abs(verticalStrength));

            if (verticalStrength < 0)
            {
                adjustedY = (1f - adjustedY) + 1f;
            }

            adjustedY = ((yPos - 0.5f) * adjustedY) + 0.5f;
            float marg = Mathf.Abs(verticalStrength) * margin;
            adjustedY = Mathf.Lerp(marg, 1 - marg, adjustedY);

            uv = new Vector2(
                adjustedX,
                adjustedY
            );

            Ray ray = officeOverlayCam.ViewportPointToRay(uv);
            Debug.Log(ray);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, LayerMask.GetMask("OfficeSprites"));

            if (hit.collider != null && hit.collider.TryGetComponent(out BtnController btn))
            {
                Debug.Log("Hit btn: " + btn.name);
                btn.ButtonPressed();
            }
            else
            {
                Debug.Log("No hit");
            }

            //RaycastHit2D hit = Physics2D.Raycast(GameManager.Singleton.mousePos, Vector2.zero, Mathf.Infinity, LayerMask.GetMask("RawImage"));

            //Debug.Log(hit.collider);

            //if (hit.collider != null && hit.collider.TryGetComponent(out RawImage image))
            //{
            //    Vector2 localPos = image.rectTransform.InverseTransformPoint(GameManager.Singleton.mousePos);
            //    Vector2 spriteSize = image.rectTransform.sizeDelta;

            //    Vector2 pivotOffset = new Vector2(image.rectTransform.pivot.x * spriteSize.x, image.rectTransform.pivot.y * spriteSize.y);
            //    Vector2 uv = (localPos + pivotOffset) / spriteSize;

            //    Rect texRect = image.uvRect;
            //    int pixelX = Mathf.FloorToInt(uv.x * texRect.width);
            //    int pixelY = Mathf.FloorToInt(uv.y * texRect.height);

            //    Ray ray = officeOverlayCam.ScreenPointToRay(new(pixelX, pixelY));
            //    LayerMask layer = LayerMask.GetMask("OfficeButtons");

            //    RaycastHit2D rayHit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, layer);

            //    if (rayHit.collider.TryGetComponent(out BtnController btn))
            //    {
            //        Debug.Log("Hit btn: " + btn.name);
            //        btn.ButtonPressed();
            //    }
            //    else
            //    {
            //        Debug.Log("No hit");
            //    }
            //}
            //else
            //{
            //    Debug.Log("No hit on RawImage");
            //}
            //LayerMask rawMask = LayerMask.GetMask("RawImage");

            //Debug.Log(GameManager.Singleton.mousePos);

            //if (!Physics.Raycast(Camera.main.ScreenPointToRay(GameManager.Singleton.mousePos), out RaycastHit hit, Mathf.Infinity, rawMask))
            //{
            //    Debug.Log("Failed to hit anything.");
            //    Debug.Log(hit.collider);
            //    return;
            //}

            //RawImage img = hit.transform.GetComponent<RawImage>();
            //MeshCollider collider = hit.collider as MeshCollider;

            //if (img == null || img.material == null || img.mainTexture == null || collider == null) return;

            //Texture2D tex = img.mainTexture as Texture2D;
            //Vector2 pixelUV = hit.textureCoord;
            //pixelUV.x *= tex.width;
            //pixelUV.y *= tex.height;

            //Ray ray = officeOverlayCam.ScreenPointToRay(pixelUV);
            //LayerMask layer = LayerMask.GetMask("OfficeButtons");

            //RaycastHit2D rayHit = Physics2D.GetRayIntersection(ray, Mathf.Infinity, layer);

            //if (rayHit.collider.TryGetComponent(out BtnController btn))
            //{
            //    Debug.Log("Hit btn: " + btn.name);
            //    btn.ButtonPressed();
            //}
            //else
            //{
            //    Debug.Log("No hit");
            //}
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
