using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.UI;


[RequireComponent(typeof(PolygonCollider2D))]
public class BtnController : MonoBehaviour
{
    public bool isLeft;
    public bool isLight;
    public SpriteRenderer spriteRenderer;

    private Sprite pressedSprite;
    private Sprite normalSprite;

    public bool isPressed;
    public bool isDisabled;

    private Coroutine FlickerRoutine;

    PolygonCollider2D polygonCollider;
    Material material;

    public void InitBtn(Sprite pressed, Sprite normal)
    {
        pressedSprite = pressed;
        normalSprite = normal;

        polygonCollider = GetComponent<PolygonCollider2D>();

        if (isLeft)
        {
            spriteRenderer.sprite = normalSprite;
        }
        else
        {
            // reflect it when i remember how to
            spriteRenderer.flipY = true;
            spriteRenderer.sprite = normalSprite;
        }

        material = spriteRenderer.material;

        CalculatePosition();

        material.SetFloat("_x_position", transform.position.x);

        GameManager.Singleton.interact.performed += OnMouseClick;
        PowerManager.Singleton.PowerOutage += OnOutage;
        CamsManager.Singleton.OnCamFlip += CamListener;
    }

    private void Update()
    {
        CalculatePosition();
        material.SetFloat("_x_position", transform.position.x);

    }

    // may have to run on update? can run with points on the polygon collider as well. dep. may only have to change x values initially
    private void CalculatePosition()
    {
        float fov = material.GetFloat("_fov");
        float margin = material.GetFloat("_margin");
        float verticalStrength = material.GetFloat("_vertical_strength");
        float cameraAngle = material.GetFloat("_camera_angle");

        float xPos = transform.position.x;
        float yPos = transform.position.y;

        transform.position = new Vector3(CalculateXPos(xPos, fov, cameraAngle), CalculateYPos(xPos, yPos, verticalStrength, margin), transform.position.z);

        foreach (Vector2 point in polygonCollider.points)
        {
            float x = point.x + transform.position.x;
            float y = point.y + transform.position.y;
            point.Set(CalculateXPos(x, fov, cameraAngle), CalculateYPos(x, y, verticalStrength, margin));
        }
    }

    // add a check to see if it's outside of view and ignore running it
    private float CalculateXPos(float xPos, float fov, float cameraAngle)
    {
        float sub = xPos - 0.5f;
        float mult = fov * sub;
        float tan = Mathf.Tan(mult + cameraAngle) / Mathf.Tan(fov);
        float final = tan + 0.5f;
        return final;
    }

    private float CalculateYPos(float xPos, float yPos, float verticalStrength, float margin)
    {
        float cos = Mathf.Cos((xPos + 0.5f) * Mathf.PI);
        float mult = (cos * 0.5f) + 0.5f;
        float lerp = Mathf.Lerp(1f, mult, Mathf.Abs(verticalStrength));

        float multValue;

        if (verticalStrength < 0)
        {
            multValue = (1f - lerp) + 1f;
        }
        else
        {
            multValue = lerp;
        }

        float yCalc = (yPos - 0.5f) * multValue;
        float marg = Mathf.Abs(verticalStrength) * margin;

        float lerp2 = Mathf.Lerp(marg, (1 - marg), yCalc);
        return lerp2;
    }

    private void OnMouseClick(InputAction.CallbackContext context)
    {
        if (isDisabled) return;

        if (context.ReadValue<float>() == 0f)
        {
            Ray ray = Camera.main.ScreenPointToRay(GameManager.Singleton.mousePos);
            RaycastHit2D hit = Physics2D.GetRayIntersection(ray);

            if (hit.collider == polygonCollider)
            {
                ButtonPressed();
            }
        }
    }

    private void CamListener(bool isUp)
    {
        isDisabled = isUp;

        if (isUp)
        {
            if (FlickerRoutine != null)
            {
                StopCoroutine(FlickerRoutine);
                FlickerRoutine = null;
            }

            spriteRenderer.enabled = false;
            if (isLight) OfficeManager.Singleton.DoorLightView(isLeft, false);
        }
        else
        {
            spriteRenderer.enabled = true;
            if (isPressed)
            {
                spriteRenderer.sprite = pressedSprite;
                FlickerRoutine ??= StartCoroutine(PressedAnim());
            }
            else
            {
                spriteRenderer.sprite = normalSprite;
            }
        }
    }

    private void OnDisable()
    {
        GameManager.Singleton.interact.performed -= OnMouseClick;
        StopAllCoroutines();
        PowerManager.Singleton.PowerOutage -= OnOutage;
        CamsManager.Singleton.OnCamFlip -= CamListener;
    }

    public void ButtonPressed()
    {
        isPressed = !isPressed;

        OfficeManager.Singleton.ButtonPressed(isLeft, isLight, isPressed);

        if (isPressed)
        {
            spriteRenderer.sprite = pressedSprite;
            FlickerRoutine ??= StartCoroutine(PressedAnim());
        }
        else
        {
            if (FlickerRoutine != null)
            {
                StopCoroutine(FlickerRoutine);
                FlickerRoutine = null;
            }

            spriteRenderer.sprite = normalSprite;
            if (isLight) OfficeManager.Singleton.DoorLightView(isLeft, false);
        }
    }

    public IEnumerator PressedAnim()
    {
        while (true)
        {
            WaitForSeconds waitTime = new(UnityEngine.Random.Range(0.3f, 1f));
            yield return waitTime;

            spriteRenderer.sprite = normalSprite;

            if (isLight) OfficeManager.Singleton.DoorLightView(isLeft, false);

            WaitForSeconds pause = new(UnityEngine.Random.Range(0.05f, 0.2f));
            yield return pause;

            spriteRenderer.sprite = pressedSprite;
            if (isLight) OfficeManager.Singleton.DoorLightView(isLeft, true);
        }
    }

    private void OnOutage()
    {
        enabled = false;
        GameManager.Singleton.interact.performed -= OnMouseClick;
        StopAllCoroutines();
        PowerManager.Singleton.PowerOutage -= OnOutage;
        CamsManager.Singleton.OnCamFlip -= CamListener;
    }
}
