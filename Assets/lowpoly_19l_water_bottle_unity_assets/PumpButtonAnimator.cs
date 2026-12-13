using UnityEngine;
using System.Collections;

// Attach this script to a controller object and assign the PumpButton node.
// Button pivot is at its base; press along local -Z.
public class PumpButtonAnimator : MonoBehaviour
{
    [SerializeField] private Transform pumpButton;
    [SerializeField, Min(0.001f)] private float pressDistance = 0.015f;
    [SerializeField, Min(0.01f)] private float duration = 0.12f;

    private Vector3 startLocalPosition;
    private Coroutine animationRoutine;

    private void Awake()
    {
        if (pumpButton != null) startLocalPosition = pumpButton.localPosition;
    }

    // Call Press() from an input event, UI button, or interaction system.
    public void Press()
    {
        if (pumpButton == null) return;
        if (animationRoutine != null) StopCoroutine(animationRoutine);
        animationRoutine = StartCoroutine(PressRoutine());
    }

    private IEnumerator PressRoutine()
    {
        yield return MoveButton(startLocalPosition - Vector3.up * pressDistance, duration);
        yield return MoveButton(startLocalPosition, duration);
        animationRoutine = null;
    }

    private IEnumerator MoveButton(Vector3 target, float time)
    {
        Vector3 from = pumpButton.localPosition;
        float elapsed = 0f;
        while (elapsed < time)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / time);
            t = t * t * (3f - 2f * t);
            pumpButton.localPosition = Vector3.LerpUnclamped(from, target, t);
            yield return null;
        }
        pumpButton.localPosition = target;
    }
}
