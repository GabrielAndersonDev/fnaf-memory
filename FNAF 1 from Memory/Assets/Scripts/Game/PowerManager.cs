using System;
using UnityEngine;

public class PowerManager : MonoBehaviour
{
    public static PowerManager Singleton { get; private set; }

    private float PowerFloat;
    private int foxyHitMult;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField]
    private float drainRate;

    [SerializeField]
    private float drainIncrease;
    private int inUseCount;

    private int PowerInt;
    public event Action<int> Power;
    public event Action PowerOutage;
    private bool isOutage;

    private bool isNightStarted = false;

    private void Awake()
    {
        if (Singleton != null && Singleton != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        else
        {
            Singleton = this;
        }
    }

    public void BeginPowerManager()
    {
        Debug.Log("Power Manager started.");
        foxyHitMult = 1;
        PowerFloat = 100f;
        inUseCount = 0;
        isOutage = false;

        AssignInUseChange();

        isNightStarted = true;
    }

    // Update is called once per frame
    void Update()
    {
        if (!isNightStarted)
        {
            return;
        }

        if (GameManager.Singleton.isGameOver)
        {
            return;
        }

        if (PowerFloat > 0f)
        {
            if (isOutage)
            {
                return;
            }

            PowerFloat -= (drainRate + (drainIncrease * inUseCount)) * Time.deltaTime;
            PowerFloat = Mathf.Max(0f, PowerFloat);
        }
        else
        {
            isOutage = true;
            PowerOutage.Invoke();
        }

        int rounded = (int)Math.Ceiling(PowerFloat);

        if (rounded != PowerInt)
        {
            PowerInt = rounded;
            Power.Invoke(PowerInt);
        }
    }

    private void AssignInUseChange()
    {
        OfficeManager.Singleton.BtnPressed += OnBtnPress;
        CamsManager.Singleton.OnCamFlip += InUseChange;
        GameManager.Singleton.KillPlayer += OnGameEnd;
        GameManager.Singleton.NightWin += OnGameEnd;
    }

    private void OnDisable()
    {
        OfficeManager.Singleton.BtnPressed -= OnBtnPress;
        CamsManager.Singleton.OnCamFlip -= InUseChange;
        GameManager.Singleton.KillPlayer -= OnGameEnd;
        GameManager.Singleton.NightWin -= OnGameEnd;
    }

    private void InUseChange(bool isPressed)
    {
        if (isPressed)
        {
            inUseCount++;
        }
        else
        {
            if (inUseCount == 0)
            {
                Debug.LogError("PowerManager: inUseCount is already 0, trying to remove another source.");
                Debug.Break();
            }

            inUseCount--;
        }

        Debug.Log("InUseCount is: " + inUseCount);
    }

    private void OnBtnPress(bool isLeft, bool isLight, bool isPressed)
    {
        InUseChange(isPressed);
    }

    public void FoxyAttack()
    {
        PowerFloat -= (7 * foxyHitMult);
        foxyHitMult++;
        PowerFloat = Mathf.Max(0f, PowerFloat);
    }

    private void OnGameEnd()
    {
        OfficeManager.Singleton.BtnPressed -= OnBtnPress;
        CamsManager.Singleton.OnCamFlip -= InUseChange;
        GameManager.Singleton.KillPlayer -= OnGameEnd;
        GameManager.Singleton.NightWin -= OnGameEnd;
    }
}
