using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(RectTransform), typeof(VideoPlayer))]
public sealed class PanelVideoPlayback : MonoBehaviour
{
    private const string DefaultVideoFileName = "Animation.webm";
    private const float VideoTimeout = 20f;

    [SerializeField] private ExhibitPowerOn intro;
    [Tooltip("Video filename in StreamingAssets for WebGL.")]
    [SerializeField] private string videoFileName = DefaultVideoFileName;
    [Tooltip("Optional video filename in StreamingAssets for Editor and desktop playback.")]
    [SerializeField] private string desktopVideoFileName;

    private CursorLockMode previousLock;
    private bool previousVisibility;
    private VideoPlayer player;
    private RawImage image;
    private RenderTexture videoTexture;
    private bool playbackStarted;
    private bool firstFrameReady;
    private bool failed;
    private bool closing;
    private float loadDeadline;

    private bool IntroFinished => intro == null || !intro.IsPlaying;

    private void Awake()
    {
        image = gameObject.AddComponent<RawImage>();
        image.enabled = false;
        image.raycastTarget = false;

        player = GetComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.waitForFirstFrame = true;
        player.skipOnDrop = false;
        player.source = VideoSource.Url;
        string fileName = string.IsNullOrWhiteSpace(videoFileName) ? DefaultVideoFileName : videoFileName.Trim();
#if UNITY_WEBGL && !UNITY_EDITOR
        player.audioOutputMode = VideoAudioOutputMode.None;
#else
        if (!string.IsNullOrWhiteSpace(desktopVideoFileName))
            fileName = desktopVideoFileName.Trim();
        player.audioOutputMode = VideoAudioOutputMode.Direct;
#endif
        player.url = Application.streamingAssetsPath + "/" + fileName;
        player.renderMode = VideoRenderMode.RenderTexture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
        player.prepareCompleted += OnPrepared;
        player.frameReady += OnFrameReady;
        player.errorReceived += OnVideoError;
    }

    private void OnEnable()
    {
        previousLock = Cursor.lockState;
        previousVisibility = Cursor.visible;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (player == null)
            return;

        if (intro != null)
            intro.HoldOverlay = true;

        loadDeadline = Time.realtimeSinceStartup + VideoTimeout;
        player.Prepare();
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (!isActiveAndEnabled || failed || closing)
            return;

        if (source.width == 0 || source.height == 0)
        {
            OnVideoError(source, "The prepared video has no frame dimensions.");
            return;
        }

        if (videoTexture == null)
        {
            videoTexture = new RenderTexture((int)source.width, (int)source.height, 0)
            {
                wrapMode = TextureWrapMode.Clamp
            };
        }

        if (!videoTexture.IsCreated() && !videoTexture.Create())
        {
            OnVideoError(source, "Could not create the video texture.");
            return;
        }

        source.targetTexture = videoTexture;
        image.texture = videoTexture;
    }

    private void OnFrameReady(VideoPlayer source, long frame)
    {
        if (!isActiveAndEnabled || failed || closing || !playbackStarted)
            return;

        source.sendFrameReadyEvents = false;
        firstFrameReady = true;
    }

    private void LateUpdate()
    {
        if (player == null || image.enabled || closing)
            return;

        if (!failed && !playbackStarted && player.targetTexture == null && Time.realtimeSinceStartup >= loadDeadline)
            OnVideoError(player, "The video did not finish preparing.");

        if (!IntroFinished)
            return;

        if (!failed && !playbackStarted)
        {
            if (player.targetTexture == null)
                return;

            playbackStarted = true;
            loadDeadline = Time.realtimeSinceStartup + VideoTimeout;
            player.sendFrameReadyEvents = true;
            player.Play();
        }

        if (!failed && !firstFrameReady)
        {
            if (player.isPlaying && (player.frame >= 0 || player.time > 0))
                OnFrameReady(player, player.frame);
            else if (Time.realtimeSinceStartup >= loadDeadline)
                OnVideoError(player, "The video did not produce a first frame.");
            else
                return;
        }

        image.enabled = firstFrameReady && !failed;
        if (intro != null && intro.HoldOverlay)
            intro.ReleaseOverlay();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        if (failed)
            return;

        failed = true;
        source.sendFrameReadyEvents = false;
        source.Stop();
        image.enabled = false;
        Debug.LogWarning($"Animation panel video: {message} ({source.url})", this);
    }

    public void PauseForClose()
    {
        closing = true;
        if (player != null && player.isPlaying)
            player.Pause();
    }

    private void OnDisable()
    {
        closing = false;
        if (player != null)
        {
            player.sendFrameReadyEvents = false;
            player.Stop();
            player.targetTexture = null;
            image.enabled = false;
            playbackStarted = false;
            firstFrameReady = false;
            failed = false;
        }

        if (intro != null && intro.HoldOverlay)
            intro.ReleaseOverlay();

        Cursor.lockState = previousLock;
        Cursor.visible = previousVisibility;
    }

    private void OnDestroy()
    {
        if (videoTexture == null)
            return;

        videoTexture.Release();
        Destroy(videoTexture);
    }
}
