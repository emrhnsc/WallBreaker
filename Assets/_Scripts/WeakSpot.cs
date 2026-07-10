using UnityEngine;

public class WeakSpot : MonoBehaviour
{
    [Header("Settings")]
    [SerializeField] private float perfectHitThreshold = 0.15f;
    [SerializeField] private bool isMoving = false;
    [SerializeField] private float moveSpeed = 2f;
    [SerializeField] private float moveRange = 1f;

    private float localStartX;
    private int moveDir = 1;

    private void Start()
    {
        localStartX = transform.localPosition.x;
    }

    private void Update()
    {
        if (isMoving)
        {
            float step = moveSpeed * (TimeManager.Instance != null ? TimeManager.Instance.TimeScale : 1f) * Time.deltaTime;
            transform.Translate(Vector3.right * moveDir * step, Space.Self);

            if (transform.localPosition.x >= localStartX + moveRange)
            {
                transform.localPosition = new Vector3(localStartX + moveRange, transform.localPosition.y, transform.localPosition.z);
                moveDir = -1;
            }
            else if (transform.localPosition.x <= localStartX - moveRange)
            {
                transform.localPosition = new Vector3(localStartX - moveRange, transform.localPosition.y, transform.localPosition.z);
                moveDir = 1;
            }
        }
    }

    public void Setup(bool moving, float speed, float range)
    {
        isMoving = moving;
        moveSpeed = speed;
        moveRange = range;
        localStartX = transform.localPosition.x;
    }

    public bool CheckIfPerfect(float hitX)
    {
        float distance = Mathf.Abs(hitX - transform.position.x);
        return distance <= perfectHitThreshold;
    }
}
