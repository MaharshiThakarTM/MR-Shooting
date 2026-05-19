using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SnakeController : MonoBehaviour
{
    public UserInput UserInput;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 3f;
    [SerializeField] private float moveSpeedIncrement = 0.3f;

    [Header("Snake Body (Fixed / Inspector)")]
    [SerializeField] private List<Transform> body = new List<Transform>();

    [Header("Snake Head")]
    [SerializeField] private Transform head;

    [Header("Snake Body")]
    [SerializeField] private GameObject bodyPartPrefab;
    [SerializeField] private Transform bodyParent;

    [Header("Food")]
    [SerializeField] private GameObject foodPrefab;
    [SerializeField] private Transform foodParent;

    [Header("Range")]
    [SerializeField] private float foodXMin = -7f;
    [SerializeField] private float foodXMax = 7f;
    [SerializeField] private float foodYMin = -4f;
    [SerializeField] private float foodYMax = 4f;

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

    private Vector2 currentDir = Vector2.right;
    private Vector2 queuedDir = Vector2.right;
    private bool isPlaying = false;
    private GameObject activeFood;
    private int defaultTailCount;

    // Breadcrumb path the head has travelled (oldest → newest).
    private readonly List<Vector3> path = new List<Vector3>();

    // Indices in `path` where a teleport occurred.
    // A cut at index i means the segment between path[i-1] → path[i]
    // is a wall-wrap jump and must NOT be interpolated across.
    private HashSet<int> teleportCuts = new HashSet<int>();

    private const float MinPointSpacing = 0.01f;
    private const float Boundary = 10f;

    // -------------------------------------------------------------------------

    void Start()
    {
        defaultTailCount = body.Count;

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

        SpawnFood();
        RefreshPlayPauseIcon();

        path.Add(head.localPosition);
    }

    void Update()
    {
        if (!isPlaying) return;

        if (queuedDir != Vector2.zero && queuedDir != -currentDir)
            currentDir = queuedDir;

        head.localPosition += (Vector3)(currentDir * moveSpeed * Time.deltaTime);
        Vector3 pos = head.localPosition;
        pos.z = 0f;

        bool teleported = false;
        if (pos.x > Boundary) { pos.x = -Boundary; teleported = true; }
        else if (pos.x < -Boundary) { pos.x = Boundary; teleported = true; }
        if (pos.y > Boundary) { pos.y = -Boundary; teleported = true; }
        else if (pos.y < -Boundary) { pos.y = Boundary; teleported = true; }

        head.localPosition = pos;

        // Always add a breadcrumb on teleport (bypass MinPointSpacing)
        // so the cut is immediately stamped at the correct index.
        bool farEnough = Vector3.Distance(path[path.Count - 1], pos) >= MinPointSpacing;
        if (farEnough || teleported)
        {
            path.Add(pos);
            if (teleported)
                teleportCuts.Add(path.Count - 1); // cut lives at the NEW point's index
        }

        MoveBody();
        TrimPath();
    }

    // -------------------------------------------------------------------------
    // Body placement – arc-length based, teleport-cut aware
    // -------------------------------------------------------------------------

    void MoveBody()
    {
        if (body.Count == 0 || path.Count < 2) return;

        // Compute cumulative target distances for each body part:
        //   gap(i) = prevPart.scale.x * 0.5  +  body[i].scale.x * 0.5
        float[] targetDist = new float[body.Count];
        float cumulative = 0f;
        float prevScale = head.localScale.x;

        for (int i = 0; i < body.Count; i++)
        {
            cumulative += prevScale * 0.5f + body[i].localScale.x * 0.5f;
            targetDist[i] = cumulative;
            prevScale = body[i].localScale.x;
        }

        // Walk backwards along path, SKIPPING teleport-cut segments.
        // Body parts never interpolate through a wall-wrap gap; they
        // continue accumulating distance on the pre-teleport side of
        // the path instead.
        float traveled = 0f;
        int bodyIdx = 0;

        for (int p = path.Count - 1; p > 0 && bodyIdx < body.Count; p--)
        {
            // Teleport cut: skip this segment entirely (zero distance contribution)
            if (teleportCuts.Contains(p))
                continue;

            float segLen = Vector3.Distance(path[p], path[p - 1]);

            // Place every body part whose target falls inside this segment
            while (bodyIdx < body.Count && targetDist[bodyIdx] <= traveled + segLen)
            {
                float t = (segLen > 0f) ? (targetDist[bodyIdx] - traveled) / segLen : 0f;
                body[bodyIdx].localPosition = Vector3.Lerp(path[p], path[p - 1], t);
                bodyIdx++;
            }

            traveled += segLen;
        }

        // Parts beyond the recorded path length pile up at the oldest point
        while (bodyIdx < body.Count)
        {
            body[bodyIdx].localPosition = path[0];
            bodyIdx++;
        }
    }

    // -------------------------------------------------------------------------
    // Path maintenance
    // -------------------------------------------------------------------------

    void TrimPath()
    {
        if (body.Count == 0) return;

        // Total arc-length needed to reach the last body part
        float totalNeeded = 0f;
        float prevScale = head.localScale.x;
        for (int i = 0; i < body.Count; i++)
        {
            totalNeeded += prevScale * 0.5f + body[i].localScale.x * 0.5f;
            prevScale = body[i].localScale.x;
        }
        totalNeeded += 0.5f; // safety buffer

        // Walk backwards, accumulate non-cut arc-length only
        float accumulated = 0f;
        int keepFrom = 0;

        for (int p = path.Count - 1; p > 0; p--)
        {
            if (!teleportCuts.Contains(p))
                accumulated += Vector3.Distance(path[p], path[p - 1]);

            if (accumulated >= totalNeeded)
            {
                keepFrom = p - 1; // keep one extra as interpolation anchor
                break;
            }
        }

        if (keepFrom > 0)
        {
            // Rebuild teleportCuts with shifted indices, dropping stale ones
            var shifted = new HashSet<int>();
            foreach (int idx in teleportCuts)
                if (idx >= keepFrom)
                    shifted.Add(idx - keepFrom);

            teleportCuts = shifted;
            path.RemoveRange(0, keepFrom);
        }
    }

    public void RequestDirection(Vector2 dir)
    {
        if (dir == -currentDir) return;
        queuedDir = dir;
    }

    void SpawnFood()
    {
        Vector3 spawnPos = new Vector3(Random.Range(foodXMin, foodXMax), Random.Range(foodYMin, foodYMax), 0f);
        activeFood = Instantiate(foodPrefab, spawnPos, Quaternion.identity, foodParent);
        activeFood.transform.localPosition = spawnPos;
    }

    public void Eat(Collider other)
    {
        other.GetComponent<Food>().StopTween();
        Transform otherTransform = other.transform;
        otherTransform.SetParent(bodyParent);
        body.Insert(body.Count - defaultTailCount, other.transform);
        SetScale();
        SpawnFood();
        moveSpeed += moveSpeedIncrement;
    }

    void SetScale()
    {
        float headScale = head.localScale.x;
        float tailStartScale = body[body.Count - defaultTailCount].localScale.x;
        int separation = body.Count - defaultTailCount;

        for (int i = separation; i > 0; i--)
        {
            float value = tailStartScale + (((headScale - tailStartScale) * i) / (separation + 1));
            body[separation - i].localScale = Vector3.one * value;
        }
    }

    public void TogglePlayPause()
    {
        isPlaying = !isPlaying;
        RefreshPlayPauseIcon();
    }

    void RefreshPlayPauseIcon()
    {
        if (playPauseIcon != null)
            playPauseIcon.sprite = isPlaying ? pauseSprite : playSprite;
    }
}