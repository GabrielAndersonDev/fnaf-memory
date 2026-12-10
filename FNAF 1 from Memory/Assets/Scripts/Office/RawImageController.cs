using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(RawImage))]
public class RawImageController : MonoBehaviour
{
    [SerializeField]
    private Material officeMaterial;
    [SerializeField]
    private Camera buttonCam;
    [SerializeField]
    private RenderTexture buttonCamOutput;
    [SerializeField]
    private Camera warpedCam;

    private RawImage rawImage;
    private RenderTexture warpedID;
    private Texture2D singlePixTex;

    public Dictionary<Color32, BtnController> colorToBtnDictionary = new();

    private void Awake()
    {
        rawImage = GetComponent<RawImage>();
        singlePixTex = new Texture2D(1, 1, TextureFormat.RGBA32, false, true);
        CreateOrResizeWarped();
    }

    private void CreateOrResizeWarped()
    {
        Camera mainCam = Camera.main;
        int targetWidth = mainCam.pixelWidth;
        int targetHeight = mainCam.pixelHeight;

        if (warpedID != null && (warpedID.width == targetWidth && warpedID.height == targetHeight))
        {
            return;
        }

        if (warpedID != null)
        {
            warpedID.Release();
        }

        warpedID = new(targetWidth, targetHeight, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
        {
            filterMode = FilterMode.Point,
            depthStencilFormat = buttonCamOutput.depthStencilFormat,
        };

        if (warpedCam != null)
        {
            warpedCam.targetTexture = warpedID;
            warpedCam.orthographicSize = mainCam.orthographicSize;
            warpedCam.aspect = mainCam.aspect;
        }
    }

    private void Start()
    {
        PopulateColorDictionary();

        GameManager.Singleton.interact.performed += OnClick;
    }

    private void PopulateColorDictionary()
    {
        colorToBtnDictionary.Clear();
        BtnController[] btnControllers = OfficeManager.Singleton.GetComponentsInChildren<BtnController>(true);

        foreach (BtnController btn in btnControllers)
        {
            SpriteRenderer childRenderer = btn.idRenderer;
            colorToBtnDictionary.Add(childRenderer.color, btn);
        }
    }

    private void OnClick(InputAction.CallbackContext context)
    {
        if (CamsManager.Singleton.inCams)
        {
            return;
        }

        if (context.ReadValue<float>() == 0f)
        {
            CreateOrResizeWarped();

            buttonCam.Render();
            warpedCam.Render();

            Canvas parentCanvas = rawImage.canvas;
            Camera uiCam = (parentCanvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : parentCanvas.worldCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rawImage.rectTransform, GameManager.Singleton.mousePos, uiCam, out Vector2 localPoint)) return;

            Rect rect = rawImage.rectTransform.rect;
            float u = (localPoint.x - rect.x) / rect.width;
            float v = (localPoint.y - rect.y) / rect.height;

            if (u < 0f || u > 1f || v < 0f || v > 1f)
            {
                return;
            }

            Debug.Log("LocalPoint: " + localPoint);

            int pixelX = Mathf.Clamp(Mathf.FloorToInt(u * warpedID.width), 0, warpedID.width - 1);
            int pixelY = Mathf.Clamp(Mathf.FloorToInt(v * warpedID.height), 0, warpedID.height - 1);

            Debug.Log(pixelX + ", " + pixelY);

            RenderTexture prevActive = RenderTexture.active;
            RenderTexture.active = warpedID;
            singlePixTex.ReadPixels(new Rect(pixelX, pixelY, 1, 1), 0, 0);
            singlePixTex.Apply();
            RenderTexture.active = prevActive;

            Color32 hitColor = singlePixTex.GetPixel(0, 0);

            if (colorToBtnDictionary.TryGetValue(hitColor, out BtnController btn))
            {
                if (!btn.isLight)
                {
                    if (btn.isLeft && OfficeManager.Singleton.isLDoorBtnDisabled) return;
                    if (!btn.isLeft && OfficeManager.Singleton.isRDoorBtnDisabled) return;
                }

                btn.ButtonPressed();
            }
            else
            {
                Debug.LogWarning($"No button found for color: {hitColor}");
            }
        }
    }

    private void OnDestroy()
    {
        GameManager.Singleton.interact.performed -= OnClick;
        if (warpedID != null) warpedID.Release();
    }
}
