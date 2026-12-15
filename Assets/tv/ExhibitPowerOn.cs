using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(RawImage), typeof(VideoPlayer))]
public sealed class ExhibitPowerOn : MonoBehaviour
{
    private const float CloseRevealTime = 0.15f;

    [SerializeField, Min(0f), Tooltip("Set to 0 to play the intro to the end.")]
    private float revealAtSeconds = 0.42f;
    [SerializeField] private bool playOnPanelOpen = true;

    private RawImage overlay;
    private VideoPlayer player;
    private RenderTexture videoTexture;
    private bool playing;
    private bool firstFrameVisible;
    private float firstFrameDeadline;
    private Action onCloseCompleted;

    public bool IsPlaying => playing;
    public bool HoldOverlay { get; set; }

    private void Awake()
    {
        overlay = GetComponent<RawImage>();
        player = GetComponent<VideoPlayer>();
        player.playOnAwake = false;
        overlay.raycastTarget = false;
        overlay.enabled = false;
    }

    private void OnEnable()
    {
        player.loopPointReached += OnVideoFinished;
        player.errorReceived += OnVideoError;

        if (playOnPanelOpen)
            PlayTransition();
    }

    // Can also be called by an existing interaction that shows the panel.
    public void PlayTransition()
    {
        if (!isActiveAndEnabled || playing || onCloseCompleted != null)
            return;

        StartVideo(false);
    }

    public bool PlayClosingTransition(Action onCompleted)
    {
        if (!isActiveAndEnabled || onCompleted == null || onCloseCompleted != null)
            return false;

        ReleaseOverlay();
        onCloseCompleted = onCompleted;
        if (StartVideo(true))
            return true;

        onCloseCompleted = null;
        return false;
    }

    private bool StartVideo(bool closing)
    {
        string videoName = closing ? "come12" : "come1";
        player.source = VideoSource.Url;
#if UNITY_WEBGL && !UNITY_EDITOR
        player.url = Application.streamingAssetsPath + "/" + videoName + ".webm";
        player.audioOutputMode = VideoAudioOutputMode.None;
#else
        player.url = Application.streamingAssetsPath + "/" + videoName + ".mp4";
#endif

        if (videoTexture == null)
        {
            videoTexture = new RenderTexture(1280, 720, 0)
            {
                wrapMode = TextureWrapMode.Clamp
            };
        }

        if (!videoTexture.IsCreated() && !videoTexture.Create())
        {
            Debug.LogWarning("Could not create the exhibit video texture.", this);
            return false;
        }

        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = videoTexture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

        overlay.texture = null;
        overlay.color = Color.black;
        overlay.enabled = !closing;
        firstFrameVisible = false;
        firstFrameDeadline = Time.realtimeSinceStartup + (closing ? 2f : 10f);
        playing = true;
        player.Play();
        return true;
    }

    private void Update()
    {
        if (!playing)
            return;

        if (!firstFrameVisible && (player.frame >= 0 || player.time > 0))
        {
            overlay.texture = videoTexture;
            overlay.color = Color.white;
            overlay.enabled = true;
            firstFrameVisible = true;
        }

        bool closing = onCloseCompleted != null;
        float revealTime = closing ? CloseRevealTime : revealAtSeconds;
        if (firstFrameVisible && revealTime > 0f && player.time >= revealTime)
            FinishTransition();
        else if ((!firstFrameVisible || closing) && Time.realtimeSinceStartup >= firstFrameDeadline)
            FinishTransition();
    }

    private void FinishClosing()
    {
        Action closeCompleted = onCloseCompleted;
        onCloseCompleted = null;
        closeCompleted?.Invoke();
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        if (playing)
            FinishTransition();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        if (!playing)
            return;

        Debug.LogWarning("Exhibit transition: " + message, this);
        FinishTransition();
    }

    private void FinishTransition()
    {
        playing = false;
        if (!HoldOverlay)
            ReleaseOverlay();
        FinishClosing();
    }

    public void ReleaseOverlay()
    {
        HoldOverlay = false;
        playing = false;
        overlay.enabled = false;
        overlay.texture = null;
        player.Stop();
        if (player.targetTexture == videoTexture)
            player.targetTexture = null;
    }

    private void OnDisable()
    {
        player.loopPointReached -= OnVideoFinished;
        player.errorReceived -= OnVideoError;
        ReleaseOverlay();
        FinishClosing();
    }

    private void OnDestroy()
    {
        if (videoTexture == null)
            return;

        videoTexture.Release();
        Destroy(videoTexture);
    }
}

