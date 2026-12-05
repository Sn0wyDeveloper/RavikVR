using UnityEngine;

public class BoomboxPulse : MonoBehaviour
{
    public enum Mode { Bass, Loudness }

    [Header("Audio")]
    [Tooltip("The AudioSource to react to.")]
    public AudioSource audioSource;
    [Tooltip("Bass = woofer-style thump. Loudness = overall volume (RMS).")]
    public Mode mode = Mode.Bass;
    [Tooltip("Number of low-frequency FFT bins used in Bass mode (each bin is roughly 90 Hz at 48 kHz).")]
    [Range(1, 16)] public int bassBins = 3;

    [Header("Scaling")]
    [Tooltip("Scale multiplier when the audio is silent.")]
    public float minScale = 1f;
    [Tooltip("Scale multiplier at peak audio level.")]
    public float maxScale = 1.3f;
    [Tooltip("Which axes pulse. 1 = full effect, 0 = unchanged. Use (1,1,0) for a flat speaker face.")]
    public Vector3 axisMask = Vector3.one;

    [Header("Response")]
    [Tooltip("Boosts the audio level before it is mapped to scale.")]
    public float sensitivity = 10f;
    [Tooltip("How fast the scale grows on a beat (higher = snappier).")]
    public float attackSpeed = 40f;
    [Tooltip("How fast the scale shrinks after a beat (lower = floatier).")]
    public float releaseSpeed = 8f;

    private const int SampleCount = 256;    private readonly float[] samples = new float[SampleCount];
    private readonly float[] spectrum = new float[SampleCount];
    private Vector3 baseScale;
    private float smoothedLevel;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (audioSource == null) return;

        float target = Mathf.Clamp01(GetLevel() * sensitivity);

        float speed = target > smoothedLevel ? attackSpeed : releaseSpeed;
        smoothedLevel = Mathf.Lerp(smoothedLevel, target, 1f - Mathf.Exp(-speed * Time.deltaTime));

        float multiplier = Mathf.Lerp(minScale, maxScale, smoothedLevel);

        transform.localScale = new Vector3(
            baseScale.x * Mathf.Lerp(1f, multiplier, axisMask.x),
            baseScale.y * Mathf.Lerp(1f, multiplier, axisMask.y),
            baseScale.z * Mathf.Lerp(1f, multiplier, axisMask.z));
    }

    private float GetLevel()
    {
        if (mode == Mode.Loudness)
        {
            audioSource.GetOutputData(samples, 0);
            float sum = 0f;
            for (int i = 0; i < SampleCount; i++) sum += samples[i] * samples[i];
            return Mathf.Sqrt(sum / SampleCount);        }

        audioSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
        float bass = 0f;
        int bins = Mathf.Min(bassBins, SampleCount);
        for (int i = 0; i < bins; i++) bass += spectrum[i];
        return bass;
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
    }
}
