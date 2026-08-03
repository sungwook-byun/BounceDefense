using UnityEngine;

public class AudioController : MonoBehaviour
{
    [SerializeField] private AudioSource bgmSource;
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip bgmClip;
    [SerializeField] private AudioClip shootClip;
    [SerializeField] private AudioClip normalHitClip;
    [SerializeField] private AudioClip fireHitClip;
    [SerializeField] private AudioClip iceHitClip;
    [SerializeField] private AudioClip clusterHitClip;
    [SerializeField] private AudioClip laserHitClip;
    [SerializeField] private AudioClip ghostHitClip;
    [SerializeField, Range(0f, 1f)] private float bgmVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

    private bool bgmEnabled = true;
    private bool sfxEnabled = true;

    private void Awake()
    {
        ApplyBgm();
        ApplySfx();
    }

    public void PlayBgm()
    {
        if (bgmSource == null || bgmClip == null)
        {
            return;
        }

        bgmSource.clip = bgmClip;
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;
        ApplyBgm();

        if (bgmSource.isPlaying == false)
        {
            bgmSource.Play();
        }
    }

    public void StopBgm()
    {
        if (bgmSource != null)
        {
            bgmSource.Stop();
        }
    }

    public void SetBgmEnabled(bool enabled)
    {
        bgmEnabled = enabled;
        ApplyBgm();
    }

    public void SetSfxEnabled(bool enabled)
    {
        sfxEnabled = enabled;
        ApplySfx();
    }

    public void PlayShoot()
    {
        PlaySfx(shootClip);
    }

    public void PlayBallHit(BallType ballType, bool isClusterPiece)
    {
        PlaySfx(GetHitClip(ballType, isClusterPiece));
    }

    public void PlaySfx(AudioClip clip)
    {
        if (clip == null || sfxSource == null || sfxEnabled == false)
        {
            return;
        }

        sfxSource.volume = sfxVolume;
        sfxSource.PlayOneShot(clip, sfxVolume);
    }

    private void ApplyBgm()
    {
        if (bgmSource != null)
        {
            bgmSource.mute = bgmEnabled == false;
        }
    }

    private void ApplySfx()
    {
        if (sfxSource == null)
        {
            return;
        }

        sfxSource.mute = sfxEnabled == false;

        if (sfxEnabled == false)
        {
            sfxSource.Stop();
        }
    }

    private AudioClip GetHitClip(BallType ballType, bool isClusterPiece)
    {
        if (isClusterPiece)
        {
            return clusterHitClip != null ? clusterHitClip : normalHitClip;
        }

        switch (ballType)
        {
            case BallType.Fire:
                return fireHitClip;
            case BallType.Ice:
                return iceHitClip;
            case BallType.Laser:
                return laserHitClip;
            case BallType.Ghost:
                return ghostHitClip;
            case BallType.Cluster:
                return clusterHitClip;
            default:
                return normalHitClip;
        }
    }
}
