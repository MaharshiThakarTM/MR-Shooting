using UnityEngine;

public class Food : MonoBehaviour
{
    private Vector3 _startScale;
    private LTDescr _scaleTween;

    private void Start()
    {
        _startScale = transform.localScale;
        OssilateScale();
    }

    void OssilateScale()
    {
        _scaleTween = LeanTween.scale(gameObject, _startScale * 0.6f, 0.2f).setEaseInOutSine().setLoopPingPong();
    }

    public void StopTween()
    {
        if (_scaleTween != null)
        {
            LeanTween.cancel(_scaleTween.id);
            transform.localScale = _startScale;
        }
        GetComponent<Collider>().enabled = false; // prevent further collisions
    }

    private void OnDestroy()
    {
        if (_scaleTween != null)
        {
            LeanTween.cancel(_scaleTween.id);
        }
    }
}
