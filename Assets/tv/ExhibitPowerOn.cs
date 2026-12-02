using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(RawImage), typeof(VideoPlayer))]
public sealed class ExhibitPowerOn : MonoBehaviour
{
    [SerializeField, Min(0f), Tooltip("Set to 0 to play the intro to the end.")]
    private float revealAtSeconds = 0.42f;
    [SerializeField] private bool playOnPanelOpen = true;

#if UNITY_WEBGL && !UNITY_EDITOR
    private const string WebVideoFile = "come1.mp4";
#endif

    private RawImage overlay;
    private VideoPlayer player;
    private RenderTexture videoTexture;
    private bool playing;
    private bool firstFrameVisible;
    private float firstFrameDeadline;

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
        if (!isActiveAndEnabled || playing)
            return;

#if UNITY_WEBGL && !UNITY_EDITOR
        player.source = VideoSource.Url;
        player.url = Application.streamingAssetsPath + "/" + WebVideoFile;
        player.audioOutputMode = VideoAudioOutputMode.None;
#else
        if ((player.source == VideoSource.VideoClip && player.clip == null) ||
            (player.source == VideoSource.Url && string.IsNullOrWhiteSpace(player.url)))
        {
            Debug.LogWarning("Exhibit transition needs a Video Clip or URL.", this);
            return;
        }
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
            return;
        }

        player.renderMode = VideoRenderMode.RenderTexture;
        player.targetTexture = videoTexture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;

        overlay.texture = null;
        overlay.color = Color.black;
        overlay.enabled = true;
        firstFrameVisible = false;
        firstFrameDeadline = Time.realtimeSinceStartup + 10f;
        playing = true;
        player.Play();
    }

    private void Update()
    {
        if (!playing)
            return;

        if (!firstFrameVisible && (player.frame >= 0 || player.time > 0))
        {
            overlay.texture = videoTexture;
            overlay.color = Color.white;
            firstFrameVisible = true;
        }

        if (firstFrameVisible && revealAtSeconds > 0f && player.time >= revealAtSeconds)
            FinishTransition();
        else if (!firstFrameVisible && Time.realtimeSinceStartup >= firstFrameDeadline)
            FinishTransition();
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        FinishTransition();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Debug.LogWarning("Exhibit transition: " + message, this);
        FinishTransition();
    }

    private void FinishTransition()
    {
        playing = false;
        if (!HoldOverlay)
            ReleaseOverlay();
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
    }

    private void OnDestroy()
    {
        if (videoTexture == null)
            return;

        videoTexture.Release();
        Destroy(videoTexture);
    }
}

