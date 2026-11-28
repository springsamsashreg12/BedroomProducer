using UnityEngine;

public class RoomCameraController : MonoBehaviour
{
    public float moveSpeed = 5f;
    public GameObject roomButtonsGroup;

    [SerializeField] private AudioSource roomMusic;

    private Vector3 defaultPosition;
    private Quaternion defaultRotation;
    private Transform currentTarget;

    void Start()
    {
        defaultPosition = transform.position;
        defaultRotation = transform.rotation;
    }

    void LateUpdate()
    {
        Vector3 targetPos = currentTarget != null ? currentTarget.position : defaultPosition;
        Quaternion targetRot = currentTarget != null ? currentTarget.rotation : defaultRotation;

        transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * moveSpeed);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Time.deltaTime * moveSpeed);
    }

    public void FocusOn(Transform targetPoint)
    {
        currentTarget = targetPoint;

        if (roomButtonsGroup != null)
            roomButtonsGroup.SetActive(false);
    }

    public void FocusOnPC(Transform targetPoint)
    {
        FocusOn(targetPoint);

        if (roomMusic != null)
            roomMusic.Pause();
    }

    public void ReturnToRoom()
    {
        currentTarget = null;

        if (roomButtonsGroup != null)
            roomButtonsGroup.SetActive(true);

        if (roomMusic != null)
            roomMusic.UnPause();
    }
}