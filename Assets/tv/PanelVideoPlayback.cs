using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(RectTransform), typeof(VideoPlayer))]
public sealed class PanelVideoPlayback : MonoBehaviour
{
    [SerializeField] private ExhibitPowerOn intro;
    [Tooltip("MP4 filename in StreamingAssets for WebGL playback.")]
    [SerializeField] private string videoFileName;

    private CursorLockMode previousLock;
    private bool previousVisibility;
    private VideoPlayer player;
    private RawImage image;
    private RenderTexture videoTexture;
    private bool firstFrameReady;
    private bool failed;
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
#if UNITY_WEBGL && !UNITY_EDITOR
        player.source = VideoSource.Url;
        player.url = Application.streamingAssetsPath + "/" + videoFileName;
        player.audioOutputMode = VideoAudioOutputMode.None;
#else
        player.audioOutputMode = VideoAudioOutputMode.Direct;
#endif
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

        loadDeadline = Time.realtimeSinceStartup + 10f;
        player.Prepare();
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (!isActiveAndEnabled || failed)
            return;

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
        SetAudioMuted(true);
        source.sendFrameReadyEvents = true;
        source.Play();
    }

    private void OnFrameReady(VideoPlayer source, long frame)
    {
        if (!isActiveAndEnabled || failed)
            return;

        source.Pause();
        source.sendFrameReadyEvents = false;
        firstFrameReady = true;
    }

    private void LateUpdate()
    {
        if (player == null || image.enabled)
            return;

#if UNITY_WEBGL && !UNITY_EDITOR
        // Some browsers advance playback before Unity reports a frame-ready event.
        if (!firstFrameReady && !failed && videoTexture != null && player.isPlaying && player.time > 0)
            OnFrameReady(player, player.frame);
#endif
        if (!failed && !firstFrameReady && Time.realtimeSinceStartup >= loadDeadline)
            OnVideoError(player, "The video did not produce a first frame.");

        if (!IntroFinished)
            return;

        if (firstFrameReady && !failed)
        {
            image.enabled = true;
            SetAudioMuted(false);
            player.Play();
        }
        else if (!failed)
        {
            return;
        }

        if (intro != null && intro.HoldOverlay)
            intro.ReleaseOverlay();
    }

    private void SetAudioMuted(bool muted)
    {
        if (player.audioOutputMode != VideoAudioOutputMode.Direct)
            return;

        for (ushort track = 0; track < player.audioTrackCount; track++)
            player.SetDirectAudioMute(track, muted);
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        failed = true;
        source.sendFrameReadyEvents = false;
        source.Stop();
        image.enabled = false;
        Debug.LogWarning("Animation panel video: " + message, this);
    }

    private void OnDisable()
    {
        if (player != null)
        {
            player.sendFrameReadyEvents = false;
            player.Stop();
            player.targetTexture = null;
            image.enabled = false;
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
