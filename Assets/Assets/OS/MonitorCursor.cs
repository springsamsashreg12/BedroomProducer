using UnityEngine;
using UnityEngine.EventSystems;

public class MonitorCursor : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public Texture2D pcCursor;
    public float maxDistance = 3f;

    private bool isHovered = false;

    void Update()
    {
        if (isHovered)
        {
            float dist = Vector3.Distance(Camera.main.transform.position, transform.position);
            if (dist <= maxDistance)
                Cursor.SetCursor(pcCursor, Vector2.zero, CursorMode.Auto);
            else
                Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        Cursor.SetCursor(null, Vector2.zero, CursorMode.Auto);
    }
}
