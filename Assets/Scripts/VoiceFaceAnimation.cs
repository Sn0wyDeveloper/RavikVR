
using UnityEngine;
using Photon.Voice.Unity;

public class VoiceFaceAnimation : MonoBehaviour
{
    [Header("References")]
    public SkinnedMeshRenderer face;
    public Recorder recorder;

    [Header("Blend Shape Names")]
    public string mouthShape = "mouth_open";
    public string browsShape = "brows";

    [Header("Mouth Animation")]
    [Range(1f, 100f)]
    public float sensitivity = 25f;

    [Range(0f, 100f)]
    public float maxMouthWeight = 75f;

    [Header("Eyebrow Animation")]
    [Range(0f, 100f)]
    public float maxBrowsWeight = 35f;

    [Header("Smoothing")]
    public float smoothSpeed = 12f;

    private int mouthIndex = -1;
    private int browsIndex = -1;

    private float mouthWeight;
    private float browsWeight;

    private void Start()
    {
        if (face == null)
            face = GetComponentInChildren<SkinnedMeshRenderer>();

        if (face == null || face.sharedMesh == null)
        {
            Debug.LogError(
                "PhotonVoiceFaceAnimation: Face renderer or mesh not found.",
                this
            );

            enabled = false;
            return;
        }

        mouthIndex = face.sharedMesh.GetBlendShapeIndex(mouthShape);
        browsIndex = face.sharedMesh.GetBlendShapeIndex(browsShape);

        if (mouthIndex < 0)
            Debug.LogWarning("Blend shape not found: " + mouthShape, this);

        if (browsIndex < 0)
            Debug.LogWarning("Blend shape not found: " + browsShape, this);

        if (recorder == null)
            recorder = FindFirstObjectByType<Recorder>();

        if (recorder == null)
        {
            Debug.LogError(
                "PhotonVoiceFaceAnimation: No Photon Voice Recorder found.",
                this
            );
        }
    }


private void Update()
{
    float amplitude = 0f;

    if (recorder != null && recorder.LevelMeter != null)
        amplitude = recorder.LevelMeter.CurrentAvgAmp;

    float noiseFloor = 0.002f;

    float sensitivity = 2000f;

    float voice = Mathf.Clamp01(
        Mathf.Max(0f, amplitude - noiseFloor) * sensitivity
    );

    voice = Mathf.Pow(voice, 0.65f);

    float targetMouth = voice * maxMouthWeight;
    float targetBrows = voice * maxBrowsWeight;

    mouthWeight = Mathf.Lerp(
        mouthWeight,
        targetMouth,
        Time.deltaTime * smoothSpeed
    );

    browsWeight = Mathf.Lerp(
        browsWeight,
        targetBrows,
        Time.deltaTime * smoothSpeed
    );

    if (face != null)
    {
        if (mouthIndex >= 0)
            face.SetBlendShapeWeight(mouthIndex, mouthWeight);

        if (browsIndex >= 0)
            face.SetBlendShapeWeight(browsIndex, browsWeight);
    }
}

}
