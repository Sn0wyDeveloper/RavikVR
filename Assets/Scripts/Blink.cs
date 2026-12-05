
using System.Collections;
using UnityEngine;

public class Blink : MonoBehaviour
{
    [Header("Blend Shape")]
    [SerializeField] private SkinnedMeshRenderer faceMesh;
    [SerializeField] private string blinkShapeName = "blink";

    [Header("Blink Timing")]
    [SerializeField] private float minBlinkInterval = 2.5f;
    [SerializeField] private float maxBlinkInterval = 6f;

    [Header("Blink Animation")]
    [SerializeField] private float blinkCloseTime = 0.06f;
    [SerializeField] private float blinkHoldTime = 0.03f;
    [SerializeField] private float blinkOpenTime = 0.09f;

    private int blinkShapeIndex = -1;
    private Coroutine blinkRoutine;

    private void Awake()
    {
        if (faceMesh == null)
            faceMesh = GetComponentInChildren<SkinnedMeshRenderer>();

        if (faceMesh == null)
        {
            Debug.LogWarning(
                "Blink: No SkinnedMeshRenderer found.", this);
            enabled = false;
            return;
        }

        if (faceMesh.sharedMesh == null)
        {
            Debug.LogWarning(
                "Blink: SkinnedMeshRenderer has no mesh.", this);
            enabled = false;
            return;
        }

        blinkShapeIndex =
            faceMesh.sharedMesh.GetBlendShapeIndex(blinkShapeName);

        if (blinkShapeIndex < 0)
        {
            Debug.LogWarning(
                $"Blink: Blend shape '{blinkShapeName}' not found.",
                this);
            enabled = false;
        }
    }

    private void OnEnable()
    {
        Debug.Log("Blink: OnEnable called. Index = " + blinkShapeIndex);

        if (blinkShapeIndex >= 0 && faceMesh != null)
        {
            faceMesh.SetBlendShapeWeight(blinkShapeIndex, 0f);
            blinkRoutine = StartCoroutine(BlinkLoop());
        }
    }

    private void OnDisable()
    {
        if (blinkRoutine != null)
        {
            StopCoroutine(blinkRoutine);
            blinkRoutine = null;
        }
    }

    private IEnumerator BlinkLoop()
    {
        while (true)
        {
            float waitTime = Random.Range(
                minBlinkInterval, maxBlinkInterval);

            yield return new WaitForSeconds(waitTime);

            Debug.Log("Blink: Blink triggered.");

            yield return BlinkOnce();

            // Occasionally do a quick second blink.
            if (Random.value < 0.05f)
            {
                yield return new WaitForSeconds(0.12f);
                yield return BlinkOnce();
            }
        }
    }

    private IEnumerator BlinkOnce()
    {
        yield return AnimateBlink(
            0f, 100f, blinkCloseTime);

        faceMesh.SetBlendShapeWeight(blinkShapeIndex, 100f);

        yield return new WaitForSeconds(blinkHoldTime);

        yield return AnimateBlink(
            100f, 0f, blinkOpenTime);
    }

    private IEnumerator AnimateBlink(
        float from, float to, float duration)
    {
        if (duration <= 0f)
        {
            faceMesh.SetBlendShapeWeight(blinkShapeIndex, to);
            yield break;
        }

        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;

            float t = Mathf.Clamp01(elapsed / duration);
            t = t * t * (3f - 2f * t);

            faceMesh.SetBlendShapeWeight(
                blinkShapeIndex,
                Mathf.Lerp(from, to, t));

            yield return null;
        }

        faceMesh.SetBlendShapeWeight(blinkShapeIndex, to);
    }
}
