using Photon.Pun;
using Photon.Voice.Unity;
using UnityEngine;

[RequireComponent(typeof(PhotonView))]
public class Speak_Blend : MonoBehaviourPunCallbacks, IPunObservable
{
    [SerializeField] private Recorder _voiceRecorder;
    [SerializeField] private SkinnedMeshRenderer FaceRenderer;
    [SerializeField] [Range(0.01f, 1f)] public float activationThreshold = 0.15f;
    [SerializeField] [Range(0f, 100f)] public float speakingBlendValue = 100f;
    [SerializeField] private int blendShapeIndex = 0;

    private bool isSpeaking;
    private float current_blend;
    private float smoothtime_ = 0.1f;
    private float blendSmoothV_;

    private void Start()
    {
        if (FaceRenderer == null)
        {
            enabled = false;
            return;
        }

        if (_voiceRecorder == null)
        {
            _voiceRecorder = FindObjectOfType<Recorder>();
            if (_voiceRecorder == null)
            {
                enabled = false;
                return;
            }
        }

        FaceRenderer.SetBlendShapeWeight(blendShapeIndex, 0);
    }

    private void Update()
    {
        if (!photonView.IsMine) return;

        bool voiceActive = _voiceRecorder != null && _voiceRecorder.IsCurrentlyTransmitting && _voiceRecorder.LevelMeter.CurrentAvgAmp >= activationThreshold;

        float targetWeight = voiceActive ? speakingBlendValue : 0f;
        current_blend = Mathf.SmoothDamp(
            current_blend,
            targetWeight,
            ref blendSmoothV_,
            smoothtime_
        );

        FaceRenderer.SetBlendShapeWeight(blendShapeIndex, current_blend);
        isSpeaking = voiceActive;
    }

    private void OnDisable()
    {
        if (FaceRenderer != null && photonView.IsMine)
        {
            FaceRenderer.SetBlendShapeWeight(blendShapeIndex, 0);
        }
    }

    public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
    {
        if (stream.IsWriting)
        {
            stream.SendNext(isSpeaking);
            stream.SendNext(current_blend);
        }
        else
        {
            bool receivedSpeakingState = (bool)stream.ReceiveNext();
            float receivedBlendWeight = (float)stream.ReceiveNext();

            if (!photonView.IsMine)
            {
                isSpeaking = receivedSpeakingState;
                current_blend = receivedBlendWeight;
                FaceRenderer.SetBlendShapeWeight(blendShapeIndex, current_blend);
            }
        }
    }
}
