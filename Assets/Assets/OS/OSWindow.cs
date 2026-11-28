using UnityEngine;
using UnityEngine.EventSystems;

public class OSWindow : MonoBehaviour, IPointerDownHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Ограничения размера окна")]
    public Vector2 minSize = new Vector2(300f, 200f);
    public Vector2 maxSize = new Vector2(1400f, 900f);

    [SerializeField] private RectTransform titleBar;

    private RectTransform windowRect;
    private RectTransform parentRect;
    private Transform resizeHandle;

    private bool canDrag;
    private bool isResizing;
    private Vector2 offset;
    private Vector2 startSize;
    private Vector2 startPointerPosition;

    private void Awake()
    {
        windowRect = GetComponent<RectTransform>();
        parentRect = transform.parent as RectTransform;
        resizeHandle = transform.Find("ResizeHandle");
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        transform.SetAsLastSibling();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        canDrag = false;

        if (parentRect == null ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.pressPosition, eventData.pressEventCamera,
                out Vector2 pointerPosition))
        {
            return;
        }

        GameObject pressedObject = eventData.pointerPressRaycast.gameObject;
        isResizing = resizeHandle != null && pressedObject != null &&
            (pressedObject.transform == resizeHandle ||
             pressedObject.transform.IsChildOf(resizeHandle));

        if (isResizing)
        {
            startSize = windowRect.sizeDelta;
            startPointerPosition = pointerPosition;
            canDrag = true;
            return;
        }

        if (titleBar != null &&
            !RectTransformUtility.RectangleContainsScreenPoint(
                titleBar, eventData.pressPosition, eventData.pressEventCamera))
        {
            return;
        }

        offset = windowRect.anchoredPosition - pointerPosition;
        canDrag = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!canDrag ||
            !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                parentRect, eventData.position, eventData.pressEventCamera,
                out Vector2 pointerPosition))
        {
            return;
        }

        if (isResizing)
        {
            Vector2 delta = pointerPosition - startPointerPosition;
            Vector2 newSize = new Vector2(
                Mathf.Clamp(startSize.x + delta.x, minSize.x, maxSize.x),
                Mathf.Clamp(startSize.y - delta.y, minSize.y, maxSize.y));

            Vector2 sizeChange = newSize - windowRect.sizeDelta;
            windowRect.sizeDelta = newSize;
            windowRect.anchoredPosition += new Vector2(
                sizeChange.x * 0.5f, -sizeChange.y * 0.5f);
            return;
        }

        Vector2 position = pointerPosition + offset;
        float halfParentWidth = parentRect.rect.width * 0.5f;
        float halfParentHeight = parentRect.rect.height * 0.5f;
        float halfWindowWidth = windowRect.rect.width * 0.5f;
        float halfWindowHeight = windowRect.rect.height * 0.5f;

        float minX = -halfParentWidth + halfWindowWidth;
        float maxX = halfParentWidth - halfWindowWidth;
        float minY = -halfParentHeight + halfWindowHeight + 60f;
        float maxY = halfParentHeight - halfWindowHeight;

        if (minX <= maxX)
            position.x = Mathf.Clamp(position.x, minX, maxX);

        if (minY <= maxY)
            position.y = Mathf.Clamp(position.y, minY, maxY);

        windowRect.anchoredPosition = position;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canDrag = false;
    }

    public void OpenWindow()
    {
        gameObject.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void CloseWindow()
    {
        gameObject.SetActive(false);
    }
}