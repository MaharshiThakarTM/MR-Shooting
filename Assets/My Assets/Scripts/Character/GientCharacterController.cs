using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class Gient : MonoBehaviour
{
    public UserInput UserInput;
    public StarterAssets.StarterAssetsInputs Inputs;

    [Header("Direction UI Buttons")]
    [SerializeField] private Button btnUp;
    [SerializeField] private Button btnDown;
    [SerializeField] private Button btnLeft;
    [SerializeField] private Button btnRight;

    [Header("Play / Pause")]
    [SerializeField] private Button playPauseButton;
    [SerializeField] private Sprite playSprite;
    [SerializeField] private Sprite pauseSprite;
    [SerializeField] private Image playPauseIcon;

    private Vector2 moveInput = Vector2.zero;
    private Vector2 currentDir = Vector2.right;
    private Vector2 queuedDir = Vector2.right;
    private bool isPlaying = false;

    private void Start()
    {
        if (btnUp) btnUp.onClick.AddListener(() => RequestDirection(Vector2.up));
        if (btnDown) btnDown.onClick.AddListener(() => RequestDirection(Vector2.down));
        if (btnLeft) btnLeft.onClick.AddListener(() => RequestDirection(Vector2.left));
        if (btnRight) btnRight.onClick.AddListener(() => RequestDirection(Vector2.right));
        if (playPauseButton) playPauseButton.onClick.AddListener(TogglePlayPause);

        UserInput.SwipeForward += () => RequestDirection(Vector2.up);
        UserInput.SwipeBackward += () => RequestDirection(Vector2.down);
        UserInput.SwipeLeft += () => RequestDirection(Vector2.left);
        UserInput.SwipeRight += () => RequestDirection(Vector2.right);
        UserInput.ThumbTap += () => TogglePlayPause();
    }

    public void RequestDirection(Vector2 dir)
    {
        if (dir == -currentDir) return;
        queuedDir = dir;
        Inputs.MoveInput(queuedDir);
    }

    public void TogglePlayPause()
    {
        if (isPlaying)
        {
            queuedDir = Vector2.zero;
            Inputs.MoveInput(queuedDir);
        }
        isPlaying = !isPlaying;
        RefreshPlayPauseIcon();
    }

    void RefreshPlayPauseIcon()
    {
        if (playPauseIcon != null)
            playPauseIcon.sprite = isPlaying ? pauseSprite : playSprite;
    }
}