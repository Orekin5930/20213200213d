using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

[RequireComponent(typeof(VideoPlayer))]
public sealed class TitleVideoIntro : MonoBehaviour
{
    [SerializeField] private GameObject titleScreen;
    [SerializeField] private RawImage videoImage;
    [SerializeField, Min(0f)] private float revealAtSeconds = 0.42f;

    private VideoPlayer player;
    private RenderTexture videoTexture;
    private float firstFrameDeadline;
    private bool waitingForFrame;

    private void Start()
    {
        player = GetComponent<VideoPlayer>();
        player.playOnAwake = false;
        player.Stop();

        if (titleScreen == null || titleScreen.transform.IsChildOf(transform))
        {
            Debug.LogError("Assign Title Screen outside the IntroVideo object.", this);
            return;
        }

        if (videoImage == null || !videoImage.transform.IsChildOf(transform))
        {
            Fail("Assign the child Raw Image to Video Image.");
            return;
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        player.source = VideoSource.Url;
        player.url = Application.streamingAssetsPath + "/come1.mp4";
        player.audioOutputMode = VideoAudioOutputMode.None;
#else
        player.source = VideoSource.VideoClip;
        VideoClip clip = player.clip;
        if (clip == null || clip.width == 0 || clip.height == 0)
        {
            Fail("Assign a valid Video Clip on the Video Player.");
            return;
        }
#endif

        player.renderMode = VideoRenderMode.RenderTexture;
        player.aspectRatio = VideoAspectRatio.FitInside;
        player.isLooping = false;
        player.waitForFirstFrame = true;
        player.prepareCompleted += OnPrepared;
        player.loopPointReached += OnVideoFinished;
        player.errorReceived += OnVideoError;

        videoImage.enabled = false;
        titleScreen.SetActive(false);
        firstFrameDeadline = Time.realtimeSinceStartup + 10f;
        waitingForFrame = true;
        player.Prepare();
    }

    private void OnPrepared(VideoPlayer source)
    {
        if (source.width == 0 || source.height == 0)
        {
            Fail("The video has no valid dimensions.");
            return;
        }

        AspectRatioFitter fitter = videoImage.GetComponent<AspectRatioFitter>();
        if (fitter == null)
            fitter = videoImage.gameObject.AddComponent<AspectRatioFitter>();

        fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        fitter.aspectRatio = (float)source.width / source.height;
        videoImage.color = Color.white;

        videoTexture = new RenderTexture((int)source.width, (int)source.height, 0);
        videoTexture.wrapMode = TextureWrapMode.Clamp;
        if (!videoTexture.Create())
        {
            Fail("Could not create the video Render Texture.");
            return;
        }

        source.targetTexture = videoTexture;
        videoImage.texture = videoTexture;
        source.Play();
    }

    private void Update()
    {
        if (waitingForFrame && videoTexture != null && (player.frame >= 0 || player.time > 0))
        {
            videoImage.enabled = true;
            waitingForFrame = false;
        }
        else if (waitingForFrame && Time.realtimeSinceStartup >= firstFrameDeadline)
        {
            Fail("The video did not produce a first frame.");
            return;
        }

        if (!waitingForFrame && player.time >= revealAtSeconds)
            ShowTitle();
    }

    private void OnVideoFinished(VideoPlayer source)
    {
        ShowTitle();
    }

    private void OnVideoError(VideoPlayer source, string message)
    {
        Fail(message);
    }

    private void Fail(string message)
    {
        Debug.LogWarning("Title video: " + message, this);
        ShowTitle();
    }

    private void ShowTitle()
    {
        titleScreen.SetActive(true);
        gameObject.SetActive(false);
    }

    private void OnDisable()
    {
        waitingForFrame = false;

        if (player != null)
        {
            player.prepareCompleted -= OnPrepared;
            player.loopPointReached -= OnVideoFinished;
            player.errorReceived -= OnVideoError;
            player.Stop();
            if (player.targetTexture == videoTexture)
                player.targetTexture = null;
        }

        if (videoTexture == null)
            return;

        if (videoImage != null && videoImage.texture == videoTexture)
            videoImage.texture = null;

        videoTexture.Release();
        Destroy(videoTexture);
        videoTexture = null;
    }
}

