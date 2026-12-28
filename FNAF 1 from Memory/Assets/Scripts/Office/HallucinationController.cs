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
            Debug.Log("Hallucination is being activated.");
            box.style.display = DisplayStyle.Flex;
            float time = Random.Range(1f, 3f);

            FaceCoroutine ??= StartCoroutine(FaceRoutine());
            ItsMeGroup();

            yield return new WaitForSeconds(time);
        }

        if (FaceCoroutine != null)
        {
            StopCoroutine(FaceCoroutine);
            FaceCoroutine = null;
        }

        RemoveItsMe();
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

    private void ItsMeGroup()
    {
        if (itsMeBox.childCount > 0)
        {
            itsMeBox.Clear();
        }

        int count = Random.Range(1, 5);

        for (int i = 0; i < count; i++)
        {
            StartCoroutine(ItsMe());
        }
    }

    private void RemoveItsMe()
    {
        StopCoroutine(ItsMe());
        itsMeBox.Clear();
    }

    private IEnumerator ItsMe()
    {
        var asset = itsMeAsset.Instantiate();
        ItsMeElement element = asset.Q<ItsMeElement>();
        TextElement text = element.Q<TextElement>(); 

        if (element != null && text != null)
        {
            element.style.display = DisplayStyle.None;

            int fontSize = Random.Range(20, 45);
            text.style.fontSize = fontSize;

            float x = Random.Range(0f, maxX);
            float y = Random.Range(0f, maxY);

            element.style.left = x;
            element.style.top = y;

            itsMeBox.Add(element);

            float startTime = Random.Range(0f, 1f);
            yield return new WaitForSeconds(startTime);

            element.style.display = DisplayStyle.Flex;

            int flicker = Random.Range(0, 5);

            for (int i = 0; i < flicker; i++)
            {
                float flickerWait = Random.Range(0.01f, 0.5f);
                yield return new WaitForSeconds(flickerWait);

                element.style.display = DisplayStyle.None;

                float onWait = Random.Range(0.01f, 0.3f);
                yield return new WaitForSeconds(onWait);

                element.style.display = DisplayStyle.Flex;
            }

            float lastWait = Random.Range(0.0f, 0.5f);
            yield return new WaitForSeconds(lastWait);
        }
    }

    private void OnDisable()
    {
        StopAllCoroutines();
    }
}
