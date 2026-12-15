using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UIElements;

public class HallucinationController : MonoBehaviour
{
    private Box box;
    private float maxX;
    private float maxY;
    private Image faceImg;
    private Box itsMeBox;

    [SerializeField]
    VisualTreeAsset itsMeAsset;
    // set 0 as freddy to be favored?
    [SerializeField]
    Sprite[] faceArr;

    Coroutine FaceCoroutine;
    Coroutine ItsMeCoroutine;

    public void Init(Box container, Image faceImg, Box itsMeContainer)
    {
        box = container;
        this.faceImg = faceImg;
        itsMeBox = itsMeContainer;

        maxX = box.contentRect.width;
        maxY = box.contentRect.height;

        box.style.display = DisplayStyle.None;
    }

    public IEnumerator ToggleHallucination(bool setOn)
    {
        if (setOn)
        {
            box.style.display = DisplayStyle.Flex;
            float time = Random.Range(1f, 3f);

            FaceCoroutine ??= StartCoroutine(FaceRoutine());
            ItsMeCoroutine ??= StartCoroutine(ItsMeGroup());

            yield return new WaitForSeconds(time);
        }

        if (FaceCoroutine != null)
        {
            StopCoroutine(FaceCoroutine);
            FaceCoroutine = null;
        }

        if (ItsMeCoroutine != null)
        {
            StopCoroutine(ItsMeCoroutine);
            ItsMeCoroutine = null;
        }

        box.style.display = DisplayStyle.None;
    }

    // randomly pick different locations for the its me, and decide cycle of glitches. will add other variations of freddy ? to make him seem more likely. this will eventually include noises
    public IEnumerator FaceRoutine()
    {
        while (true)
        {
            float animTime = Random.Range(0.1f, 0.4f);
            int face = Random.Range(0, faceArr.Length);

            faceImg.sprite = faceArr[face];
            yield return new WaitForSeconds(animTime);
        }
    }

    private IEnumerator ItsMeGroup()
    {
        while (true)
        {
            int count = Random.Range(1, 5);

            for (int i = 0; i < count; i++)
            {
                StartCoroutine(ItsMe());
            }
        }
        yield return null;
    }

    private IEnumerator ItsMe()
    {
        var asset = itsMeAsset.Instantiate();
        ItsMeElement element = asset.Q<ItsMeElement>();
        TextElement text = element.Q<TextElement>(); 

        if (element != null && text != null)
        {
            element.style.display = DisplayStyle.None;

            int fontSize = Random.Range(15, 25);
            text.style.fontSize = fontSize;

            float x = Random.Range(0f, maxX);
            float y = Random.Range(0f, maxY);

            element.style.left = x;
            element.style.top = y;

            float startTime = Random.Range(0f, 1f);
            yield return new WaitForSeconds(startTime);

            element.style.display = DisplayStyle.Flex;

            int flicker = Random.Range(0, 5);

            for (int i = 0; i < flicker; i++)
            {
                float flickerWait = Random.Range(0f, 0.5f);
            }
        }

    }
}
